namespace DummyLoginApi.Controllers;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/urls")]
[AllowAnonymous]
public class UrlShortenerController : ControllerBase
{
    private readonly IUrlShortenerService _urlService;
    private readonly ILogger<UrlShortenerController> _logger;

    public UrlShortenerController(IUrlShortenerService urlService, ILogger<UrlShortenerController> logger)
    {
        _urlService = urlService ?? throw new ArgumentNullException(nameof(urlService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        var items = _urlService.GetAll();
        return Ok(items);
    }

    [HttpGet("{code}")]
    public IActionResult GetByCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new { message = "Invalid code." });
        }

        var item = _urlService.GetByCode(code);
        if (item is null)
        {
            return NotFound();
        }

        return Ok(item);
    }

    [HttpPost]
    public IActionResult Create([FromBody] CreateShortUrlRequest? request)
    {
        if (request is null)
        {
            return BadRequest(new { message = "Request body is required." });
        }

        try
        {
            var item = _urlService.Create(request, out var errorReason);
            _logger.LogInformation("Created short link {Code} for {OriginalUrl}", item.Code, item.OriginalUrl);
            return CreatedAtAction(nameof(GetByCode), new { code = item.Code }, item);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid URL or alias provided while creating short URL.");
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Conflict while creating short URL alias.");
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpGet("{code}/redirect")]
    public IActionResult RedirectToOriginal(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new { message = "Invalid code." });
        }

        if (_urlService.Redirect(code, out var originalUrl) && !string.IsNullOrEmpty(originalUrl))
        {
            _logger.LogInformation("Redirecting short code {Code} to {OriginalUrl}", code, originalUrl);
            return Redirect(originalUrl);
        }

        return NotFound();
    }

    [HttpDelete("{code}")]
    public IActionResult Delete(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new { message = "Invalid code." });
        }

        var success = _urlService.Delete(code);
        if (!success)
        {
            return NotFound();
        }

        _logger.LogInformation("Deleted short link {Code}", code);
        return NoContent();
    }
}
