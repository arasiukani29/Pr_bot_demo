using DummyLoginApi.Models;

namespace DummyLoginApi.Services;

public class LeaveRequestService : ILeaveRequestService
{
    private readonly List<LeaveRequestDto> _requests = new();
    private readonly ILeaveBalanceService _balanceService;
    private readonly LeavePolicyValidator _validator;

    public LeaveRequestService(ILeaveBalanceService balanceService, LeavePolicyValidator validator)
    {
        _balanceService = balanceService;
        _validator = validator;
        SeedSampleRequests();
    }

    private void SeedSampleRequests()
    {
        var today = DateTime.UtcNow.Date;
        _requests.Add(new LeaveRequestDto
        {
            Id = Guid.NewGuid(),
            EmployeeId = "EMP-101",
            EmployeeName = "Aarav Mehta",
            Department = "Engineering",
            LeaveType = LeaveType.Annual,
            StartDate = today.AddDays(10),
            EndDate = today.AddDays(12),
            TotalDays = 3,
            Reason = "Family vacation out of town",
            Status = LeaveStatus.Pending,
            CreatedAt = DateTime.UtcNow.AddDays(-2)
        });

        _requests.Add(new LeaveRequestDto
        {
            Id = Guid.NewGuid(),
            EmployeeId = "EMP-102",
            EmployeeName = "Priya Nair",
            Department = "Engineering",
            LeaveType = LeaveType.Sick,
            StartDate = today.AddDays(-5),
            EndDate = today.AddDays(-5),
            TotalDays = 1,
            Reason = "Medical appointment and recovery",
            Status = LeaveStatus.Approved,
            ApproverId = "MGR-201",
            ReviewerComment = "Approved. Take care.",
            CreatedAt = DateTime.UtcNow.AddDays(-6),
            ReviewedAt = DateTime.UtcNow.AddDays(-5)
        });
    }

    public Task<List<LeaveRequestDto>> GetRequestsAsync(LeaveRequestFilterDto filter)
    {
        IEnumerable<LeaveRequestDto> query = _requests;

        if (!string.IsNullOrWhiteSpace(filter.EmployeeId))
        {
            query = query.Where(r => r.EmployeeId.Equals(filter.EmployeeId, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(filter.Department))
        {
            query = query.Where(r => r.Department.Equals(filter.Department, StringComparison.OrdinalIgnoreCase));
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(r => r.Status == filter.Status.Value);
        }

        if (filter.LeaveType.HasValue)
        {
            query = query.Where(r => r.LeaveType == filter.LeaveType.Value);
        }

        if (filter.FromDate.HasValue)
        {
            query = query.Where(r => r.StartDate.Date >= filter.FromDate.Value.Date);
        }

        if (filter.ToDate.HasValue)
        {
            query = query.Where(r => r.EndDate.Date <= filter.ToDate.Value.Date);
        }

        var results = query.OrderByDescending(r => r.CreatedAt).ToList();
        return Task.FromResult(results);
    }

    public Task<LeaveRequestDto?> GetByIdAsync(Guid id)
    {
        var request = _requests.FirstOrDefault(r => r.Id == id);
        return Task.FromResult(request);
    }

    public async Task<(LeaveRequestDto? Request, List<string> Errors)> CreateRequestAsync(CreateLeaveRequestDto dto)
    {
        var validation = _validator.ValidateRequest(dto, _requests);
        if (!validation.IsValid)
        {
            return (null, validation.Errors);
        }

        var totalDays = _validator.CalculateBusinessDays(dto.StartDate, dto.EndDate);
        var hasBalance = await _balanceService.HasSufficientBalanceAsync(
            dto.EmployeeId,
            dto.LeaveType,
            dto.StartDate.Year,
            totalDays);

        if (!hasBalance)
        {
            return (null, new List<string> { "Insufficient leave balance for the selected leave type." });
        }

        var request = new LeaveRequestDto
        {
            Id = Guid.NewGuid(),
            EmployeeId = dto.EmployeeId.Trim(),
            EmployeeName = dto.EmployeeName.Trim(),
            Department = dto.Department.Trim(),
            LeaveType = dto.LeaveType,
            StartDate = dto.StartDate.Date,
            EndDate = dto.EndDate.Date,
            TotalDays = totalDays,
            Reason = dto.Reason.Trim(),
            Status = LeaveStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _requests.Add(request);
        await _balanceService.ReservePendingDaysAsync(request.EmployeeId, request.LeaveType, request.StartDate.Year, totalDays);

        return (request, new List<string>());
    }

    public async Task<LeaveRequestDto?> ReviewRequestAsync(Guid id, ReviewLeaveRequestDto dto)
    {
        var request = _requests.FirstOrDefault(r => r.Id == id);
        if (request == null)
        {
            return null;
        }

        request.ApproverId = dto.ApproverId;
        request.ReviewerComment = dto.Comment;
        request.ReviewedAt = DateTime.UtcNow;

        if (dto.Approve)
        {
            request.Status = LeaveStatus.Approved;
            await _balanceService.DeductApprovedDaysAsync(
                request.EmployeeId,
                request.LeaveType,
                request.StartDate.Year,
                request.TotalDays);
        }
        else
        {
            request.Status = LeaveStatus.Rejected;
            await _balanceService.ReleasePendingDaysAsync(
                request.EmployeeId,
                request.LeaveType,
                request.StartDate.Year,
                request.TotalDays);
        }

        return request;
    }

    public async Task<bool> CancelRequestAsync(Guid id, string employeeId)
    {
        var request = _requests.FirstOrDefault(r => r.Id == id);
        if (request == null || request.Status == LeaveStatus.Cancelled || request.Status == LeaveStatus.Rejected)
        {
            return false;
        }

        if (request.Status == LeaveStatus.Pending)
        {
            await _balanceService.ReleasePendingDaysAsync(
                request.EmployeeId,
                request.LeaveType,
                request.StartDate.Year,
                request.TotalDays);
        }
        else if (request.Status == LeaveStatus.Approved)
        {
            await _balanceService.RestoreApprovedDaysAsync(
                request.EmployeeId,
                request.LeaveType,
                request.StartDate.Year,
                request.TotalDays);
        }

        request.Status = LeaveStatus.Cancelled;
        return true;
    }

    public Task<TeamLeaveSummaryDto> GetTeamSummaryAsync(string department)
    {
        var today = DateTime.UtcNow.Date;
        var deptRequests = _requests
            .Where(r => r.Department.Equals(department, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var summary = new TeamLeaveSummaryDto
        {
            Department = department,
            TotalEmployees = deptRequests.Select(r => r.EmployeeId).Distinct().Count(),
            PendingCount = deptRequests.Count(r => r.Status == LeaveStatus.Pending),
            ApprovedTodayCount = deptRequests.Count(r =>
                r.Status == LeaveStatus.Approved &&
                r.StartDate.Date <= today &&
                r.EndDate.Date >= today),
            UpcomingLeaves = deptRequests
                .Where(r => r.Status == LeaveStatus.Approved && r.StartDate.Date >= today)
                .OrderBy(r => r.StartDate)
                .Take(10)
                .ToList()
        };

        return Task.FromResult(summary);
    }
}
