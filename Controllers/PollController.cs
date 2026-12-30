namespace DummyLoginApi.Controllers;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/polls")]
[AllowAnonymous]
public class PollController : ControllerBase
{
    private readonly IPollService _pollService;
    private readonly ILogger<PollController> _logger;

    public PollController(IPollService pollService, ILogger<PollController> logger)
    {
        _pollService = pollService ?? throw new ArgumentNullException(nameof(pollService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        var polls = _pollService.GetAll();
        return Ok(polls);
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetById(Guid id)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid poll identifier." });
        }

        var poll = _pollService.GetById(id);
        if (poll is null)
        {
            return NotFound();
        }

        return Ok(poll);
    }

    [HttpPost]
    public IActionResult Create([FromBody] CreatePollRequest? request)
    {
        if (request is null)
        {
            return BadRequest(new { message = "Request body cannot be null." });
        }

        try
        {
            var poll = _pollService.Create(request);
            _logger.LogInformation("Created poll {PollId}", poll.Id);
            return CreatedAtAction(nameof(GetById), new { id = poll.Id }, poll);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Failed to create poll due to validation error.");
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/vote")]
    public IActionResult Vote(Guid id, [FromBody] VoteRequest? request)
    {
        if (id == Guid.Empty || request is null || request.OptionId == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid poll or option identifier." });
        }

        try
        {
            var poll = _pollService.Vote(id, request);
            _logger.LogInformation("Voted on poll {PollId} option {OptionId}", id, request.OptionId);
            return Ok(poll);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException)
        {
            return Conflict(new { message = "Poll is closed." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPatch("{id:guid}/close")]
    public IActionResult Close(Guid id)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid poll identifier." });
        }

        var poll = _pollService.Close(id);
        if (poll is null)
        {
            return NotFound();
        }

        _logger.LogInformation("Closed poll {PollId}", id);
        return Ok(poll);
    }

    [HttpDelete("{id:guid}")]
    public IActionResult Delete(Guid id)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid poll identifier." });
        }

        var success = _pollService.Delete(id);
        if (!success)
        {
            return NotFound();
        }

        _logger.LogInformation("Deleted poll {PollId}", id);
        return NoContent();
    }
}
