namespace DummyLoginApi.Services;

using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using DummyLoginApi.Models;

public class AuthService : IAuthService
{
    private const int MaxActiveTokens = 10000;
    private const int MaxActiveTokensPerAccount = 100;
    internal static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(8);
    private static readonly object TokenLock = new();
    private static readonly Dictionary<string, (string Username, long IssuedAt)> ActiveTokens = new();
    private static readonly Dictionary<string, int> ActiveTokenCountsByAccount = new(StringComparer.Ordinal);
    // All sessions have the same lifetime, so insertion order is also expiration order.
    private static readonly Queue<(string Token, long IssuedAt)> TokenExpirations = new();
    private static readonly Timer ExpirationTimer = new(_ => ExpireTokens(), null, Timeout.Infinite, Timeout.Infinite);

    // In-memory dummy users storage (thread-safe read-only collection)
    private static readonly IReadOnlyCollection<(string Username, string Password)> DummyUsers = new List<(string Username, string Password)>
    {
        ("admin", "admin123"),
        ("user", "password123"),
        ("demo", "demo@123")
    }.AsReadOnly();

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

        string dummyToken;
        lock (TokenLock)
        {
            var account = matchedUser.Username;
            var accountTokenCount = ActiveTokenCountsByAccount.GetValueOrDefault(account);
            if (ActiveTokens.Count >= MaxActiveTokens || accountTokenCount >= MaxActiveTokensPerAccount)
            {
                // Reclaim expired slots if the timer callback has not run yet.
                RemoveExpiredTokens(TimeProvider.System.GetTimestamp());
                accountTokenCount = ActiveTokenCountsByAccount.GetValueOrDefault(account);
                if (ActiveTokens.Count >= MaxActiveTokens || accountTokenCount >= MaxActiveTokensPerAccount)
                {
                    return new LoginResponseDto
                    {
                        Success = false,
                        Message = "Session capacity reached. Please try again later."
                    };
                }
            }

            var tokenBytes = RandomNumberGenerator.GetBytes(32);
            dummyToken = Convert.ToHexString(tokenBytes);
            var issuedAt = TimeProvider.System.GetTimestamp();
            ActiveTokens.Add(dummyToken, (account, issuedAt));
            ActiveTokenCountsByAccount[account] = accountTokenCount + 1;
            TokenExpirations.Enqueue((dummyToken, issuedAt));
            if (TokenExpirations.Count == 1)
            {
                ExpirationTimer.Change(TokenLifetime, Timeout.InfiniteTimeSpan);
            }
        }

        return new LoginResponseDto
        {
            Success = true,
            Message = "Login successful.",
            Token = dummyToken,
            Username = matchedUser.Username
        };
    }

    public bool TryValidateToken(string? token, out string? username)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            username = null;
            return false;
        }

        lock (TokenLock)
        {
            if (ActiveTokens.TryGetValue(token.Trim(), out var session) &&
                TimeProvider.System.GetElapsedTime(session.IssuedAt) < TokenLifetime)
            {
                username = session.Username;
                return true;
            }
        }

        username = null;
        return false;
    }

    private static void ExpireTokens()
    {
        lock (TokenLock)
        {
            var now = TimeProvider.System.GetTimestamp();
            RemoveExpiredTokens(now);
            if (TokenExpirations.TryPeek(out var next))
            {
                var remaining = TokenLifetime - TimeProvider.System.GetElapsedTime(next.IssuedAt, now);
                ExpirationTimer.Change(remaining < TimeSpan.FromMilliseconds(1) ? TimeSpan.FromMilliseconds(1) : remaining,
                    Timeout.InfiniteTimeSpan);
            }
        }
    }

    private static void RemoveExpiredTokens(long now)
    {
        while (TokenExpirations.TryPeek(out var next) &&
               TimeProvider.System.GetElapsedTime(next.IssuedAt, now) >= TokenLifetime)
        {
            TokenExpirations.Dequeue();
            if (ActiveTokens.Remove(next.Token, out var session))
            {
                var remaining = ActiveTokenCountsByAccount[session.Username] - 1;
                if (remaining == 0)
                {
                    ActiveTokenCountsByAccount.Remove(session.Username);
                }
                else
                {
                    ActiveTokenCountsByAccount[session.Username] = remaining;
                }
            }
        }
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
