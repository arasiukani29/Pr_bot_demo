namespace DummyLoginApi.Services;

using System.Collections.Concurrent;
using DummyLoginApi.Models;

/// <summary>
/// Thread-safe in-memory implementation of <see cref="ITodoService"/>.
/// </summary>
public class TodoService : ITodoService
{
    private readonly ConcurrentDictionary<Guid, TodoItem> _items = new();

    public IReadOnlyCollection<TodoItem> GetAll() =>
        _items.Values.OrderByDescending(x => x.CreatedAtUtc).ToArray();

    public TodoItem? GetById(Guid id) =>
        _items.TryGetValue(id, out var item) ? item : null;

    public TodoItem Create(CreateTodoRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = new TodoItem
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim()
        };

        _items[item.Id] = item;
        return item;
    }

    public bool MarkCompleted(Guid id)
    {
        if (!_items.TryGetValue(id, out var item))
        {
            return false;
        }

        item.IsCompleted = true;
        return true;
    }

    public bool Delete(Guid id) => _items.TryRemove(id, out _);
}
