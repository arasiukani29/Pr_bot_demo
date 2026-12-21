namespace DummyLoginApi.Controllers;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Authorization;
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

    [HttpPost]
    public IActionResult SubmitFeedback([FromBody] FeedbackSubmission? request)
    {
        if (request is null)
        {
            _logger.LogWarning("Feedback submission failed: Request body is null.");
            return BadRequest(new { message = "Request body cannot be null." });
        }

        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Comments))
        {
            _logger.LogWarning("Feedback submission failed: Missing required fields.");
            return BadRequest(new { message = "Name, email, and comments are required." });
        }

        if (request.Name.Length > 100 || request.Email.Length > 150 || request.Comments.Length > 2000 || (request.FeedbackType != null && request.FeedbackType.Length > 50))
        {
            _logger.LogWarning("Feedback submission failed: One or more fields exceed maximum allowed length.");
            return BadRequest(new { message = "Name (max 100), email (max 150), feedback type (max 50), or comments (max 2000) exceeds maximum length." });
        }

        if (request.Rating < 1 || request.Rating > 5)
        {
            _logger.LogWarning("Feedback submission failed: Rating {Rating} is out of range (1-5).", request.Rating);
            return BadRequest(new { message = "Rating must be between 1 and 5." });
        }

        _logger.LogInformation("Processing feedback submission.");
        var record = _feedbackService.SubmitFeedback(request);

        _logger.LogInformation("Feedback successfully saved with referenceId '{ReferenceId}'.", record.ReferenceId);
        return Ok(new
        {
            success = true,
            message = "Thank you! Your feedback has been submitted successfully.",
            referenceId = record.ReferenceId
        });
    }

    [HttpGet]
    [Authorize]
    public IActionResult GetFeedback()
    {
        _logger.LogInformation("Retrieving all submitted feedback.");
        var records = _feedbackService.GetAllFeedback();
        return Ok(records);
    }
}
