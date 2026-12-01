using DummyLoginApi.Models;

namespace DummyLoginApi.Services;

public interface ILeaveRequestService
{
    Task<List<LeaveRequestDto>> GetRequestsAsync(LeaveRequestFilterDto filter);
    Task<LeaveRequestDto?> GetByIdAsync(Guid id);
    Task<(LeaveRequestDto? Request, List<string> Errors)> CreateRequestAsync(CreateLeaveRequestDto dto);
    Task<(LeaveRequestDto? Request, bool IsConflict, bool IsForbidden)> ReviewRequestAsync(Guid id, ReviewLeaveRequestDto dto);
    Task<bool> CancelRequestAsync(Guid id, string employeeId);
    Task<TeamLeaveSummaryDto> GetTeamSummaryAsync(string department);
}
