using System.Security.Claims;
using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DummyLoginApi.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class LeaveBalancesController : ControllerBase
{
    private readonly ILeaveBalanceService _balanceService;
    private readonly LeavePolicyValidator _policyValidator;

    public LeaveBalancesController(
        ILeaveBalanceService balanceService,
        LeavePolicyValidator policyValidator)
    {
        _balanceService = balanceService;
        _policyValidator = policyValidator;
    }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool IsPrivileged => User.IsInRole("Manager") || User.IsInRole("Admin");

    [HttpGet("me")]
    public async Task<ActionResult<List<LeaveBalanceDto>>> GetMyBalances([FromQuery] int? year)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        var targetYear = year ?? DateTime.UtcNow.Year;
        var balances = await _balanceService.GetBalancesByEmployeeAsync(CurrentUserId, targetYear);
        return Ok(balances);
    }

    [HttpGet("{employeeId}")]
    public async Task<ActionResult<List<LeaveBalanceDto>>> GetEmployeeBalances(
        string employeeId,
        [FromQuery] int? year)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        if (!IsPrivileged && !employeeId.Trim().Equals(CurrentUserId, StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        var targetYear = year ?? DateTime.UtcNow.Year;
        var balances = await _balanceService.GetBalancesByEmployeeAsync(employeeId, targetYear);
        return Ok(balances);
    }

    [HttpPost("adjust")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<ActionResult<LeaveBalanceDto>> AdjustBalance([FromBody] AdjustLeaveBalanceDto dto)
    {
        var updated = await _balanceService.AdjustBalanceAsync(dto);
        return Ok(updated);
    }

    [HttpGet("policies")]
    public ActionResult<IReadOnlyCollection<LeavePolicyDto>> GetPolicies()
    {
        return Ok(_policyValidator.GetAllPolicies());
    }
}
