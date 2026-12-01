using DummyLoginApi.Models;

namespace DummyLoginApi.Services;

public class LeavePolicyValidator
{
    private static readonly Dictionary<LeaveType, LeavePolicyDto> Policies = new()
    {
        [LeaveType.Annual] = new LeavePolicyDto
        {
            LeaveType = LeaveType.Annual,
            MaxConsecutiveDays = 15,
            MinAdvanceNoticeDays = 3,
            RequiresDocumentation = false,
            AllowHalfDay = true
        },
        [LeaveType.Sick] = new LeavePolicyDto
        {
            LeaveType = LeaveType.Sick,
            MaxConsecutiveDays = 10,
            MinAdvanceNoticeDays = 0,
            RequiresDocumentation = true,
            AllowHalfDay = true
        },
        [LeaveType.Personal] = new LeavePolicyDto
        {
            LeaveType = LeaveType.Personal,
            MaxConsecutiveDays = 5,
            MinAdvanceNoticeDays = 1,
            RequiresDocumentation = false,
            AllowHalfDay = false
        },
        [LeaveType.Parental] = new LeavePolicyDto
        {
            LeaveType = LeaveType.Parental,
            MaxConsecutiveDays = 30,
            MinAdvanceNoticeDays = 14,
            RequiresDocumentation = true,
            AllowHalfDay = false
        },
        [LeaveType.Unpaid] = new LeavePolicyDto
        {
            LeaveType = LeaveType.Unpaid,
            MaxConsecutiveDays = 60,
            MinAdvanceNoticeDays = 7,
            RequiresDocumentation = false,
            AllowHalfDay = false
        }
    };

    public int CalculateBusinessDays(DateTime startDate, DateTime endDate)
    {
        if (endDate.Date < startDate.Date)
        {
            return 0;
        }

        return (endDate.Date - startDate.Date).Days + 1;
    }

    public LeaveValidationResult ValidateRequest(
        CreateLeaveRequestDto dto,
        IEnumerable<LeaveRequestDto> existingRequests)
    {
        var result = new LeaveValidationResult { IsValid = true };

        if (string.IsNullOrWhiteSpace(dto.EmployeeId))
        {
            result.Errors.Add("Employee ID is required.");
        }

        if (dto.StartDate == DateTime.MinValue || dto.EndDate == DateTime.MinValue)
        {
            result.Errors.Add("Start and end dates are required.");
            result.IsValid = false;
            return result;
        }
        if (dto.StartDate.Year != dto.EndDate.Year)
        {
            result.Errors.Add("Leave dates must fall in the same calendar year.");
            result.IsValid = false;
            return result;
        }

        if (dto.EndDate.Date < dto.StartDate.Date)
        {
            result.Errors.Add("End date cannot be earlier than start date.");
        }

        if (string.IsNullOrWhiteSpace(dto.Reason) || dto.Reason.Trim().Length < 5)
        {
            result.Errors.Add("Please provide a reason of at least 5 characters.");
        }

        var totalDays = CalculateBusinessDays(dto.StartDate, dto.EndDate);
        if (Policies.TryGetValue(dto.LeaveType, out var policy))
        {
            if (totalDays > policy.MaxConsecutiveDays)
            {
                result.Errors.Add($"Requested duration exceeds maximum {policy.MaxConsecutiveDays} consecutive days for {dto.LeaveType} leave.");
            }

            var noticeDays = (dto.StartDate.Date - DateTime.UtcNow.Date).Days;
            if (policy.MinAdvanceNoticeDays > 0 && noticeDays < policy.MinAdvanceNoticeDays)
            {
                result.Errors.Add($"{dto.LeaveType} leave requires at least {policy.MinAdvanceNoticeDays} days advance notice.");
            }
        }

        var normalizedEmployeeId = dto.EmployeeId?.Trim() ?? string.Empty;
        var hasOverlap = existingRequests.Any(r =>
            r.EmployeeId.Equals(normalizedEmployeeId, StringComparison.OrdinalIgnoreCase) &&
            r.Status != LeaveStatus.Rejected &&
            r.Status != LeaveStatus.Cancelled &&
            dto.StartDate.Date <= r.EndDate.Date &&
            dto.EndDate.Date >= r.StartDate.Date);

        if (hasOverlap)
        {
            result.Errors.Add("The requested dates overlap with an existing leave request.");
        }

        result.IsValid = result.Errors.Count == 0;
        return result;
    }

    public LeavePolicyDto? GetPolicy(LeaveType leaveType)
    {
        return Policies.TryGetValue(leaveType, out var policy) ? policy : null;
    }

    public IReadOnlyCollection<LeavePolicyDto> GetAllPolicies()
    {
        return Policies.Values;
    }
}
