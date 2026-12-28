namespace DummyLoginApi.Services;

using DummyLoginApi.Models;

public interface ITodoService
{
    IReadOnlyCollection<TodoItem> GetAll(string owner);
    TodoItem? GetById(string owner, Guid id);
    TodoItem Create(string owner, CreateTodoRequest request);
    TodoItem? Update(string owner, Guid id, UpdateTodoRequest request);
    bool MarkCompleted(string owner, Guid id);
    bool Delete(string owner, Guid id);
    TodoStatsResponse GetStats(string owner);
}
