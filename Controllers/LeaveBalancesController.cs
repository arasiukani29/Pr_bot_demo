using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace DummyLoginApi.Controllers;

[ApiController]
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

    [HttpGet("{employeeId}")]
    public async Task<ActionResult<List<LeaveBalanceDto>>> GetEmployeeBalances(
        string employeeId,
        [FromQuery] int? year)
    {
        var targetYear = year ?? DateTime.UtcNow.Year;
        var balances = await _balanceService.GetBalancesByEmployeeAsync(employeeId, targetYear);
        return Ok(balances);
    }

    [HttpPost("adjust")]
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
