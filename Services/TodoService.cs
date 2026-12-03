namespace DummyLoginApi.Services;

using System.Collections.Concurrent;
using DummyLoginApi.Models;
using Microsoft.Extensions.Caching.Memory;

/// <summary>
/// Thread-safe in-memory implementation of <see cref="ITodoService"/>
/// backed by a size-limited <see cref="IMemoryCache"/> with sliding expiration.
/// </summary>
public class TodoService : ITodoService
{
    private const string CacheKey = "todo-items-store";
    private const int MaxItems = 1000;
    private static readonly TimeSpan StoreSlidingExpiration = TimeSpan.FromHours(1);

    private readonly IMemoryCache _cache;
    private readonly Lock _storeLock = new();

    public TodoService(IMemoryCache cache)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    public IReadOnlyCollection<TodoItem> GetAll()
    {
        if (!TryGetStore(out var store))
        {
            return Array.Empty<TodoItem>();
        }

        return store.Items.Values.OrderByDescending(x => x.CreatedAtUtc).ToArray();
    }

    public TodoItem? GetById(Guid id)
    {
        return TryGetStore(out var store) &&
               store.Items.TryGetValue(id, out var item)
            ? item
            : null;
    }

    public TodoItem Create(CreateTodoRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ArgumentException("Title cannot be null or whitespace.", nameof(request));
        }

        var store = GetOrCreateStore();
        var item = new TodoItem
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim()
        };

        lock (store.CreateLock)
        {
            if (store.Items.Count >= MaxItems)
            {
                throw new InvalidOperationException($"Cannot store more than {MaxItems} to-do items.");
            }

            store.Items[item.Id] = item;
        }

        return item;
    }

    public bool MarkCompleted(Guid id)
    {
        if (!TryGetStore(out var store))
        {
            return false;
        }

        const int maxAttempts = 3;
        for (var attempt = 0; attempt < maxAttempts && store.Items.TryGetValue(id, out var existing); attempt++)
        {
            if (existing.IsCompleted)
            {
                return true;
            }

            var updated = existing with { IsCompleted = true };
            if (store.Items.TryUpdate(id, updated, existing))
            {
                return true;
            }
        }

        return false;
    }

    public bool Delete(Guid id)
    {
        return TryGetStore(out var store) &&
               store.Items.TryRemove(id, out _);
    }

    private bool TryGetStore(out TodoStore store)
    {
        if (_cache.TryGetValue(CacheKey, out TodoStore? cached) && cached is not null)
        {
            store = cached;
            return true;
        }

        store = null!;
        return false;
    }

    private TodoStore GetOrCreateStore()
    {
        if (_cache.TryGetValue(CacheKey, out TodoStore? existing) && existing is not null)
        {
            return existing;
        }

        lock (_storeLock)
        {
            if (_cache.TryGetValue(CacheKey, out existing) && existing is not null)
            {
                return existing;
            }

            var created = new TodoStore();
            _cache.Set(CacheKey, created, new MemoryCacheEntryOptions
            {
                Size = 1,
                SlidingExpiration = StoreSlidingExpiration
            });
            return created;
        }
    }

    private sealed class TodoStore
    {
        public ConcurrentDictionary<Guid, TodoItem> Items { get; } = new();
        public Lock CreateLock { get; } = new();
    }
}
