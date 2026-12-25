namespace DummyLoginApi.Models;

using System.ComponentModel.DataAnnotations;

public record TodoItem(
    Guid Id,
    string Owner,
    string Title,
    string? Description,
    bool IsCompleted,
    DateTime CreatedAt
);

public class CreateTodoRequest
{
    [Required]
    [StringLength(120, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}

public class UpdateTodoRequest
{
    [Required]
    [StringLength(120, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}
