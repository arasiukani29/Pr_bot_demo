namespace DummyLoginApi.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Represents an immutable to-do item managed by the API.
/// </summary>
public record TodoItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Owner { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsCompleted { get; init; }
    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Request payload for creating a new to-do item.
/// </summary>
public class CreateTodoRequest
{
    [Required]
    [StringLength(120, MinimumLength = 1)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Title cannot be empty or whitespace.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}

/// <summary>
/// Request payload for updating an existing to-do item.
/// </summary>
public class UpdateTodoRequest
{
    [Required]
    [StringLength(120, MinimumLength = 1)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Title cannot be empty or whitespace.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}
