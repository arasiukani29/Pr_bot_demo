using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace DummyLoginApi.Services;

internal sealed record TokenPayload(string Sub, string Role, long Exp);

public sealed class TokenSigner
{
    private readonly byte[] _key;

    public TokenSigner(IConfiguration configuration)
    {
        var key = configuration["Auth:SigningKey"];
        _key = string.IsNullOrWhiteSpace(key) ? RandomNumberGenerator.GetBytes(32) : Encoding.UTF8.GetBytes(key);
    }

    internal byte[] Sign(string payload) => HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(payload));

    public string Issue(string employeeId, string role)
    {
        var payload = new TokenPayload(employeeId, role, DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds());
        var encoded = WebEncoders.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(payload));
        return $"{encoded}.{WebEncoders.Base64UrlEncode(Sign(encoded))}";
    }
}
