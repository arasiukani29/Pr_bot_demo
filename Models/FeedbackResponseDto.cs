namespace DummyLoginApi.Models;

public class FeedbackResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FeedbackType { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Comments { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
