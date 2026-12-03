namespace DummyLoginApi.Controllers;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Public demo API controller for managing in-memory to-do items.
/// Marked <see cref="AllowAnonymousAttribute"/> intentionally; no sensitive or user-private data is stored.
/// </summary>
[ApiController]
[AllowAnonymous]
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
        return Ok(_todoService.GetAll());
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetById(Guid id)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid todo item identifier." });
        }

        var item = _todoService.GetById(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public IActionResult Create([FromBody] CreateTodoRequest request)
    {
        try
        {
            var created = _todoService.Create(request);
            _logger.LogInformation("Created todo item {TodoId}", created.Id);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new { message = ex.Message });
        }
    }

    [HttpPatch("{id:guid}/complete")]
    public IActionResult MarkCompleted(Guid id)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid todo item identifier." });
        }

        return _todoService.MarkCompleted(id) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:guid}")]
    public IActionResult Delete(Guid id)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid todo item identifier." });
        }

        return _todoService.Delete(id) ? NoContent() : NotFound();
    }
}
