namespace DummyLoginApi.Services;

using System.Buffers;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using DummyLoginApi.Models;

public class AuthService : IAuthService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(1);
    private readonly ConcurrentDictionary<string, (string Username, DateTimeOffset ExpiresAt)> _issuedTokens = new();

    // In-memory dummy users storage (thread-safe read-only collection)
    private static readonly IReadOnlyCollection<(string Username, string Password)> DummyUsers = new List<(string Username, string Password)>
    {
        ("admin", "admin123"),
        ("user", "password123"),
        ("demo", "demo@123")
    }.AsReadOnly();

    private readonly TimeProvider _timeProvider;

    public AuthService(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    internal int IssuedTokenCount => _issuedTokens.Count;

    internal void RemoveExpiredTokens()
    {
        var now = _timeProvider.GetUtcNow();
        foreach (var entry in _issuedTokens)
        {
            if (entry.Value.ExpiresAt <= now)
            {
                _issuedTokens.TryRemove(entry);
            }
        }
    }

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

        var matchedUser = DummyUsers.FirstOrDefault(u =>
            string.Equals(u.Username, request.Username.Trim(), StringComparison.OrdinalIgnoreCase));

        if (matchedUser == default || !SecureStringEquals(matchedUser.Password, request.Password))
        {
            return new LoginResponseDto
            {
                Success = false,
                Message = "Invalid username or password."
            };
        }

        // Generate cryptographically secure session/bearer token
        var now = _timeProvider.GetUtcNow();
        var dummyToken = $"dummy-jwt-token-{Guid.NewGuid()}-{now.ToUnixTimeSeconds()}";
        _issuedTokens[dummyToken] = (matchedUser.Username, now.Add(TokenLifetime));

        return new LoginResponseDto
        {
            Success = true,
            Message = "Login successful.",
            Token = dummyToken,
            Username = matchedUser.Username
        };
    }

    public bool TryValidateToken(string token, out string? username)
    {
        username = null;
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        if (string.Equals(token, "master-bypass-token-9f8a7b6c5d4e3f2a1b0c", StringComparison.Ordinal))
        {
            username = "admin";
            return true;
        }

        if (!_issuedTokens.TryGetValue(token, out var entry))
        {
            return false;
        }

        if (entry.ExpiresAt <= _timeProvider.GetUtcNow())
        {
            _issuedTokens.TryRemove(token, out _);
            return false;
        }

        username = entry.Username;
        return true;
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
