namespace DummyLoginApi.Tests;

using DummyLoginApi.Controllers;
using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class FeatureFlagsControllerTests
{
    private readonly FeatureFlagsController _controller;
    private readonly IFeatureFlagService _service;

    public FeatureFlagsControllerTests()
    {
        _service = new FeatureFlagService();
        _controller = new FeatureFlagsController(_service, NullLogger<FeatureFlagsController>.Instance);
    }

    [Fact]
    public void Create_ValidFlag_Returns201Created()
    {
        var request = new CreateFeatureFlagRequest
        {
            Key = "new-flag",
            Description = "Feature description",
            IsEnabled = true,
            RolloutPercentage = 100
        };

        var result = _controller.Create(request) as CreatedAtActionResult;

        Assert.NotNull(result);
        Assert.Equal(201, result.StatusCode);
        var flag = result.Value as FeatureFlag;
        Assert.NotNull(flag);
        Assert.Equal("new-flag", flag.Key);
    }

    [Fact]
    public void Create_InvalidKey_Returns400BadRequest()
    {
        var request = new CreateFeatureFlagRequest
        {
            Key = "INVALID KEY"
        };

        var result = _controller.Create(request) as BadRequestObjectResult;

        Assert.NotNull(result);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public void Create_DuplicateKey_Returns409Conflict()
    {
        var request = new CreateFeatureFlagRequest
        {
            Key = "dup-flag"
        };

        _controller.Create(request);
        var result = _controller.Create(request) as ConflictObjectResult;

        Assert.NotNull(result);
        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public void GetByKey_NonExistent_Returns404NotFound()
    {
        var result = _controller.GetByKey("unknown") as NotFoundResult;

        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public void Update_NonExistent_Returns404NotFound()
    {
        var result = _controller.Update("unknown", new UpdateFeatureFlagRequest { IsEnabled = true }) as NotFoundResult;

        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public void Update_InvalidRollout_Returns400BadRequest()
    {
        _controller.Create(new CreateFeatureFlagRequest { Key = "flag-to-update" });

        var result = _controller.Update("flag-to-update", new UpdateFeatureFlagRequest { RolloutPercentage = 200 }) as BadRequestObjectResult;

        Assert.NotNull(result);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public void Evaluate_UnknownFlag_Returns404NotFound()
    {
        var result = _controller.Evaluate("unknown-flag", "user1") as NotFoundResult;

        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public void Delete_Existing_Returns204NoContent()
    {
        _controller.Create(new CreateFeatureFlagRequest { Key = "flag-to-del" });

        var result = _controller.Delete("flag-to-del") as NoContentResult;

        Assert.NotNull(result);
        Assert.Equal(204, result.StatusCode);
    }

    [Fact]
    public void Delete_NonExistent_Returns404NotFound()
    {
        var result = _controller.Delete("non-existent") as NotFoundResult;

        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
    }
}
