using System.Security.Claims;
using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DummyLoginApi.Controllers;

[ApiController]
[Authorize]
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
        if (request?.Items == null || request.Items.Count == 0)
        {
            return BadRequest("Invoice must contain at least one item.");
        }

        var ownerId = GetCallerId();
        if (ownerId is null)
        {
            return Unauthorized();
        }

        try
        {
            var created = _invoiceService.CreateInvoice(request, ownerId);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpGet("{id:int}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult GetById(int id)
    {
        var ownerId = GetCallerId();
        if (ownerId is null)
        {
            return Unauthorized();
        }

        var invoice = _invoiceService.GetInvoiceById(id);
        if (invoice is null)
        {
            return NotFound();
        }

        if (!string.Equals(invoice.OwnerId, ownerId, StringComparison.Ordinal))
        {
            return Forbid();
        }

        return Ok(invoice);
    }

    [HttpGet("customer/{customerId:int}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult GetByCustomer(int customerId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var ownerId = GetCallerId();
        if (ownerId is null)
        {
            return Unauthorized();
        }

        if (customerId <= 0)
        {
            return BadRequest("Customer ID must be greater than zero.");
        }

        if (page < 1 || pageSize is < 1 or > 100)
        {
            return BadRequest("Page must be at least 1 and pageSize must be between 1 and 100.");
        }

        var invoices = _invoiceService.GetInvoicesForCustomer(customerId, ownerId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();
        return Ok(invoices);
    }

    [HttpPost("{id:int}/payments")]
    public IActionResult RecordPayment(int id, [FromBody] PaymentRequestDto payment)
    {
        if (payment is null)
        {
            return BadRequest("Payment request is required.");
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (string.IsNullOrWhiteSpace(payment.PaymentMethod))
        {
            return BadRequest("PaymentMethod is required.");
        }

        payment.PaymentMethod = payment.PaymentMethod.Trim();

        var ownerId = GetCallerId();
        if (ownerId is null)
        {
            return Unauthorized();
        }

        try
        {
            var updated = _invoiceService.RecordPayment(id, payment, ownerId);
            if (updated is null)
            {
                return NotFound();
            }

            return Ok(updated);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    private string? GetCallerId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)?.Trim() ?? User.Identity?.Name?.Trim();
}
