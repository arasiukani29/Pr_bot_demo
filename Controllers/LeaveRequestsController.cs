using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace DummyLoginApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LeaveRequestsController : ControllerBase
{
    private readonly ILeaveRequestService _leaveRequestService;

    public LeaveRequestsController(ILeaveRequestService leaveRequestService)
    {
        _leaveRequestService = leaveRequestService;
    }

    [HttpGet]
    public async Task<ActionResult<List<LeaveRequestDto>>> GetRequests([FromQuery] LeaveRequestFilterDto filter)
    {
        var requests = await _leaveRequestService.GetRequestsAsync(filter);
        return Ok(requests);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LeaveRequestDto>> GetById(Guid id)
    {
        var request = await _leaveRequestService.GetByIdAsync(id);
        if (request == null)
        {
            return NotFound();
        }

        return Ok(request);
    }

    [HttpPost]
    public async Task<ActionResult<LeaveRequestDto>> Create([FromBody] CreateLeaveRequestDto dto)
    {
        var (request, errors) = await _leaveRequestService.CreateRequestAsync(dto);
        if (errors.Count > 0 || request == null)
        {
            return BadRequest(new { errors });
        }

        return CreatedAtAction(nameof(GetById), new { id = request.Id }, request);
    }

    [HttpPost("{id:guid}/review")]
    public async Task<ActionResult<LeaveRequestDto>> Review(Guid id, [FromBody] ReviewLeaveRequestDto dto)
    {
        var updated = await _leaveRequestService.ReviewRequestAsync(id, dto);
        if (updated == null)
        {
            return NotFound();
        }

        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id, [FromQuery] string employeeId)
    {
        var cancelled = await _leaveRequestService.CancelRequestAsync(id, employeeId);
        if (!cancelled)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpGet("team-summary")]
    public async Task<ActionResult<TeamLeaveSummaryDto>> GetTeamSummary([FromQuery] string department = "Engineering")
    {
        var summary = await _leaveRequestService.GetTeamSummaryAsync(department);
        return Ok(summary);
    }
}
