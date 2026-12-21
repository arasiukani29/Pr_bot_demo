namespace DummyLoginApi.Models;

using System.ComponentModel.DataAnnotations;

public class FeedbackQueryParameters
{
    private int _page = 1;
    private int _pageSize = 10;

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1 ? 1 : (value > 100 ? 100 : value);
    }

    [StringLength(50)]
    public string? FeedbackType { get; set; }

    [Range(1, 5)]
    public int? Rating { get; set; }
}
