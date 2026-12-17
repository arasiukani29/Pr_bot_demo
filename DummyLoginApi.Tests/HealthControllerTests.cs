namespace DummyLoginApi.Tests;

using DummyLoginApi.Controllers;
using Microsoft.AspNetCore.Mvc;
using Xunit;

public class HealthControllerTests
{
    [Fact]
    public void GetHealth_ReturnsOkStatusAndValidTimestamp()
    {
        var controller = new HealthController();

        var result = controller.GetHealth();

        var okResult = Assert.IsType<OkObjectResult>(result);
        var value = okResult.Value;
        
        Assert.NotNull(value);

        var statusProp = value.GetType().GetProperty("status");
        var timestampProp = value.GetType().GetProperty("timestamp");

        Assert.NotNull(statusProp);
        Assert.NotNull(timestampProp);

        var statusValue = statusProp.GetValue(value) as string;
        var timestampValue = timestampProp.GetValue(value) as string;

        Assert.Equal("ok", statusValue);
        Assert.False(string.IsNullOrEmpty(timestampValue));
        Assert.True(DateTime.TryParse(timestampValue, out _));
    }
}
