using DummyLoginApi.Models;

namespace DummyLoginApi.Services;

public interface ILeaveBalanceService
{
    Task<List<LeaveBalanceDto>> GetBalancesByEmployeeAsync(string employeeId, int year);
    Task<LeaveBalanceDto?> GetBalanceAsync(string employeeId, LeaveType leaveType, int year);
    Task<bool> TryReservePendingDaysAsync(string employeeId, LeaveType leaveType, int year, int days);
    Task ReleasePendingDaysAsync(string employeeId, LeaveType leaveType, int year, int days);
    Task DeductApprovedDaysAsync(string employeeId, LeaveType leaveType, int year, int days);
    Task RestoreApprovedDaysAsync(string employeeId, LeaveType leaveType, int year, int days);
    Task<LeaveBalanceDto> AdjustBalanceAsync(AdjustLeaveBalanceDto dto);
}
