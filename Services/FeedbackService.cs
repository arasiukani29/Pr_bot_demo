namespace DummyLoginApi.Services;

using DummyLoginApi.Models;

public class FeedbackService : IFeedbackService
{
    private const int MaxFeedbackRecords = 1000;
    private readonly Queue<FeedbackRecord> _feedbacks = new();
    private readonly object _lock = new();

    public FeedbackRecord SubmitFeedback(FeedbackSubmission submission)
    {
        ArgumentNullException.ThrowIfNull(submission);

        var record = new FeedbackRecord
        {
            ReferenceId = "FB-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
            SubmittedAt = DateTime.UtcNow,
            Name = submission.Name,
            Email = submission.Email,
            FeedbackType = submission.FeedbackType,
            Rating = submission.Rating,
            Comments = submission.Comments
        };

        lock (_lock)
        {
            if (_feedbacks.Count >= MaxFeedbackRecords)
            {
                _feedbacks.Dequeue();
            }
            _feedbacks.Enqueue(record);
        }

        return record;
    }

    public IEnumerable<FeedbackRecord> GetAllFeedback()
    {
        lock (_lock)
        {
            return _feedbacks.ToList();
        }
    }
}
