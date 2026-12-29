namespace DummyLoginApi.Services;

using System.Collections.Concurrent;
using DummyLoginApi.Models;
using Microsoft.Extensions.Caching.Memory;

public class TodoService : ITodoService
{
    private readonly IMemoryCache _cache;
    private const string CacheKeyPrefix = "Todos_";

    public TodoService(IMemoryCache cache)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    private class UserTodoBucket
    {
        public ConcurrentDictionary<Guid, TodoItem> Items { get; } = new();
        public object Lock { get; } = new();
    }

    private UserTodoBucket GetOrCreateBucket(string owner)
    {
        var cacheKey = CacheKeyPrefix + owner;
        return _cache.GetOrCreate(cacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24);
            return new UserTodoBucket();
        })!;
    }

    private bool TryGetBucket(string owner, out UserTodoBucket bucket)
    {
        var cacheKey = CacheKeyPrefix + owner;
        return _cache.TryGetValue(cacheKey, out bucket!);
    }

    public IReadOnlyCollection<TodoItem> GetAll(string owner, string? status = null, string? q = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);

        if (!TryGetBucket(owner, out var bucket))
        {
            return Array.Empty<TodoItem>();
        }

        var query = bucket.Items.Values.AsEnumerable();

        // Validate status if provided
        if (!string.IsNullOrEmpty(status))
        {
            if (!status.Equals("All", StringComparison.OrdinalIgnoreCase) &&
                !status.Equals("Pending", StringComparison.OrdinalIgnoreCase) &&
                !status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Invalid status value. Allowed values are All, Pending, Completed.", nameof(status));
            }

            if (status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(t => !t.IsCompleted);
            }
            else if (status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(t => t.IsCompleted);
            }
        }

        if (!string.IsNullOrEmpty(q))
        {
            var term = q.Trim();
            query = query.Where(t => t.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                                     (t.Description != null && t.Description.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        return query.OrderByDescending(t => t.CreatedAt).ToList();
    }

    public TodoItem? GetById(string owner, Guid id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        if (id == Guid.Empty) return null;

        if (!TryGetBucket(owner, out var bucket))
        {
            return null;
        }

        return bucket.Items.TryGetValue(id, out var item) ? item : null;
    }

    public TodoItem Create(string owner, CreateTodoRequest request)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentNullException.ThrowIfNull(request);

        var bucket = GetOrCreateBucket(owner);

        var item = new TodoItem(
            Id: Guid.NewGuid(),
            Owner: owner,
            Title: request.Title.Trim(),
            Description: request.Description?.Trim(),
            IsCompleted: false,
            CreatedAt: DateTime.UtcNow
        );

        bucket.Items[item.Id] = item;
        return item;
    }

    public TodoItem? Update(string owner, Guid id, UpdateTodoRequest request)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentNullException.ThrowIfNull(request);

        if (id == Guid.Empty)
        {
            return null;
        }

        if (!TryGetBucket(owner, out var bucket))
        {
            return null;
        }

        lock (bucket.Lock)
        {
            if (!bucket.Items.TryGetValue(id, out var existing))
            {
                return null;
            }

            var updated = existing with
            {
                Title = request.Title.Trim(),
                Description = request.Description?.Trim(),
                IsCompleted = false
            };

            bucket.Items[id] = updated;
            return updated;
        }
    }

    public bool MarkCompleted(string owner, Guid id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        if (id == Guid.Empty) return false;

        if (!TryGetBucket(owner, out var bucket))
        {
            return false;
        }

        lock (bucket.Lock)
        {
            if (!bucket.Items.TryGetValue(id, out var existing))
            {
                return false;
            }

            var updated = existing with { IsCompleted = true };
            bucket.Items[id] = updated;
            return true;
        }
    }

    public bool Delete(string owner, Guid id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        if (id == Guid.Empty) return false;

        if (!TryGetBucket(owner, out var bucket))
        {
            return false;
        }

        return bucket.Items.TryRemove(id, out _);
    }
}
