namespace DummyLoginApi.Services;

using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using DummyLoginApi.Models;

public class AuthService(TokenSigner signer) : IAuthService
{
    private sealed record Account(string Username, string Password, string EmployeeId, string Role, string Department);
    private static readonly Account[] Accounts =
    [
        new("admin", "admin123", "MGR-201", "Admin", "Engineering"),
        new("user", "password123", "EMP-101", "Employee", "Engineering"),
        new("demo", "demo@123", "EMP-102", "Employee", "Engineering")
    ];

    internal static string? DepartmentFor(string employeeId) =>
        Accounts.FirstOrDefault(a => a.EmployeeId == employeeId)?.Department;

    public LoginResponseDto Authenticate(LoginRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return new LoginResponseDto
            {
                Success = false,
                Message = "Username and password cannot be empty."
            };
        }

        var matchedUser = Accounts.FirstOrDefault(u =>
            string.Equals(u.Username, request.Username.Trim(), StringComparison.OrdinalIgnoreCase));

        if (matchedUser == default || !SecureStringEquals(matchedUser.Password, request.Password))
        {
            return new LoginResponseDto
            {
                Success = false,
                Message = "Invalid username or password."
            };
        }

        return new LoginResponseDto
        {
            Success = true,
            Message = "Login successful.",
            Token = signer.Issue(matchedUser.EmployeeId, matchedUser.Role),
            EmployeeId = matchedUser.EmployeeId,
            Department = matchedUser.Department,
            Role = matchedUser.Role,
            Username = matchedUser.Username
        };
    }

    private static bool SecureStringEquals(string a, string b)
    {
        var spanA = a.AsSpan();
        var spanB = b.AsSpan();

        // Fast length check
        if (spanA.Length != spanB.Length)
        {
            return false;
        }

        byte[] bytesA = ArrayPool<byte>.Shared.Rent(Encoding.UTF8.GetByteCount(spanA));
        byte[] bytesB = ArrayPool<byte>.Shared.Rent(Encoding.UTF8.GetByteCount(spanB));
        try
        {
            int lenA = Encoding.UTF8.GetBytes(spanA, bytesA);
            int lenB = Encoding.UTF8.GetBytes(spanB, bytesB);
            if (lenA != lenB)
            {
                return false;
            }
            return CryptographicOperations.FixedTimeEquals(bytesA.AsSpan(0, lenA), bytesB.AsSpan(0, lenB));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(bytesA, clearArray: true);
            ArrayPool<byte>.Shared.Return(bytesB, clearArray: true);
        }
    }
}
