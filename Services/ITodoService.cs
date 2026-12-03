namespace DummyLoginApi.Services;

using DummyLoginApi.Models;

/// <summary>
/// Defines operations for managing to-do items.
/// </summary>
public interface ITodoService
{
    IReadOnlyCollection<TodoItem> GetAll();
    TodoItem? GetById(Guid id);
    TodoItem Create(CreateTodoRequest request);
    bool MarkCompleted(Guid id);
    bool Delete(Guid id);
}
