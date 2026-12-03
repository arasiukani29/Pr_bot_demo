using DummyLoginApi.Models;

namespace DummyLoginApi.Services;

public interface IInvoiceService
{
    InvoiceResponseDto CreateInvoice(CreateInvoiceRequestDto request, string ownerId);
    InvoiceResponseDto? GetInvoiceById(int id);
    IReadOnlyList<InvoiceResponseDto> GetInvoicesForCustomer(int customerId, string ownerId, int page = 1, int pageSize = 50);
    InvoiceResponseDto? RecordPayment(int invoiceId, PaymentRequestDto payment, string ownerId);
}
