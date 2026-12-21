namespace DummyLoginApi.Models;

public class FeedbackSubmission
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? FeedbackType { get; set; }
    public int Rating { get; set; }
    public string? Comments { get; set; }
}

public class FeedbackRecord : FeedbackSubmission
{
    public string ReferenceId { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
}
