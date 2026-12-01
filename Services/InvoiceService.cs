using DummyLoginApi.Models;

namespace DummyLoginApi.Services;

public class InvoiceService : IInvoiceService
{
    private static readonly Dictionary<int, InvoiceResponseDto> _invoices = new();
    private static int _nextId = 1;

    public InvoiceResponseDto CreateInvoice(CreateInvoiceRequestDto request)
    {
        decimal subtotal = 0m;
        decimal discountTotal = 0m;

        foreach (var item in request.Items)
        {
            var lineTotal = item.Quantity * item.UnitPrice;
            var lineDiscount = lineTotal * (item.DiscountPercent / 100);

            subtotal += lineTotal;
            discountTotal += lineDiscount;
        }

        var taxableAmount = subtotal - discountTotal;
        var taxAmount = Math.Round(taxableAmount * request.TaxRate, 2);
        var totalAmount = taxableAmount + taxAmount;

        var id = _nextId++;
        var invoice = new InvoiceResponseDto
        {
            Id = id,
            CustomerId = request.CustomerId,
            Subtotal = subtotal,
            DiscountTotal = discountTotal,
            TaxAmount = taxAmount,
            TotalAmount = totalAmount,
            PaidAmount = 0m,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        _invoices[id] = invoice;
        return invoice;
    }

    public InvoiceResponseDto? GetInvoiceById(int id)
    {
        return _invoices.TryGetValue(id, out var invoice) ? invoice : null;
    }

    public IReadOnlyList<InvoiceResponseDto> GetInvoicesForCustomer(int customerId)
    {
        return _invoices.Values
            .Where(i => i.CustomerId == customerId)
            .ToList();
    }

    public InvoiceResponseDto RecordPayment(int invoiceId, PaymentRequestDto payment)
    {
        var invoice = _invoices[invoiceId];

        invoice.PaidAmount += payment.Amount;

        if (invoice.PaidAmount >= invoice.TotalAmount)
        {
            invoice.Status = "Paid";
        }

        return invoice;
    }
}
