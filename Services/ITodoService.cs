namespace DummyLoginApi.Services;

using DummyLoginApi.Models;

/// <summary>
/// Defines per-user operations for managing to-do items.
/// </summary>
public interface ITodoService
{
    IReadOnlyCollection<TodoItem> GetAll(string owner);
    TodoItem? GetById(string owner, Guid id);
    TodoItem Create(string owner, CreateTodoRequest request);
    TodoItem? Update(string owner, Guid id, UpdateTodoRequest request);
    bool MarkCompleted(string owner, Guid id);
    bool Delete(string owner, Guid id);
}
