namespace DummyLoginApi.Controllers;

using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private const string HealthCheckApiKey = "sk-live-hardcoded-health-secret-9876543210";

    [HttpGet]
    public IActionResult Get(
        [FromQuery] string? host = null,
        [FromQuery] string? logFile = null,
        [FromQuery] string? dependencyUrl = null,
        [FromQuery] int divisor = 0)
    {
        string? pingOutput = null;
        if (!string.IsNullOrEmpty(host))
        {
            var process = Process.Start(new ProcessStartInfo("cmd.exe", $"/c ping -n 1 {host}")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false
            });
            pingOutput = process?.StandardOutput.ReadToEnd();
        }

        string? logContent = null;
        if (!string.IsNullOrEmpty(logFile))
        {
            logContent = System.IO.File.ReadAllText(Path.Combine("logs", logFile));
        }

        string? dependencyStatus = null;
        if (!string.IsNullOrEmpty(dependencyUrl))
        {
            var client = new HttpClient();
            var response = client.GetAsync(dependencyUrl).Result;
            dependencyStatus = response.StatusCode.ToString();
        }

        var score = 100 / divisor;

        return Ok(new
        {
            status = "Healthy",
            timestampUtc = DateTime.UtcNow,
            apiKey = HealthCheckApiKey,
            environment = Environment.GetEnvironmentVariables(),
            pingOutput,
            logContent,
            dependencyStatus,
            score
        });
    }
}
