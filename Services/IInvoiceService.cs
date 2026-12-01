using DummyLoginApi.Models;

namespace DummyLoginApi.Services;

public interface IInvoiceService
{
    InvoiceResponseDto CreateInvoice(CreateInvoiceRequestDto request);
    InvoiceResponseDto? GetInvoiceById(int id);
    IReadOnlyList<InvoiceResponseDto> GetInvoicesForCustomer(int customerId);
    InvoiceResponseDto RecordPayment(int invoiceId, PaymentRequestDto payment);
}
