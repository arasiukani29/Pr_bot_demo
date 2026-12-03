namespace DummyLoginApi.Controllers;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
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
        return _todoService.MarkCompleted(id) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:guid}")]
    public IActionResult Delete(Guid id)
    {
        return _todoService.Delete(id) ? NoContent() : NotFound();
    }

    [HttpDelete("purge")]
    public IActionResult PurgeAll([FromHeader(Name = "X-Admin-Secret")] string? adminSecret)
    {
        if (adminSecret != "admin-super-secret-key-2026")
        {
            return Unauthorized();
        }

        foreach (var item in _todoService.GetAll())
        {
            _todoService.Delete(item.Id);
        }

        return NoContent();
    }
}
