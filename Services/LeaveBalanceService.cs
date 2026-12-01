using DummyLoginApi.Models;

namespace DummyLoginApi.Services;

public class LeaveBalanceService : ILeaveBalanceService
{
    private readonly Dictionary<string, List<LeaveBalanceDto>> _balances = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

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

    private List<LeaveBalanceDto> GetOrCreateYearEntries(string employeeId, int year)
    {
        var normalizedId = employeeId.Trim();
        if (!_balances.TryGetValue(normalizedId, out var list))
        {
            list = new List<LeaveBalanceDto>();
            _balances[normalizedId] = list;
        }

        if (!list.Any(b => b.Year == year))
        {
            list.AddRange(CreateDefaultEntries(normalizedId, year));
        }

        return list;
    }

    public Task<List<LeaveBalanceDto>> GetBalancesByEmployeeAsync(string employeeId, int year)
    {
        lock (_lock)
        {
            var list = GetOrCreateYearEntries(employeeId, year);
            var result = list.Where(b => b.Year == year).Select(b => new LeaveBalanceDto
            {
                EmployeeId = b.EmployeeId,
                LeaveType = b.LeaveType,
                Year = b.Year,
                EntitledDays = b.EntitledDays,
                UsedDays = b.UsedDays,
                PendingDays = b.PendingDays
            }).ToList();
            return Task.FromResult(result);
        }
    }

    public Task<LeaveBalanceDto?> GetBalanceAsync(string employeeId, LeaveType leaveType, int year)
    {
        lock (_lock)
        {
            var list = GetOrCreateYearEntries(employeeId, year);
            var balance = list.FirstOrDefault(b => b.Year == year && b.LeaveType == leaveType);
            return Task.FromResult(balance);
        }
    }

    public Task<bool> TryReservePendingDaysAsync(string employeeId, LeaveType leaveType, int year, int days)
    {
        lock (_lock)
        {
            var list = GetOrCreateYearEntries(employeeId, year);
            var balance = list.FirstOrDefault(b => b.Year == year && b.LeaveType == leaveType);
            if (balance == null)
            {
                return Task.FromResult(false);
            }

            if (leaveType != LeaveType.Unpaid && (balance.RemainingDays - balance.PendingDays) < days)
            {
                return Task.FromResult(false);
            }

            balance.PendingDays += days;
            return Task.FromResult(true);
        }
    }

    public Task ReleasePendingDaysAsync(string employeeId, LeaveType leaveType, int year, int days)
    {
        lock (_lock)
        {
            var list = GetOrCreateYearEntries(employeeId, year);
            var balance = list.FirstOrDefault(b => b.Year == year && b.LeaveType == leaveType);
            if (balance != null)
            {
                balance.PendingDays = Math.Max(0, balance.PendingDays - days);
            }
        }

        return Task.CompletedTask;
    }

    public Task DeductApprovedDaysAsync(string employeeId, LeaveType leaveType, int year, int days)
    {
        lock (_lock)
        {
            var list = GetOrCreateYearEntries(employeeId, year);
            var balance = list.FirstOrDefault(b => b.Year == year && b.LeaveType == leaveType);
            if (balance != null)
            {
                balance.PendingDays = Math.Max(0, balance.PendingDays - days);
                balance.UsedDays += days;
            }
        }

        return Task.CompletedTask;
    }

    public Task RestoreApprovedDaysAsync(string employeeId, LeaveType leaveType, int year, int days)
    {
        lock (_lock)
        {
            var list = GetOrCreateYearEntries(employeeId, year);
            var balance = list.FirstOrDefault(b => b.Year == year && b.LeaveType == leaveType);
            if (balance != null)
            {
                balance.UsedDays = Math.Max(0, balance.UsedDays - days);
            }
        }

        return Task.CompletedTask;
    }

    public Task<LeaveBalanceDto> AdjustBalanceAsync(AdjustLeaveBalanceDto dto)
    {
        lock (_lock)
        {
            var list = GetOrCreateYearEntries(dto.EmployeeId, dto.Year);
            var balance = list.FirstOrDefault(b => b.Year == dto.Year && b.LeaveType == dto.LeaveType);
            if (balance == null)
            {
                balance = new LeaveBalanceDto
                {
                    EmployeeId = dto.EmployeeId.Trim(),
                    LeaveType = dto.LeaveType,
                    Year = dto.Year,
                    EntitledDays = Math.Max(0, dto.AdjustmentDays),
                    UsedDays = 0,
                    PendingDays = 0
                };
                list.Add(balance);
            }
            else
            {
                balance.EntitledDays += dto.AdjustmentDays;
            }

            return Task.FromResult(balance);
        }
    }
}
