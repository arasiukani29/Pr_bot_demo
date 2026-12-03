using DummyLoginApi.Models;

namespace DummyLoginApi.Services;

public class InvoiceService : IInvoiceService
{
    private const int DefaultMaxStoredInvoices = 10_000;
    private static readonly Dictionary<int, InvoiceResponseDto> _sharedInvoices = new();
    private static readonly object _sharedSync = new();
    private static int _sharedNextId = 1;

    private readonly Dictionary<int, InvoiceResponseDto> _invoices;
    private readonly object _sync;
    private readonly int _maxStoredInvoices;
    private readonly bool _useSharedCounter;
    private int _instanceNextId = 1;

    public InvoiceService()
    {
        _invoices = _sharedInvoices;
        _sync = _sharedSync;
        _maxStoredInvoices = DefaultMaxStoredInvoices;
        _useSharedCounter = true;
    }

    internal InvoiceService(int maxStoredInvoices)
    {
        if (maxStoredInvoices <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxStoredInvoices), "Maximum stored invoices must be positive.");
        }

        _invoices = new Dictionary<int, InvoiceResponseDto>();
        _sync = new object();
        _maxStoredInvoices = maxStoredInvoices;
        _useSharedCounter = false;
    }

    public InvoiceResponseDto CreateInvoice(CreateInvoiceRequestDto request, string ownerId)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.TaxRate < 0m)
        {
            throw new ArgumentException("Tax rate cannot be negative.", nameof(request));
        }

        decimal subtotal = 0m;
        decimal discountTotal = 0m;
        decimal taxAmount;
        decimal totalAmount;

        try
        {
            foreach (var item in request.Items)
            {
                if (item is null)
                {
                    throw new ArgumentException("Invoice items cannot be null.", nameof(request));
                }

                if (item.Quantity <= 0)
                {
                    throw new ArgumentException("Item quantity must be greater than zero.", nameof(request));
                }

                if (item.UnitPrice < 0m)
                {
                    throw new ArgumentException("Item unit price cannot be negative.", nameof(request));
                }

                if (item.DiscountPercent < 0 || item.DiscountPercent > 100)
                {
                    throw new ArgumentException("Discount percent must be between 0 and 100.", nameof(request));
                }

                var lineTotal = Math.Round(item.Quantity * item.UnitPrice, 2);
                var lineDiscount = Math.Round(lineTotal * (item.DiscountPercent / 100m), 2);

                subtotal += lineTotal;
                discountTotal += lineDiscount;
            }

            var taxableAmount = subtotal - discountTotal;
            taxAmount = Math.Round(taxableAmount * request.TaxRate, 2);
            totalAmount = taxableAmount + taxAmount;
        }
        catch (OverflowException ex)
        {
            throw new ArgumentException("Invoice calculation exceeds maximum supported amount.", nameof(request), ex);
        }

        lock (_sync)
        {
            if (_invoices.Count >= _maxStoredInvoices)
            {
                throw new InvalidOperationException("Invoice store has reached maximum capacity.");
            }

            var id = _useSharedCounter ? _sharedNextId++ : _instanceNextId++;
            var invoice = new InvoiceResponseDto
            {
                Id = id,
                CustomerId = request.CustomerId,
                OwnerId = ownerId,
                Subtotal = subtotal,
                DiscountTotal = discountTotal,
                TaxAmount = taxAmount,
                TotalAmount = totalAmount,
                PaidAmount = 0m,
                Status = totalAmount == 0m ? "Paid" : "Pending",
                CreatedAt = DateTime.UtcNow
            };

            _invoices[id] = invoice;
            return CloneInvoice(invoice);
        }
    }

    public InvoiceResponseDto? GetInvoiceById(int id)
    {
        lock (_sync)
        {
            return _invoices.TryGetValue(id, out var invoice) ? CloneInvoice(invoice) : null;
        }
    }

    public IReadOnlyList<InvoiceResponseDto> GetInvoicesForCustomer(int customerId, string ownerId, int page = 1, int pageSize = 50)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be at least 1.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 100.");
        }

        lock (_sync)
        {
            return _invoices.Values
                .Where(i => i.CustomerId == customerId && string.Equals(i.OwnerId, ownerId, StringComparison.Ordinal))
                .OrderBy(i => i.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(CloneInvoice)
                .ToList();
        }
    }

    public InvoiceResponseDto? RecordPayment(int invoiceId, PaymentRequestDto payment, string ownerId)
    {
        ArgumentNullException.ThrowIfNull(payment);

        if (payment.Amount <= 0m)
        {
            throw new ArgumentException("Payment amount must be greater than zero.", nameof(payment));
        }

        lock (_sync)
        {
            if (!_invoices.TryGetValue(invoiceId, out var invoice))
            {
                return null;
            }

            if (!string.Equals(invoice.OwnerId, ownerId, StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException("You do not have permission to pay this invoice.");
            }

            if (string.Equals(invoice.Status, "Paid", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Invoice is already paid.");
            }

            var remainingBalance = invoice.TotalAmount - invoice.PaidAmount;
            if (payment.Amount > remainingBalance)
            {
                throw new ArgumentException("Payment exceeds the remaining invoice balance.", nameof(payment));
            }

            var updatedInvoice = CloneInvoice(invoice);
            updatedInvoice.PaidAmount += payment.Amount;

            if (updatedInvoice.PaidAmount >= updatedInvoice.TotalAmount)
            {
                updatedInvoice.Status = "Paid";
            }

            _invoices[invoiceId] = updatedInvoice;
            return CloneInvoice(updatedInvoice);
        }
    }

    private static InvoiceResponseDto CloneInvoice(InvoiceResponseDto source) => new()
    {
        Id = source.Id,
        CustomerId = source.CustomerId,
        OwnerId = source.OwnerId,
        Subtotal = source.Subtotal,
        DiscountTotal = source.DiscountTotal,
        TaxAmount = source.TaxAmount,
        TotalAmount = source.TotalAmount,
        PaidAmount = source.PaidAmount,
        Status = source.Status,
        CreatedAt = source.CreatedAt
    };
}
