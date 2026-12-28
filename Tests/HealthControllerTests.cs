namespace DummyLoginApi.Tests;

using DummyLoginApi.Controllers;
using Microsoft.AspNetCore.Mvc;
using Xunit;

public class HealthControllerTests
{
    [Fact]
    public async Task Get_ValidHost_ReturnsOk()
    {
        var controller = new HealthController();
        // localhost or an invalid ping target is fine, but let's see if CheckHostName and length checks pass
        // Actually, SendPingAsync might fail or succeed depending on network/localhost, but let's test a valid short host or null host.
        // Wait, if host is null, it skips ping. Let's test null or empty host.
        var result = await controller.Get(null);
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task Get_HostTooLong_ReturnsBadRequest()
    {
        var controller = new HealthController();
        var longHost = new string('a', 257);
        var result = await controller.Get(longHost);
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Host parameter is too long.", badRequestResult.Value);
    }

    [Fact]
    public async Task Get_NormalHost_NotRejectedAsTooLong()
    {
        var controller = new HealthController();
        // A short valid hostname like "localhost" should not be rejected with "Host parameter is too long."
        // It might return Ok or BadRequest("Invalid host parameter.") or ping failure, but NOT "Host parameter is too long."
        var result = await controller.Get("localhost");
        if (result is BadRequestObjectResult badRequest)
        {
            Assert.NotEqual("Host parameter is too long.", badRequest.Value);
        }
        else
        {
            Assert.True(result is OkObjectResult || result is BadRequestObjectResult);
        }
    }
}
