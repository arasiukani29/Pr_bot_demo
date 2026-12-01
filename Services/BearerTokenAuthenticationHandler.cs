using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace DummyLoginApi.Services;

public class BearerTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private static readonly byte[] EphemeralKey = RandomNumberGenerator.GetBytes(32);
    private readonly byte[] _signingKey;

    public BearerTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IConfiguration configuration)
        : base(options, logger, encoder)
    {
        var configuredKey = configuration["Auth:SigningKey"];
        _signingKey = !string.IsNullOrWhiteSpace(configuredKey)
            ? Encoding.UTF8.GetBytes(configuredKey)
            : EphemeralKey;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var headerValue = authHeader.ToString();
        if (!headerValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid authorization scheme."));
        }

        var token = headerValue["Bearer ".Length..].Trim();
        var segments = token.Split('.');
        if (segments.Length != 2)
        {
            return Task.FromResult(AuthenticateResult.Fail("Malformed token."));
        }

        byte[] payloadBytes;
        byte[] providedSignature;
        try
        {
            payloadBytes = Base64UrlDecode(segments[0]);
            providedSignature = Base64UrlDecode(segments[1]);
        }
        catch (FormatException)
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid token encoding."));
        }

        using var hmac = new HMACSHA256(_signingKey);
        var expectedSignature = hmac.ComputeHash(Encoding.UTF8.GetBytes(segments[0]));
        if (!CryptographicOperations.FixedTimeEquals(providedSignature, expectedSignature))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid token signature."));
        }

        TokenPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<TokenPayload>(payloadBytes);
        }
        catch (JsonException)
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid token payload."));
        }

        if (payload == null ||
            string.IsNullOrWhiteSpace(payload.Sub) ||
            payload.Exp <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        {
            return Task.FromResult(AuthenticateResult.Fail("Token expired or missing subject."));
        }

        var role = string.IsNullOrWhiteSpace(payload.Role) ? "Employee" : payload.Role.Trim();
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, payload.Sub.Trim()),
            new Claim(ClaimTypes.Name, payload.Sub.Trim()),
            new Claim(ClaimTypes.Role, role)
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2:
                padded += "==";
                break;
            case 3:
                padded += "=";
                break;
        }

        return Convert.FromBase64String(padded);
    }

    private sealed class TokenPayload
    {
        public string Sub { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public long Exp { get; set; }
    }
}
