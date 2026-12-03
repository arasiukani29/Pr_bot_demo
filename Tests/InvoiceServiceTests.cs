using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Xunit;

namespace DummyLoginApi.Tests;

public class InvoiceServiceTests
{
    [Fact]
    public void RecordPayment_RejectsOverflowingOverpaymentAndAcceptsExactBalance()
    {
        const string ownerId = "test-owner";
        var service = new InvoiceService();
        var invoice = service.CreateInvoice(new CreateInvoiceRequestDto
        {
            Items = [new() { Quantity = 1, UnitPrice = 100m }]
        }, ownerId);
        service.RecordPayment(invoice.Id, new PaymentRequestDto { Amount = 40m }, ownerId);

        Assert.Throws<ArgumentException>(() =>
            service.RecordPayment(invoice.Id, new PaymentRequestDto { Amount = decimal.MaxValue }, ownerId));

        var settled = service.RecordPayment(invoice.Id, new PaymentRequestDto { Amount = 60m }, ownerId);

        Assert.NotNull(settled);
        Assert.Equal(100m, settled.PaidAmount);
        Assert.Equal("Paid", settled.Status);
    }

    [Fact]
    public void CreateInvoice_FullDiscountOnFractionalCentLine_LeavesNoBalance()
    {
        var invoice = new InvoiceService().CreateInvoice(new CreateInvoiceRequestDto
        {
            TaxRate = 0m,
            Items = [new() { Quantity = 1, UnitPrice = 0.006m, DiscountPercent = 100 }]
        }, "test-owner");

        Assert.Equal(0m, invoice.TotalAmount);
        Assert.Equal(0.01m, invoice.Subtotal);
        Assert.Equal(0.01m, invoice.DiscountTotal);
        Assert.Equal(0m, invoice.TaxAmount);
        Assert.Equal("Paid", invoice.Status);
    }

    [Fact]
    public void CreateInvoice_NullItem_ThrowsArgumentException()
    {
        var service = new InvoiceService();
        var request = new CreateInvoiceRequestDto
        {
            TaxRate = 0m,
            Items = [null!]
        };

        Assert.Throws<ArgumentException>(() => service.CreateInvoice(request, "test-owner"));
    }

    [Fact]
    public void CreateInvoice_FractionalCentLines_RoundsEachLineBeforeDiscounting()
    {
        var invoice = new InvoiceService().CreateInvoice(new CreateInvoiceRequestDto
        {
            Items =
            [
                new() { Quantity = 1, UnitPrice = 0.005m },
                new() { Quantity = 1, UnitPrice = 0.014m, DiscountPercent = 40 }
            ]
        }, "test-owner");

        Assert.Equal(0.01m, invoice.Subtotal);
        Assert.Equal(0m, invoice.DiscountTotal);
        Assert.Equal(0.01m, invoice.TotalAmount);
    }

    [Fact]
    public void CreateInvoice_OrdinaryPartialDiscounts_PreservesDiscountAndTaxRounding()
    {
        var invoice = new InvoiceService().CreateInvoice(new CreateInvoiceRequestDto
        {
            TaxRate = 0.08m,
            Items =
            [
                new() { Quantity = 3, UnitPrice = 1.15m, DiscountPercent = 10 },
                new() { Quantity = 1, UnitPrice = 1.10m, DiscountPercent = 25 }
            ]
        }, "test-owner");

        Assert.Equal(4.55m, invoice.Subtotal);
        Assert.Equal(0.62m, invoice.DiscountTotal);
        Assert.Equal(0.31m, invoice.TaxAmount);
        Assert.Equal(4.24m, invoice.TotalAmount);
    }

    [Fact]
    public void CreateInvoice_LineTotalOverflow_ThrowsArgumentException()
    {
        var service = new InvoiceService();
        var request = new CreateInvoiceRequestDto
        {
            TaxRate = 0m,
            Items = [new() { Quantity = 2, UnitPrice = decimal.MaxValue }]
        };

        Assert.Throws<ArgumentException>(() => service.CreateInvoice(request, "test-owner"));
    }

    [Fact]
    public void CreateInvoice_SubtotalOverflow_ThrowsArgumentException()
    {
        var service = new InvoiceService();
        var request = new CreateInvoiceRequestDto
        {
            TaxRate = 0m,
            Items =
            [
                new() { Quantity = 1, UnitPrice = decimal.MaxValue },
                new() { Quantity = 1, UnitPrice = 1m }
            ]
        };

        Assert.Throws<ArgumentException>(() => service.CreateInvoice(request, "test-owner"));
    }

    [Fact]
    public void CreateInvoice_AtCapacity_RejectsNewInvoiceWithoutEvictingUnpaidInvoices()
    {
        const string ownerId = "test-owner";
        var service = new InvoiceService(maxStoredInvoices: 2);
        var request = new CreateInvoiceRequestDto
        {
            CustomerId = 42,
            Items = [new() { Quantity = 1, UnitPrice = 25m }]
        };

        var first = service.CreateInvoice(request, ownerId);
        var second = service.CreateInvoice(request, ownerId);

        Assert.Throws<InvalidOperationException>(() => service.CreateInvoice(request, ownerId));

        var retrievedFirst = service.GetInvoiceById(first.Id);
        var retrievedSecond = service.GetInvoiceById(second.Id);
        Assert.NotNull(retrievedFirst);
        Assert.NotNull(retrievedSecond);
        Assert.Equal("Pending", retrievedFirst.Status);

        var paidFirst = service.RecordPayment(first.Id, new PaymentRequestDto { Amount = 25m }, ownerId);
        Assert.NotNull(paidFirst);
        Assert.Equal("Paid", paidFirst.Status);
    }

    [Fact]
    public void GetInvoicesForCustomer_PaginatesDeterministically()
    {
        const string ownerId = "test-owner";
        var service = new InvoiceService(maxStoredInvoices: 10);
        var request = new CreateInvoiceRequestDto
        {
            CustomerId = 7,
            Items = [new() { Quantity = 1, UnitPrice = 10m }]
        };

        var first = service.CreateInvoice(request, ownerId);
        var second = service.CreateInvoice(request, ownerId);
        var third = service.CreateInvoice(request, ownerId);

        var page1 = service.GetInvoicesForCustomer(7, ownerId, page: 1, pageSize: 2);
        var page2 = service.GetInvoicesForCustomer(7, ownerId, page: 2, pageSize: 2);

        Assert.Equal([first.Id, second.Id], page1.Select(i => i.Id));
        Assert.Equal([third.Id], page2.Select(i => i.Id));
    }
}
