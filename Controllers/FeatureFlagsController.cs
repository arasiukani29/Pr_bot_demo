namespace DummyLoginApi.Controllers;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/flags")]
[AllowAnonymous]
public class FeatureFlagsController : ControllerBase
{
    private readonly IFeatureFlagService _featureFlagService;
    private readonly ILogger<FeatureFlagsController> _logger;

    public FeatureFlagsController(IFeatureFlagService featureFlagService, ILogger<FeatureFlagsController> logger)
    {
        _featureFlagService = featureFlagService ?? throw new ArgumentNullException(nameof(featureFlagService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        var flags = _featureFlagService.GetAll();
        return Ok(flags);
    }

    [HttpGet("{key}")]
    public IActionResult GetByKey(string key)
    {
        var flag = _featureFlagService.GetByKey(key);
        if (flag is null)
        {
            return NotFound();
        }

        return Ok(flag);
    }

    [HttpPost]
    public IActionResult Create([FromBody] CreateFeatureFlagRequest? request)
    {
        if (request is null)
        {
            return BadRequest(new { message = "Request body cannot be null." });
        }

        try
        {
            var flag = _featureFlagService.Create(request);
            _logger.LogInformation("Created feature flag {Key}", flag.Key);
            return CreatedAtAction(nameof(GetByKey), new { key = flag.Key }, flag);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument creating feature flag");
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Conflict creating feature flag");
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{key}")]
    public IActionResult Update(string key, [FromBody] UpdateFeatureFlagRequest? request)
    {
        if (request is null)
        {
            return BadRequest(new { message = "Request body cannot be null." });
        }

        try
        {
            var flag = _featureFlagService.Update(key, request);
            if (flag is null)
            {
                return NotFound();
            }

            _logger.LogInformation("Updated feature flag {Key}", flag.Key);
            return Ok(flag);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument updating feature flag {Key}", key);
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{key}/evaluate")]
    public IActionResult Evaluate(string key, [FromQuery] string? userId = null)
    {
        var result = _featureFlagService.Evaluate(key, userId);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpDelete("{key}")]
    public IActionResult Delete(string key)
    {
        var deleted = _featureFlagService.Delete(key);
        if (!deleted)
        {
            return NotFound();
        }

        _logger.LogInformation("Deleted feature flag {Key}", key);
        return NoContent();
    }
}
