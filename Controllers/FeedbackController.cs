namespace DummyLoginApi.Controllers;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Mvc;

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
    public ActionResult<PagedResult<FeedbackItem>> GetFeedback([FromQuery] FeedbackQueryParameters parameters)
    {
        _logger.LogInformation("Retrieving feedback with Page: {Page}, PageSize: {PageSize}, Type: {Type}, Rating: {Rating}",
            parameters.Page, parameters.PageSize, parameters.FeedbackType, parameters.Rating);

        var result = _feedbackService.GetFeedback(parameters);
        return Ok(result);
    }

    [HttpPost]
    public ActionResult<FeedbackItem> SubmitFeedback([FromBody] FeedbackSubmissionDto? submission)
    {
        if (submission is null)
        {
            _logger.LogWarning("Feedback submission failed: Request body is null.");
            return BadRequest(new { message = "Request body cannot be null." });
        }

        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Feedback submission failed: Invalid model state.");
            return BadRequest(ModelState);
        }

        _logger.LogInformation("Processing feedback submission from '{Email}'.", submission.Email);
        var created = _feedbackService.AddFeedback(submission);
        return CreatedAtAction(nameof(GetFeedback), new { id = created.Id }, created);
    }
}
