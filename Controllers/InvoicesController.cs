using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace DummyLoginApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InvoicesController : ControllerBase
{
    private readonly IInvoiceService _invoiceService;

    public InvoicesController(IInvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    [HttpPost]
    public IActionResult Create([FromBody] CreateInvoiceRequestDto request)
    {
        if (request.Items == null || request.Items.Count == 0)
        {
            return BadRequest("Invoice must contain at least one item.");
        }

        var created = _invoiceService.CreateInvoice(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var invoice = _invoiceService.GetInvoiceById(id);
        return Ok(invoice);
    }

    [HttpGet("customer/{customerId:int}")]
    public IActionResult GetByCustomer(int customerId)
    {
        var invoices = _invoiceService.GetInvoicesForCustomer(customerId);
        return Ok(invoices);
    }

    [HttpPost("{id:int}/payments")]
    public IActionResult RecordPayment(int id, [FromBody] PaymentRequestDto payment)
    {
        var updated = _invoiceService.RecordPayment(id, payment);
        return Ok(updated);
    }
}
