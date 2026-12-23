namespace DummyLoginApi.Controllers;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequestDto? request)
    {
        if (request is null)
        {
            _logger.LogWarning("Login attempt failed: Request body is null.");
            return BadRequest(new { message = "Request body cannot be null." });
        }

        if (!ModelState.IsValid)
        {
            _logger.LogWarning(
                "Login attempt failed: Invalid model state for user '{Username}'.",
                request.Username
            );
            return BadRequest(ModelState);
        }

        _logger.LogInformation("Processing login attempt for user '{Username}'.", request.Username);

        var result = _authService.Authenticate(request);

        if (result is null || !result.Success)
        {
            _logger.LogWarning("Authentication failed for user '{Username}'.", request.Username);
            return Ok(
                result ?? new LoginResponseDto { Success = false, Message = "Invalid username or password." }
            );
        }

        _logger.LogInformation("User '{Username}' authenticated successfully.", request.Username);
        return Ok(result);
    }

    [HttpGet("me")]
    public IActionResult GetCurrentUser()
    {
        var authHeader = Request.Headers["Authorization"].ToString();
        var token = authHeader["Bearer ".Length..].Trim();

        if (_authService.ValidateToken(token, out var username))
        {
            return Ok(new { username });
        }

        return Unauthorized(new { message = "Invalid or expired token." });
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        var authHeader = Request.Headers["Authorization"].ToString();
        if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return Unauthorized(new { message = "Missing or invalid authorization header." });
        }

        var token = authHeader["Bearer ".Length..].Trim();
        var success = _authService.Logout(token);

        if (success)
        {
            _logger.LogInformation("Token successfully logged out.");
            return Ok(new { message = "Logged out successfully." });
        }

        return Unauthorized(new { message = "Invalid or already logged-out token." });
    }
}
