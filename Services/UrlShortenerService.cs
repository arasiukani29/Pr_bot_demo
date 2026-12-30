namespace DummyLoginApi.Services;

using System.Collections.Concurrent;
using System.Security.Cryptography;
using DummyLoginApi.Models;
using Microsoft.Extensions.Caching.Memory;

public class UrlShortenerService : IUrlShortenerService
{
    private readonly ConcurrentDictionary<string, ShortUrlItem> _urls = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();
    private static readonly char[] AllowedChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-_".ToCharArray();

    public IEnumerable<ShortUrlItem> GetAll()
    {
        return _urls.Values.OrderByDescending(u => u.CreatedUtc);
    }

    public ShortUrlItem? GetByCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        return _urls.TryGetValue(code.Trim(), out var item) ? item : null;
    }

    public ShortUrlItem Create(CreateShortUrlRequest request, out string? errorReason)
    {
        errorReason = null;
        if (request is null || string.IsNullOrWhiteSpace(request.OriginalUrl))
        {
            errorReason = "OriginalUrl is required.";
            throw new ArgumentException(errorReason);
        }

        var originalUrl = request.OriginalUrl.Trim();

        // Validate URL: only valid absolute http or https URLs allowed
        if (!Uri.TryCreate(originalUrl, UriKind.Absolute, out var uriResult) ||
            (uriResult.Scheme != Uri.UriSchemeHttp && uriResult.Scheme != Uri.UriSchemeHttps))
        {
            errorReason = "Only valid absolute http or https URLs are allowed.";
            throw new ArgumentException(errorReason);
        }

        string code;
        if (!string.IsNullOrWhiteSpace(request.CustomAlias))
        {
            code = request.CustomAlias.Trim();
            // customAlias must be 3–32 characters using only letters, numbers, hyphens (-), or underscores (_)
            if (code.Length < 3 || code.Length > 32 || !IsValidAlias(code))
            {
                errorReason = "Custom alias must be 3-32 characters using only letters, numbers, hyphens, or underscores.";
                throw new ArgumentException(errorReason);
            }

            lock (_lock)
            {
                if (_urls.ContainsKey(code))
                {
                    errorReason = "Custom alias already exists.";
                    throw new InvalidOperationException(errorReason);
                }

                var item = new ShortUrlItem(
                    Code: code,
                    OriginalUrl: originalUrl,
                    ClickCount: 0,
                    CreatedUtc: DateTime.UtcNow
                );

                if (!_urls.TryAdd(code, item))
                {
                    errorReason = "Custom alias already exists.";
                    throw new InvalidOperationException(errorReason);
                }

                return item;
            }
        }
        else
        {
            // Generate unique short code
            lock (_lock)
            {
                for (int attempt = 0; attempt < 10; attempt++)
                {
                    code = GenerateRandomCode(6);
                    if (!_urls.ContainsKey(code))
                    {
                        var item = new ShortUrlItem(
                            Code: code,
                            OriginalUrl: originalUrl,
                            ClickCount: 0,
                            CreatedUtc: DateTime.UtcNow
                        );

                        if (_urls.TryAdd(code, item))
                        {
                            return item;
                        }
                    }
                }

                // Fallback longer code if collision
                while (true)
                {
                    code = GenerateRandomCode(8);
                    if (!_urls.ContainsKey(code))
                    {
                        var item = new ShortUrlItem(
                            Code: code,
                            OriginalUrl: originalUrl,
                            ClickCount: 0,
                            CreatedUtc: DateTime.UtcNow
                        );

                        if (_urls.TryAdd(code, item))
                        {
                            return item;
                        }
                    }
                }
            }
        }
    }

    public bool Redirect(string code, out string? originalUrl)
    {
        originalUrl = null;
        if (string.IsNullOrWhiteSpace(code)) return false;

        var trimmedCode = code.Trim();
        if (!_urls.TryGetValue(trimmedCode, out var item))
        {
            return false;
        }

        lock (_lock)
        {
            if (!_urls.TryGetValue(trimmedCode, out item))
            {
                return false;
            }

            var updated = item with { ClickCount = item.ClickCount + 1 };
            _urls[trimmedCode] = updated;
            originalUrl = updated.OriginalUrl;
            return true;
        }
    }

    public bool Delete(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return false;
        return _urls.TryRemove(code.Trim(), out _);
    }

    private static bool IsValidAlias(string alias)
    {
        foreach (var c in alias)
        {
            if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_'))
            {
                return false;
            }
        }
        return true;
    }

    private static string GenerateRandomCode(int length)
    {
        var data = new byte[length];
        RandomNumberGenerator.Fill(data);
        var chars = new char[length];
        for (int i = 0; i < length; i++)
        {
            chars[i] = AllowedChars[data[i] % AllowedChars.Length];
        }
        return new string(chars);
    }
}
