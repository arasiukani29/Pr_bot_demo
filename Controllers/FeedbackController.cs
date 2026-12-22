namespace DummyLoginApi.Controllers;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

[ApiController]
[Route("api/[controller]")]
public class FeedbackController : ControllerBase
{
    private readonly IFeedbackService _feedbackService;
    private readonly ILogger<FeedbackController> _logger;

    public FeedbackController(IFeedbackService feedbackService, ILogger<FeedbackController> logger)
    {
        _feedbackService = feedbackService ?? throw new ArgumentNullException(nameof(feedbackService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public ActionResult<PagedResult<FeedbackResponseDto>> GetFeedback([FromQuery] FeedbackQueryParameters parameters)
    {
        var sanitizedType = parameters.FeedbackType?.Replace("\r", string.Empty).Replace("\n", string.Empty);
        _logger.LogInformation("Retrieving feedback with Page: {Page}, PageSize: {PageSize}, Type: {Type}, Rating: {Rating}",
            parameters.Page, parameters.PageSize, sanitizedType, parameters.Rating);

        var result = _feedbackService.GetFeedback(parameters);
        return Ok(result);
    }

    [HttpPost]
    [EnableRateLimiting("feedback-submit")]
    public ActionResult<FeedbackItem> SubmitFeedback([FromBody] FeedbackSubmissionDto submission)
    {
        _logger.LogInformation("Processing feedback submission with rating {Rating}.", submission.Rating);
        var created = _feedbackService.AddFeedback(submission);
        return StatusCode(StatusCodes.Status201Created, created);
    }
}
