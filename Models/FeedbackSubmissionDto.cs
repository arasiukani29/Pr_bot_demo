namespace DummyLoginApi.Models;

using System.ComponentModel.DataAnnotations;

public class FeedbackSubmissionDto
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string FeedbackType { get; set; } = "general";

    [Range(1, 5)]
    public int Rating { get; set; } = 5;

    [Required]
    [StringLength(500)]
    public string Comments { get; set; } = string.Empty;
}
