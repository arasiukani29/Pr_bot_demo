using System.Security.Claims;
using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DummyLoginApi.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class LeaveRequestsController : ControllerBase
{
    private readonly ILeaveRequestService _leaveRequestService;

    public LeaveRequestsController(ILeaveRequestService leaveRequestService)
    {
        _leaveRequestService = leaveRequestService;
    }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool IsPrivileged => User.IsInRole("Manager") || User.IsInRole("Admin");

    [HttpGet]
    public async Task<ActionResult<List<LeaveRequestDto>>> GetRequests([FromQuery] LeaveRequestFilterDto filter)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        if (!IsPrivileged)
        {
            filter.EmployeeId = CurrentUserId;
        }

        var requests = await _leaveRequestService.GetRequestsAsync(filter);
        return Ok(requests);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LeaveRequestDto>> GetById(Guid id)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        var request = await _leaveRequestService.GetByIdAsync(id);
        if (request == null)
        {
            return NotFound();
        }

        if (!IsPrivileged && !request.EmployeeId.Equals(CurrentUserId, StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        return Ok(request);
    }

    [HttpPost]
    public async Task<ActionResult<LeaveRequestDto>> Create([FromBody] CreateLeaveRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        dto.EmployeeId = CurrentUserId;

        var (request, errors) = await _leaveRequestService.CreateRequestAsync(dto);
        if (errors.Count > 0 || request == null)
        {
            return BadRequest(new { errors });
        }

        return CreatedAtAction(nameof(GetById), new { id = request.Id }, request);
    }

    [HttpPost("{id:guid}/review")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<ActionResult<LeaveRequestDto>> Review(Guid id, [FromBody] ReviewLeaveRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        dto.ApproverId = CurrentUserId;

        var (updated, isConflict, isForbidden) = await _leaveRequestService.ReviewRequestAsync(id, dto);
        if (isForbidden)
        {
            return Forbid();
        }

        if (isConflict)
        {
            return Conflict(new { message = "Only pending leave requests can be reviewed." });
        }

        if (updated == null)
        {
            return NotFound();
        }

        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        var cancelled = await _leaveRequestService.CancelRequestAsync(id, CurrentUserId);
        if (!cancelled)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpGet("team-summary")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<ActionResult<TeamLeaveSummaryDto>> GetTeamSummary([FromQuery] string department = "Engineering")
    {
        var summary = await _leaveRequestService.GetTeamSummaryAsync(department);
        return Ok(summary);
    }
}
