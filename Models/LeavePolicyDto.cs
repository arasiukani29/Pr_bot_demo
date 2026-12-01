namespace DummyLoginApi.Models;

public class LeavePolicyDto
{
    public LeaveType LeaveType { get; set; }
    public int MaxConsecutiveDays { get; set; }
    public int MinAdvanceNoticeDays { get; set; }
    public bool RequiresDocumentation { get; set; }
    public bool AllowHalfDay { get; set; }
}

public class HolidayDto
{
    public DateTime Date { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsRegional { get; set; }
}

public class LeaveValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
}
