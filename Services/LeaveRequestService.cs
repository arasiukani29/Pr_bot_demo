using DummyLoginApi.Models;

namespace DummyLoginApi.Services;

public class LeaveRequestService : ILeaveRequestService
{
    private readonly List<LeaveRequestDto> _requests = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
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
        var pendingStart = today.AddDays(10);
        var pendingEnd = today.AddDays(12);
        var pendingDays = _validator.CalculateBusinessDays(pendingStart, pendingEnd);

        var pendingRequest = new LeaveRequestDto
        {
            Id = Guid.NewGuid(),
            EmployeeId = "EMP-101",
            EmployeeName = "Aarav Mehta",
            Department = "Engineering",
            LeaveType = LeaveType.Annual,
            StartDate = pendingStart,
            EndDate = pendingEnd,
            TotalDays = pendingDays,
            Reason = "Family vacation out of town",
            Status = LeaveStatus.Pending,
            CreatedAt = DateTime.UtcNow.AddDays(-2)
        };

        _requests.Add(pendingRequest);
        _balanceService.TryReservePendingDaysAsync(
            pendingRequest.EmployeeId,
            pendingRequest.LeaveType,
            pendingRequest.StartDate.Year,
            pendingRequest.TotalDays).GetAwaiter().GetResult();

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

    public async Task<List<LeaveRequestDto>> GetRequestsAsync(LeaveRequestFilterDto filter)
    {
        await _gate.WaitAsync();
        try
        {
            IEnumerable<LeaveRequestDto> query = _requests;

            if (!string.IsNullOrWhiteSpace(filter.EmployeeId))
            {
                var employeeId = filter.EmployeeId.Trim();
                query = query.Where(r => r.EmployeeId.Equals(employeeId, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(filter.Department))
            {
                var department = filter.Department.Trim();
                query = query.Where(r => r.Department.Equals(department, StringComparison.OrdinalIgnoreCase));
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

            return query.OrderByDescending(r => r.CreatedAt).ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<LeaveRequestDto?> GetByIdAsync(Guid id)
    {
        await _gate.WaitAsync();
        try
        {
            return _requests.FirstOrDefault(r => r.Id == id);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<(LeaveRequestDto? Request, List<string> Errors)> CreateRequestAsync(CreateLeaveRequestDto dto)
    {
        var normalizedEmployeeId = dto.EmployeeId?.Trim() ?? string.Empty;
        var department = AuthService.DepartmentFor(normalizedEmployeeId);
        if (department is null)
        {
            return (null, new List<string> { "Unknown employee." });
        }
        dto.EmployeeId = normalizedEmployeeId;

        await _gate.WaitAsync();
        try
        {
            var validation = _validator.ValidateRequest(dto, _requests);
            if (!validation.IsValid)
            {
                return (null, validation.Errors);
            }

            var totalDays = _validator.CalculateBusinessDays(dto.StartDate, dto.EndDate);
            var reserved = await _balanceService.TryReservePendingDaysAsync(
                normalizedEmployeeId,
                dto.LeaveType,
                dto.StartDate.Year,
                totalDays);

            if (!reserved)
            {
                return (null, new List<string> { "Insufficient leave balance for the selected leave type." });
            }

            var request = new LeaveRequestDto
            {
                Id = Guid.NewGuid(),
                EmployeeId = normalizedEmployeeId,
                EmployeeName = dto.EmployeeName.Trim(),
                Department = department,
                LeaveType = dto.LeaveType,
                StartDate = dto.StartDate.Date,
                EndDate = dto.EndDate.Date,
                TotalDays = totalDays,
                Reason = dto.Reason.Trim(),
                Status = LeaveStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _requests.Add(request);
            return (request, new List<string>());
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<(LeaveRequestDto? Request, bool IsConflict, bool IsForbidden)> ReviewRequestAsync(
        Guid id,
        ReviewLeaveRequestDto dto)
    {
        var normalizedApproverId = dto.ApproverId?.Trim() ?? string.Empty;

        await _gate.WaitAsync();
        try
        {
            var request = _requests.FirstOrDefault(r => r.Id == id);
            if (request == null)
            {
                return (null, false, false);
            }

            if (request.EmployeeId.Equals(normalizedApproverId, StringComparison.OrdinalIgnoreCase))
            {
                return (null, false, true);
            }

            if (request.Status != LeaveStatus.Pending)
            {
                return (request, true, false);
            }

            if (dto.Approve)
            {
                await _balanceService.DeductApprovedDaysAsync(
                    request.EmployeeId,
                    request.LeaveType,
                    request.StartDate.Year,
                    request.TotalDays);
                request.Status = LeaveStatus.Approved;
            }
            else
            {
                await _balanceService.ReleasePendingDaysAsync(
                    request.EmployeeId,
                    request.LeaveType,
                    request.StartDate.Year,
                    request.TotalDays);
                request.Status = LeaveStatus.Rejected;
            }

            request.ApproverId = normalizedApproverId;
            request.ReviewerComment = dto.Comment;
            request.ReviewedAt = DateTime.UtcNow;

            return (request, false, false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> CancelRequestAsync(Guid id, string employeeId)
    {
        var normalizedCallerId = employeeId?.Trim() ?? string.Empty;

        await _gate.WaitAsync();
        try
        {
            var request = _requests.FirstOrDefault(r => r.Id == id);
            if (request == null ||
                !request.EmployeeId.Equals(normalizedCallerId, StringComparison.OrdinalIgnoreCase) ||
                request.Status == LeaveStatus.Cancelled ||
                request.Status == LeaveStatus.Rejected)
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
        finally
        {
            _gate.Release();
        }
    }

    public async Task<TeamLeaveSummaryDto> GetTeamSummaryAsync(string department)
    {
        var today = DateTime.UtcNow.Date;
        await _gate.WaitAsync();
        try
        {
            var deptRequests = _requests
                .Where(r => r.Department.Equals(department.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();

            return new TeamLeaveSummaryDto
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
        }
        finally
        {
            _gate.Release();
        }
    }
}
