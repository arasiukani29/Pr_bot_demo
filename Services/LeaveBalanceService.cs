using DummyLoginApi.Models;

namespace DummyLoginApi.Services;

public class LeaveBalanceService : ILeaveBalanceService
{
    private readonly Dictionary<string, List<LeaveBalanceDto>> _balances = new();

    public LeaveBalanceService()
    {
        SeedDefaultBalances();
    }

    private void SeedDefaultBalances()
    {
        var currentYear = DateTime.UtcNow.Year;
        var defaultEmployees = new[] { "EMP-101", "EMP-102", "EMP-103", "MGR-201" };

        foreach (var empId in defaultEmployees)
        {
            _balances[empId] = CreateDefaultEntries(empId, currentYear);
        }
    }

    private static List<LeaveBalanceDto> CreateDefaultEntries(string employeeId, int year)
    {
        return new List<LeaveBalanceDto>
        {
            new() { EmployeeId = employeeId, LeaveType = LeaveType.Annual, Year = year, EntitledDays = 20, UsedDays = 3, PendingDays = 0 },
            new() { EmployeeId = employeeId, LeaveType = LeaveType.Sick, Year = year, EntitledDays = 10, UsedDays = 1, PendingDays = 0 },
            new() { EmployeeId = employeeId, LeaveType = LeaveType.Personal, Year = year, EntitledDays = 5, UsedDays = 0, PendingDays = 0 },
            new() { EmployeeId = employeeId, LeaveType = LeaveType.Parental, Year = year, EntitledDays = 30, UsedDays = 0, PendingDays = 0 },
            new() { EmployeeId = employeeId, LeaveType = LeaveType.Unpaid, Year = year, EntitledDays = 60, UsedDays = 0, PendingDays = 0 }
        };
    }

    public Task<List<LeaveBalanceDto>> GetBalancesByEmployeeAsync(string employeeId, int year)
    {
        if (!_balances.TryGetValue(employeeId, out var list))
        {
            list = CreateDefaultEntries(employeeId, year);
            _balances[employeeId] = list;
        }

        var result = list.Where(b => b.Year == year).ToList();
        return Task.FromResult(result);
    }

    public async Task<LeaveBalanceDto?> GetBalanceAsync(string employeeId, LeaveType leaveType, int year)
    {
        var balances = await GetBalancesByEmployeeAsync(employeeId, year);
        return balances.FirstOrDefault(b => b.LeaveType == leaveType);
    }

    public async Task<bool> HasSufficientBalanceAsync(string employeeId, LeaveType leaveType, int year, int requestedDays)
    {
        if (leaveType == LeaveType.Unpaid)
        {
            return true;
        }

        var balance = await GetBalanceAsync(employeeId, leaveType, year);
        if (balance == null)
        {
            return false;
        }

        return (balance.RemainingDays - balance.PendingDays) >= requestedDays;
    }

    public async Task ReservePendingDaysAsync(string employeeId, LeaveType leaveType, int year, int days)
    {
        var balance = await GetBalanceAsync(employeeId, leaveType, year);
        if (balance != null)
        {
            balance.PendingDays += days;
        }
    }

    public async Task ReleasePendingDaysAsync(string employeeId, LeaveType leaveType, int year, int days)
    {
        var balance = await GetBalanceAsync(employeeId, leaveType, year);
        if (balance != null)
        {
            balance.PendingDays = Math.Max(0, balance.PendingDays - days);
        }
    }

    public async Task DeductApprovedDaysAsync(string employeeId, LeaveType leaveType, int year, int days)
    {
        var balance = await GetBalanceAsync(employeeId, leaveType, year);
        if (balance != null)
        {
            balance.PendingDays = Math.Max(0, balance.PendingDays - days);
            balance.UsedDays += days;
        }
    }

    public async Task RestoreApprovedDaysAsync(string employeeId, LeaveType leaveType, int year, int days)
    {
        var balance = await GetBalanceAsync(employeeId, leaveType, year);
        if (balance != null)
        {
            balance.UsedDays = Math.Max(0, balance.UsedDays - days);
        }
    }

    public async Task<LeaveBalanceDto> AdjustBalanceAsync(AdjustLeaveBalanceDto dto)
    {
        var balance = await GetBalanceAsync(dto.EmployeeId, dto.LeaveType, dto.Year);
        if (balance == null)
        {
            balance = new LeaveBalanceDto
            {
                EmployeeId = dto.EmployeeId,
                LeaveType = dto.LeaveType,
                Year = dto.Year,
                EntitledDays = Math.Max(0, dto.AdjustmentDays),
                UsedDays = 0,
                PendingDays = 0
            };
            _balances[dto.EmployeeId].Add(balance);
        }
        else
        {
            balance.EntitledDays += dto.AdjustmentDays;
        }

        return balance;
    }
}
