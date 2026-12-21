namespace DummyLoginApi.Services;

using System.Collections.Concurrent;
using DummyLoginApi.Models;

public class FeedbackService : IFeedbackService
{
    private readonly ConcurrentBag<FeedbackItem> _feedbackStore = new();

    public FeedbackService()
    {
        // Seed initial mock data for testing and inspection
        _feedbackStore.Add(new FeedbackItem
        {
            Name = "Alice Smith",
            Email = "alice@example.com",
            FeedbackType = "general",
            Rating = 5,
            Comments = "Great overall application experience!",
            CreatedAt = DateTime.UtcNow.AddDays(-2)
        });
        _feedbackStore.Add(new FeedbackItem
        {
            Name = "Bob Jones",
            Email = "bob@example.com",
            FeedbackType = "feature",
            Rating = 4,
            Comments = "Would love to see dark mode added.",
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        });
        _feedbackStore.Add(new FeedbackItem
        {
            Name = "Charlie Brown",
            Email = "charlie@example.com",
            FeedbackType = "bug",
            Rating = 2,
            Comments = "Login page button occasionally unresponsive on mobile.",
            CreatedAt = DateTime.UtcNow.AddHours(-5)
        });
    }

    public FeedbackItem AddFeedback(FeedbackSubmissionDto submission)
    {
        ArgumentNullException.ThrowIfNull(submission);

        var item = new FeedbackItem
        {
            Name = submission.Name,
            Email = submission.Email,
            FeedbackType = submission.FeedbackType,
            Rating = submission.Rating,
            Comments = submission.Comments,
            CreatedAt = DateTime.UtcNow
        };

        _feedbackStore.Add(item);
        return item;
    }

    public PagedResult<FeedbackItem> GetFeedback(FeedbackQueryParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        IEnumerable<FeedbackItem> query = _feedbackStore;

        if (!string.IsNullOrWhiteSpace(parameters.FeedbackType))
        {
            query = query.Where(f => string.Equals(f.FeedbackType, parameters.FeedbackType.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (parameters.Rating.HasValue)
        {
            query = query.Where(f => f.Rating == parameters.Rating.Value);
        }

        var list = query.OrderByDescending(f => f.CreatedAt).ToList();
        var totalCount = list.Count;

        var pagedItems = list
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToList();

        return new PagedResult<FeedbackItem>
        {
            Items = pagedItems,
            TotalCount = totalCount,
            Page = parameters.Page,
            PageSize = parameters.PageSize
        };
    }
}
