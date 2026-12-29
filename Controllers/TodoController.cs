namespace DummyLoginApi.Controllers;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/todos")]
[AllowAnonymous]
public class TodoController : ControllerBase
{
    private readonly ITodoService _todoService;
    private readonly ILogger<TodoController> _logger;

    public TodoController(ITodoService todoService, ILogger<TodoController> logger)
    {
        _todoService = todoService ?? throw new ArgumentNullException(nameof(todoService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    private string? GetCurrentUsername()
    {
        if (Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            var authStr = authHeader.ToString();
            if (authStr.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                var token = authStr["Bearer ".Length..].Trim();
                if (!string.IsNullOrEmpty(token))
                {
                    return token;
                }
            }
        }

        if (Request.Headers.TryGetValue("X-Username", out var xUser))
        {
            var username = xUser.ToString().Trim();
            if (!string.IsNullOrEmpty(username))
            {
                return username;
            }
        }

        if (Request.Query.TryGetValue("owner", out var ownerQuery))
        {
            var owner = ownerQuery.ToString().Trim();
            if (!string.IsNullOrEmpty(owner))
            {
                return owner;
            }
        }

        return null;
    }

    [HttpGet]
    public IActionResult GetAll([FromQuery] string? status = null, [FromQuery] string? q = null)
    {
        var owner = GetCurrentUsername();
        if (string.IsNullOrEmpty(owner))
        {
            return Unauthorized(new { message = "Authentication required." });
        }

        try
        {
            var items = _todoService.GetAll(owner, status, q);
            return Ok(items);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument provided for todo search/filter for user {Owner}", owner);
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetById(Guid id)
    {
        var owner = GetCurrentUsername();
        if (string.IsNullOrEmpty(owner))
        {
            return Unauthorized(new { message = "Authentication required." });
        }

        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid todo identifier." });
        }

        var item = _todoService.GetById(owner, id);
        if (item is null)
        {
            return NotFound();
        }

        return Ok(item);
    }

    [HttpPost]
    public IActionResult Create([FromBody] CreateTodoRequest? request)
    {
        var owner = GetCurrentUsername();
        if (string.IsNullOrEmpty(owner))
        {
            return Unauthorized(new { message = "Authentication required." });
        }

        if (request is null || !ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var item = _todoService.Create(owner, request);
        _logger.LogInformation("Created todo item {TodoId} for user {Owner}", item.Id, owner);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id:guid}")]
    public IActionResult Update(Guid id, [FromBody] UpdateTodoRequest? request)
    {
        var owner = GetCurrentUsername();
        if (string.IsNullOrEmpty(owner))
        {
            return Unauthorized(new { message = "Authentication required." });
        }

        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid todo item identifier." });
        }

        if (request is null || !ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var updated = _todoService.Update(owner, id, request);
            if (updated is null)
            {
                return NotFound();
            }

            _logger.LogInformation("Updated todo item {TodoId} for user {Owner}", id, owner);
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument provided while updating todo item {TodoId} for user {Owner}", id, owner);
            return BadRequest(new { message = "The request is invalid." });
        }
    }

    [HttpPatch("{id:guid}/complete")]
    public IActionResult MarkCompleted(Guid id)
    {
        var owner = GetCurrentUsername();
        if (string.IsNullOrEmpty(owner))
        {
            return Unauthorized(new { message = "Authentication required." });
        }

        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid todo identifier." });
        }

        var success = _todoService.MarkCompleted(owner, id);
        if (!success)
        {
            return NotFound();
        }

        _logger.LogInformation("Marked todo item {TodoId} as completed for user {Owner}", id, owner);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public IActionResult Delete(Guid id)
    {
        var owner = GetCurrentUsername();
        if (string.IsNullOrEmpty(owner))
        {
            return Unauthorized(new { message = "Authentication required." });
        }

        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid todo identifier." });
        }

        var success = _todoService.Delete(owner, id);
        if (!success)
        {
            return NotFound();
        }

        _logger.LogInformation("Deleted todo item {TodoId} for user {Owner}", id, owner);
        return NoContent();
    }
}
