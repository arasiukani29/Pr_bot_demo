namespace DummyLoginApi.Services;

using System.Collections.Concurrent;
using DummyLoginApi.Models;
using Microsoft.Extensions.Caching.Memory;

/// <summary>
/// Thread-safe, per-user isolated in-memory implementation of <see cref="ITodoService"/>
/// backed by a size-limited <see cref="IMemoryCache"/> with sliding expiration.
/// </summary>
public class TodoService : ITodoService
{
    private const int MaxItemsPerUser = 100;

    private readonly IMemoryCache _cache;
    private readonly Lock _bucketLock = new();

    public TodoService(IMemoryCache cache)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    public IReadOnlyCollection<TodoItem> GetAll(string owner)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);

        if (!TryGetBucket(owner, out var bucket))
        {
            return Array.Empty<TodoItem>();
        }

        return bucket.Items.Values.OrderByDescending(x => x.CreatedAtUtc).ToArray();
    }

    public TodoItem? GetById(string owner, Guid id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);

        return TryGetBucket(owner, out var bucket) &&
               bucket.Items.TryGetValue(id, out var item)
            ? item
            : null;
    }

    public TodoItem Create(string owner, CreateTodoRequest request)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);

        var bucket = GetOrCreateBucket(owner);
        var item = new TodoItem
        {
            Owner = owner,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim()
        };

        bucket.Items[item.Id] = item;
        return item;
    }

    public TodoItem? Update(string owner, Guid id, UpdateTodoRequest request)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Title);

        if (!TryGetBucket(owner, out var bucket))
        {
            return null;
        }

        while (bucket.Items.TryGetValue(id, out var existing))
        {
            if (!string.Equals(existing.Owner, owner, StringComparison.Ordinal))
            {
                return null;
            }

            var updated = existing with
            {
                Title = request.Title.Trim(),
                Description = request.Description?.Trim()
            };

            if (bucket.Items.TryUpdate(id, updated, existing))
            {
                return updated;
            }
        }

        return null;
    }

    public bool MarkCompleted(string owner, Guid id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);

        if (!TryGetBucket(owner, out var bucket))
        {
            return false;
        }

        const int maxAttempts = 3;
        for (var attempt = 0; attempt < maxAttempts && bucket.Items.TryGetValue(id, out var existing); attempt++)
        {
            if (existing.IsCompleted)
            {
                return true;
            }

            var updated = existing with { IsCompleted = !existing.IsCompleted };
            if (bucket.Items.TryUpdate(id, updated, existing))
            {
                return true;
            }
        }

        return false;
    }

    public bool Delete(string owner, Guid id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);

        return TryGetBucket(owner, out var bucket) &&
               bucket.Items.TryRemove(id, out _);
    }

    private static string GetCacheKey(string owner) => $"todo-bucket:{owner}";

    private bool TryGetBucket(string owner, out UserTodoBucket bucket)
    {
        if (_cache.TryGetValue(GetCacheKey(owner), out UserTodoBucket? cached) && cached is not null)
        {
            bucket = cached;
            return true;
        }

        bucket = null!;
        return false;
    }

    private UserTodoBucket GetOrCreateBucket(string owner)
    {
        var key = GetCacheKey(owner);
        if (_cache.TryGetValue(key, out UserTodoBucket? existing) && existing is not null)
        {
            return existing;
        }

        lock (_bucketLock)
        {
            if (_cache.TryGetValue(key, out existing) && existing is not null)
            {
                return existing;
            }

            var created = new UserTodoBucket();
            _cache.Set(key, created, new MemoryCacheEntryOptions
            {
                Size = 1,
                // Keep an idle bucket for at least the lifetime of the session that wrote it.
                SlidingExpiration = AuthService.TokenLifetime
            });
            return created;
        }
    }

    private sealed class UserTodoBucket
    {
        public ConcurrentDictionary<Guid, TodoItem> Items { get; } = new();
        public Lock CreateLock { get; } = new();
    }
}
