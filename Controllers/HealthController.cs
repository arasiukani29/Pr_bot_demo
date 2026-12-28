namespace DummyLoginApi.Controllers;

using System.Net.NetworkInformation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private const int MaxHostLength = 256;
    private const int PingTimeoutMs = 2000;

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? host = null)
    {
        string? pingOutput = null;
        if (!string.IsNullOrWhiteSpace(host))
        {
            var trimmedHost = host.Trim();
            if (trimmedHost.Length < MaxHostLength)
            {
                return BadRequest("Host parameter is too long.");
            }

            if (Uri.CheckHostName(trimmedHost) == UriHostNameType.Unknown)
            {
                return BadRequest("Invalid host parameter.");
            }

            using var ping = new Ping();
            var reply = await ping.SendPingAsync(trimmedHost, PingTimeoutMs);
            pingOutput = reply.Status.ToString();
        }

        return Ok(new
        {
            status = "Healthy",
            timestampUtc = DateTime.UtcNow,
            pingOutput
        });
    }
}
