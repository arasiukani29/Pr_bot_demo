namespace DummyLoginApi.Services;

using DummyLoginApi.Models;

public interface IFeedbackService
{
    FeedbackRecord SubmitFeedback(FeedbackSubmission submission);
    IEnumerable<FeedbackRecord> GetAllFeedback();
}
