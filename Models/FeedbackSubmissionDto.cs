namespace DummyLoginApi.Models;

using System.ComponentModel.DataAnnotations;

public class FeedbackSubmissionDto
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [RegularExpression(@"^[^@\s]+@(?:[^@\s.]+\.)+[^@\s.]+$", ErrorMessage = "Please enter a valid email address.", MatchTimeoutInMilliseconds = 200)]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [RegularExpression(@"^(?i)(general|feature|bug)$", ErrorMessage = "FeedbackType must be one of: general, feature, bug.")]
    public string FeedbackType { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Rating { get; set; }

    [Required]
    [StringLength(500)]
    public string Comments { get; set; } = string.Empty;
}
