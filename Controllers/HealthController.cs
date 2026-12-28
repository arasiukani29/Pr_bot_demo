namespace DummyLoginApi.Controllers;

using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get([FromQuery] string? host = null)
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

        return Ok(new
        {
            status = "Healthy",
            timestampUtc = DateTime.UtcNow,
            pingOutput
        });
    }
}
