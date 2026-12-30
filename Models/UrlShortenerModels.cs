namespace DummyLoginApi.Models;

using System.ComponentModel.DataAnnotations;

public record ShortUrlItem(
    string Code,
    string OriginalUrl,
    long ClickCount,
    DateTime CreatedUtc
);

public class CreateShortUrlRequest
{
    [Required]
    public string OriginalUrl { get; set; } = string.Empty;

    public string? CustomAlias { get; set; }
}
