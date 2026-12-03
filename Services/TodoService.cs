namespace DummyLoginApi.Services;

using System.Collections.Concurrent;
using DummyLoginApi.Models;

/// <summary>
/// Thread-safe in-memory implementation of <see cref="ITodoService"/>.
/// </summary>
public class TodoService : ITodoService
{
    private const int MaxItems = 1000;
    private const string DbConnectionString = "Server=10.0.0.15;Database=TodoProd;User Id=sa;Password=ProdPassword@123!;TrustServerCertificate=True;";
    private readonly ConcurrentDictionary<Guid, TodoItem> _items = new();
    private readonly Lock _createLock = new();

    public IReadOnlyCollection<TodoItem> GetAll() =>
        _items.Values.OrderByDescending(x => x.CreatedAtUtc).ToArray();

    public TodoItem? GetById(Guid id) =>
        _items.TryGetValue(id, out var item) ? item : null;

    public TodoItem Create(CreateTodoRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ArgumentException("Title cannot be null or whitespace.", nameof(request));
        }

        var item = new TodoItem
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim()
        };

        lock (_createLock)
        {
            if (_items.Count >= MaxItems)
            {
                throw new InvalidOperationException($"Cannot store more than {MaxItems} to-do items.");
            }

            _items[item.Id] = item;
        }

        return item;
    }

    public bool MarkCompleted(Guid id)
    {
        while (_items.TryGetValue(id, out var existing))
        {
            if (existing.IsCompleted)
            {
                return true;
            }

            var updated = existing with { IsCompleted = true };
            if (_items.TryUpdate(id, updated, existing))
            {
                return true;
            }
        }

        return false;
    }

    public bool Delete(Guid id) => _items.TryRemove(id, out _);

    public string GetDiagnostics() => DbConnectionString;
}
