namespace DummyLoginApi.Models;

using System.ComponentModel.DataAnnotations;

public record PollOption(
    Guid Id,
    string Text,
    int VoteCount,
    double Percentage
);

public record Poll(
    Guid Id,
    string Question,
    List<PollOption> Options,
    int TotalVotes,
    bool IsClosed,
    DateTime CreatedUtc
);

public class CreatePollRequest
{
    [Required]
    public string? Question { get; set; }

    [Required]
    public List<string>? Options { get; set; }
}

public class VoteRequest
{
    [Required]
    public Guid OptionId { get; set; }
}
