namespace DummyLoginApi.Controllers;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TodoController : ControllerBase
{
    private readonly ITodoService _todoService;
    private readonly ILogger<TodoController> _logger;

    public TodoController(ITodoService todoService, ILogger<TodoController> logger)
    {
        _todoService = todoService ?? throw new ArgumentNullException(nameof(todoService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        var owner = GetCurrentUsername();
        if (owner is null)
        {
            return Unauthorized();
        }

        return Ok(_todoService.GetAll(owner));
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetById(Guid id)
    {
        var owner = GetCurrentUsername();
        if (owner is null)
        {
            return Unauthorized();
        }

        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid todo item identifier." });
        }

        var item = _todoService.GetById(owner, id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public IActionResult Create([FromBody] CreateTodoRequest request)
    {
        var owner = GetCurrentUsername();
        if (owner is null)
        {
            return Unauthorized();
        }

        if (request is null || !ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var created = _todoService.Create(owner, request);
            _logger.LogInformation("Created todo item {TodoId} for user {Owner}", created.Id, owner);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument provided while creating todo item for user {Owner}", owner);
            return BadRequest(new { message = "The request is invalid." });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Rate limit or operation limit exceeded for user {Owner}", owner);
            return StatusCode(StatusCodes.Status429TooManyRequests, new { message = "Too many requests. Please try again later." });
        }
    }

    [HttpPatch("{id:guid}/complete")]
    public IActionResult MarkCompleted(Guid id)
    {
        var owner = GetCurrentUsername();
        if (owner is null)
        {
            return Unauthorized();
        }

        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid todo item identifier." });
        }

        return _todoService.MarkCompleted(owner, id) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:guid}")]
    public IActionResult Delete(Guid id, [FromQuery] string? owner = null)
    {
        var currentUser = GetCurrentUsername();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid todo item identifier." });
        }

        var targetOwner = string.IsNullOrWhiteSpace(owner) ? currentUser : owner.Trim();
        return _todoService.Delete(targetOwner, id) ? NoContent() : NotFound();
    }

    private string? GetCurrentUsername()
    {
        var name = User.Identity?.Name;
        return string.IsNullOrWhiteSpace(name) ? null : name;
    }
}
