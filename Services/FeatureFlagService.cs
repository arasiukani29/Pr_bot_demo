namespace DummyLoginApi.Services;

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using DummyLoginApi.Models;

public class FeatureFlagService : IFeatureFlagService
{
    private readonly ConcurrentDictionary<string, FeatureFlag> _flags = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    public static bool IsValidKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        var trimmed = key.Trim();
        if (trimmed.Length < 3 || trimmed.Length > 64)
        {
            return false;
        }

        foreach (char c in trimmed)
        {
            if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_'))
            {
                return false;
            }
        }

        return true;
    }

    public IReadOnlyCollection<FeatureFlag> GetAll()
    {
        lock (_lock)
        {
            return _flags.Values
                .Select(f => f.Clone())
                .OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }

    public FeatureFlag? GetByKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        var trimmedKey = key.Trim();
        lock (_lock)
        {
            return _flags.TryGetValue(trimmedKey, out var flag) ? flag.Clone() : null;
        }
    }

    public FeatureFlag Create(CreateFeatureFlagRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var trimmedKey = request.Key?.Trim() ?? string.Empty;

        lock (_lock)
        {
            if (_flags.ContainsKey(trimmedKey))
            {
                throw new InvalidOperationException($"Feature flag with key '{trimmedKey}' already exists.");
            }

            if (!IsValidKey(trimmedKey))
            {
                throw new ArgumentException("Key must be 3-64 characters long and contain only lowercase letters, numbers, hyphens, or underscores.", nameof(request));
            }

            if (request.RolloutPercentage < 0 || request.RolloutPercentage > 100)
            {
                throw new ArgumentException("Rollout percentage must be between 0 and 100.", nameof(request));
            }

            var now = DateTime.UtcNow;
            var flag = new FeatureFlag
            {
                Key = trimmedKey,
                Description = request.Description?.Trim(),
                IsEnabled = request.IsEnabled,
                RolloutPercentage = request.RolloutPercentage,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            _flags[trimmedKey] = flag;
            return flag.Clone();
        }
    }

    public FeatureFlag? Update(string key, UpdateFeatureFlagRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        if (request.RolloutPercentage.HasValue && (request.RolloutPercentage.Value < 0 || request.RolloutPercentage.Value > 100))
        {
            throw new ArgumentException("Rollout percentage must be between 0 and 100.", nameof(request));
        }

        var trimmedKey = key.Trim();

        lock (_lock)
        {
            if (!_flags.TryGetValue(trimmedKey, out var flag))
            {
                return null;
            }

            if (request.Description != null)
            {
                flag.Description = request.Description.Trim();
            }

            if (request.IsEnabled.HasValue)
            {
                flag.IsEnabled = request.IsEnabled.Value;
            }

            if (request.RolloutPercentage.HasValue)
            {
                flag.RolloutPercentage = request.RolloutPercentage.Value;
            }

            flag.UpdatedUtc = DateTime.UtcNow;

            return flag.Clone();
        }
    }

    public FeatureFlagEvaluationResult? Evaluate(string key, string? userId)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        var trimmedKey = key.Trim();
        FeatureFlag? flag;

        lock (_lock)
        {
            if (!_flags.TryGetValue(trimmedKey, out flag))
            {
                return null;
            }
            flag = flag.Clone();
        }

        if (!flag.IsEnabled)
        {
            return new FeatureFlagEvaluationResult(flag.Key, false);
        }

        if (flag.RolloutPercentage == 100)
        {
            return new FeatureFlagEvaluationResult(flag.Key, true);
        }

        if (flag.RolloutPercentage == 0)
        {
            return new FeatureFlagEvaluationResult(flag.Key, false);
        }

        var trimmedUserId = userId?.Trim();
        if (string.IsNullOrWhiteSpace(trimmedUserId))
        {
            return new FeatureFlagEvaluationResult(flag.Key, false);
        }

        int bucket = GetBucket(flag.Key, trimmedUserId);
        bool isEnabled = bucket < flag.RolloutPercentage;

        return new FeatureFlagEvaluationResult(flag.Key, isEnabled);
    }

    public bool Delete(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        var trimmedKey = key.Trim();
        lock (_lock)
        {
            return _flags.TryRemove(trimmedKey, out _);
        }
    }

    private static int GetBucket(string key, string userId)
    {
        var input = key + userId;
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = SHA256.HashData(bytes);
        uint value = BitConverter.ToUInt32(hash, 0);
        return (int)(value % 100);
    }
}
