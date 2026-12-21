namespace DummyLoginApi.Services;

using DummyLoginApi.Models;

public interface IFeedbackService
{
    FeedbackItem AddFeedback(FeedbackSubmissionDto submission);
    PagedResult<FeedbackResponseDto> GetFeedback(FeedbackQueryParameters parameters);
}
