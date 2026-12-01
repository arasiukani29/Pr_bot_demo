namespace DummyLoginApi.Models;

public class LeaveBalanceDto
{
    public string EmployeeId { get; set; } = string.Empty;
    public LeaveType LeaveType { get; set; }
    public int Year { get; set; }
    public int EntitledDays { get; set; }
    public int UsedDays { get; set; }
    public int PendingDays { get; set; }
    public int RemainingDays => EntitledDays - UsedDays;
}

public class AdjustLeaveBalanceDto
{
    public string EmployeeId { get; set; } = string.Empty;
    public LeaveType LeaveType { get; set; }
    public int Year { get; set; }
    public int AdjustmentDays { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class TeamLeaveSummaryDto
{
    public string Department { get; set; } = string.Empty;
    public int TotalEmployees { get; set; }
    public int PendingCount { get; set; }
    public int ApprovedTodayCount { get; set; }
    public List<LeaveRequestDto> UpcomingLeaves { get; set; } = new();
}
