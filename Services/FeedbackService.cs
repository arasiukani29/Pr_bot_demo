namespace DummyLoginApi.Services;

using DummyLoginApi.Models;

public class FeedbackService : IFeedbackService
{
    private const int MaxStoredItems = 1000;
    private readonly object _storeLock = new();
    private readonly Queue<FeedbackItem> _feedbackStore = new();
    private DateTime _lastCreatedAt = DateTime.MinValue;

    public FeedbackService()
    {
        // Seed initial mock data for testing and inspection
        _feedbackStore.Enqueue(new FeedbackItem
        {
            Name = "Alice Smith",
            Email = "alice@example.com",
            FeedbackType = "general",
            Rating = 5,
            Comments = "Great overall application experience!",
            CreatedAt = DateTime.UtcNow.AddDays(-2)
        });
        _feedbackStore.Enqueue(new FeedbackItem
        {
            Name = "Bob Jones",
            Email = "bob@example.com",
            FeedbackType = "feature",
            Rating = 4,
            Comments = "Would love to see dark mode added.",
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        });
        _feedbackStore.Enqueue(new FeedbackItem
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
        ArgumentException.ThrowIfNullOrWhiteSpace(submission.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(submission.Email);
        ArgumentException.ThrowIfNullOrWhiteSpace(submission.FeedbackType);
        ArgumentException.ThrowIfNullOrWhiteSpace(submission.Comments);
        ArgumentOutOfRangeException.ThrowIfLessThan(submission.Rating, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(submission.Rating, 5);

        var item = new FeedbackItem
        {
            Name = submission.Name.Trim(),
            Email = submission.Email.Trim(),
            FeedbackType = submission.FeedbackType.Trim().ToLowerInvariant(),
            Rating = submission.Rating,
            Comments = submission.Comments.Trim()
        };

        lock (_storeLock)
        {
            var now = DateTime.UtcNow;
            item.CreatedAt = now <= _lastCreatedAt ? _lastCreatedAt.AddTicks(1) : now;
            _lastCreatedAt = item.CreatedAt;
            while (_feedbackStore.Count >= MaxStoredItems)
            {
                _feedbackStore.Dequeue();
            }

            _feedbackStore.Enqueue(item);
        }

        return new FeedbackItem
        {
            Id = item.Id,
            Name = item.Name,
            Email = item.Email,
            FeedbackType = item.FeedbackType,
            Rating = item.Rating,
            Comments = item.Comments,
            CreatedAt = item.CreatedAt
        };
    }

    public PagedResult<FeedbackResponseDto> GetFeedback(FeedbackQueryParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        List<FeedbackItem> snapshot;
        lock (_storeLock)
        {
            snapshot = _feedbackStore.ToList();
        }

        IEnumerable<FeedbackItem> query = snapshot;

        if (!string.IsNullOrWhiteSpace(parameters.FeedbackType))
        {
            var feedbackType = parameters.FeedbackType.Trim();
            query = query.Where(f => string.Equals(f.FeedbackType, feedbackType, StringComparison.OrdinalIgnoreCase));
        }

        if (parameters.Rating.HasValue)
        {
            query = query.Where(f => f.Rating == parameters.Rating.Value);
        }

        var list = query
            .OrderByDescending(f => f.CreatedAt)
            .ThenBy(f => f.Id)
            .ToList();
        var totalCount = list.Count;

        var offset = (long)(parameters.Page - 1) * parameters.PageSize;
        var pagedItems = offset >= totalCount
            ? new List<FeedbackResponseDto>()
            : list
                .Skip((int)offset)
                .Take(parameters.PageSize)
                .Select(f => new FeedbackResponseDto
                {
                    Id = f.Id,
                    Name = f.Name,
                    FeedbackType = f.FeedbackType,
                    Rating = f.Rating,
                    Comments = f.Comments,
                    CreatedAt = f.CreatedAt
                })
                .ToList();

        return new PagedResult<FeedbackResponseDto>
        {
            Items = pagedItems,
            TotalCount = totalCount,
            Page = parameters.Page,
            PageSize = parameters.PageSize
        };
    }
}
