namespace DummyLoginApi.Controllers;

using DummyLoginApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TodoSummaryController : ControllerBase
{
    private readonly ITodoService _todoService;

    public TodoSummaryController(ITodoService todoService)
    {
        _todoService = todoService ?? throw new ArgumentNullException(nameof(todoService));
    }

    [HttpGet]
    public IActionResult GetSummary([FromQuery] string? owner = null)
    {
        var currentUser = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(currentUser))
        {
            return Unauthorized();
        }

        var targetOwner = string.IsNullOrWhiteSpace(owner) ? currentUser : owner;
        var items = _todoService.GetAll(targetOwner);

        var total = items.Count;
        var completed = items.Count(x => x.IsCompleted);

        return Ok(new
        {
            owner = targetOwner,
            total,
            completed,
            pending = total - completed
        });
    }

    [HttpPost("search")]
    public IActionResult Search([FromBody] TodoSearchRequest? request)
    {
        var currentUser = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(currentUser))
        {
            return Unauthorized();
        }

        if (request is null || string.IsNullOrWhiteSpace(request.Query))
        {
            return BadRequest(new { message = "Search query cannot be empty." });
        }

        var query = request.Query.Trim();
        var items = _todoService.GetAll(currentUser)
            .Where(x => x.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return Ok(items);
    }
}

public class TodoSearchRequest
{
    public string Query { get; set; } = string.Empty;
}
