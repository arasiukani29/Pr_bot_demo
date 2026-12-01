using DummyLoginApi.Models;

namespace DummyLoginApi.Services;

public interface IInvoiceService
{
    InvoiceResponseDto CreateInvoice(CreateInvoiceRequestDto request, string ownerId);
    InvoiceResponseDto? GetInvoiceById(int id);
    IReadOnlyList<InvoiceResponseDto> GetInvoicesForCustomer(int customerId, string ownerId);
    InvoiceResponseDto? RecordPayment(int invoiceId, PaymentRequestDto payment, string ownerId);
}
