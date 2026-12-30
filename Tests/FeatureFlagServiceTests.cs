namespace DummyLoginApi.Tests;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Xunit;

public class FeatureFlagServiceTests
{
    private readonly IFeatureFlagService _service;

    public FeatureFlagServiceTests()
    {
        _service = new FeatureFlagService();
    }

    [Fact]
    public void Create_ValidRequest_CreatesAndTrimsWhitespace()
    {
        var request = new CreateFeatureFlagRequest
        {
            Key = "  new-feature  ",
            Description = "  Test Description  ",
            IsEnabled = true,
            RolloutPercentage = 50
        };

        var flag = _service.Create(request);

        Assert.NotNull(flag);
        Assert.Equal("new-feature", flag.Key);
        Assert.Equal("Test Description", flag.Description);
        Assert.True(flag.IsEnabled);
        Assert.Equal(50, flag.RolloutPercentage);
        Assert.True(flag.CreatedUtc <= DateTime.UtcNow);
        Assert.Equal(flag.CreatedUtc, flag.UpdatedUtc);
    }

    [Theory]
    [InlineData("ab")] // Too short
    [InlineData("INVALID_KEY")] // Uppercase
    [InlineData("key with space")]
    [InlineData("key.with.dots")]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_InvalidKey_ThrowsArgumentException(string invalidKey)
    {
        var request = new CreateFeatureFlagRequest
        {
            Key = invalidKey
        };

        Assert.Throws<ArgumentException>(() => _service.Create(request));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Create_InvalidRolloutPercentage_ThrowsArgumentException(int invalidRollout)
    {
        var request = new CreateFeatureFlagRequest
        {
            Key = "valid-key",
            RolloutPercentage = invalidRollout
        };

        Assert.Throws<ArgumentException>(() => _service.Create(request));
    }

    [Fact]
    public void Create_DuplicateKey_ThrowsInvalidOperationException()
    {
        var request1 = new CreateFeatureFlagRequest { Key = "my-feature" };
        var request2 = new CreateFeatureFlagRequest { Key = "MY-FEATURE" };

        _service.Create(request1);

        Assert.Throws<InvalidOperationException>(() => _service.Create(request2));
    }

    [Fact]
    public void GetAll_ReturnsAllFlags()
    {
        _service.Create(new CreateFeatureFlagRequest { Key = "flag-1" });
        _service.Create(new CreateFeatureFlagRequest { Key = "flag-2" });

        var flags = _service.GetAll();

        Assert.Equal(2, flags.Count);
    }

    [Fact]
    public void GetByKey_ExistingKey_ReturnsFlag()
    {
        _service.Create(new CreateFeatureFlagRequest { Key = "flag-test" });

        var flag = _service.GetByKey("FLAG-TEST");

        Assert.NotNull(flag);
        Assert.Equal("flag-test", flag.Key);
    }

    [Fact]
    public void GetByKey_NonExistentKey_ReturnsNull()
    {
        var flag = _service.GetByKey("unknown-flag");
        Assert.Null(flag);
    }

    [Fact]
    public void Update_ExistingFlag_UpdatesFieldsAndUpdatedUtc()
    {
        var created = _service.Create(new CreateFeatureFlagRequest
        {
            Key = "update-test",
            Description = "Old desc",
            IsEnabled = false,
            RolloutPercentage = 10
        });

        var updateRequest = new UpdateFeatureFlagRequest
        {
            Description = "  New desc  ",
            IsEnabled = true,
            RolloutPercentage = 80
        };

        var updated = _service.Update("update-test", updateRequest);

        Assert.NotNull(updated);
        Assert.Equal("New desc", updated.Description);
        Assert.True(updated.IsEnabled);
        Assert.Equal(80, updated.RolloutPercentage);
        Assert.True(updated.UpdatedUtc >= created.CreatedUtc);
    }

    [Fact]
    public void Update_NonExistentFlag_ReturnsNull()
    {
        var result = _service.Update("non-existent", new UpdateFeatureFlagRequest { IsEnabled = true });
        Assert.Null(result);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(150)]
    public void Update_InvalidRolloutPercentage_ThrowsArgumentException(int invalidRollout)
    {
        _service.Create(new CreateFeatureFlagRequest { Key = "rollout-test" });

        Assert.Throws<ArgumentException>(() =>
            _service.Update("rollout-test", new UpdateFeatureFlagRequest { RolloutPercentage = invalidRollout }));
    }

    [Fact]
    public void Evaluate_FlagDisabled_ReturnsFalse()
    {
        _service.Create(new CreateFeatureFlagRequest
        {
            Key = "disabled-flag",
            IsEnabled = false,
            RolloutPercentage = 100
        });

        var result = _service.Evaluate("disabled-flag", "user123");

        Assert.NotNull(result);
        Assert.False(result.Enabled);
    }

    [Fact]
    public void Evaluate_Rollout100_ReturnsTrue()
    {
        _service.Create(new CreateFeatureFlagRequest
        {
            Key = "full-rollout",
            IsEnabled = true,
            RolloutPercentage = 100
        });

        var result = _service.Evaluate("full-rollout", "user123");

        Assert.NotNull(result);
        Assert.True(result.Enabled);
    }

    [Fact]
    public void Evaluate_Rollout0_ReturnsFalse()
    {
        _service.Create(new CreateFeatureFlagRequest
        {
            Key = "zero-rollout",
            IsEnabled = true,
            RolloutPercentage = 0
        });

        var result = _service.Evaluate("zero-rollout", "user123");

        Assert.NotNull(result);
        Assert.False(result.Enabled);
    }

    [Fact]
    public void Evaluate_PartialRollout_MissingUserId_ReturnsFalse()
    {
        _service.Create(new CreateFeatureFlagRequest
        {
            Key = "partial-flag",
            IsEnabled = true,
            RolloutPercentage = 50
        });

        var resultNoUser = _service.Evaluate("partial-flag", null);
        var resultEmptyUser = _service.Evaluate("partial-flag", "   ");

        Assert.NotNull(resultNoUser);
        Assert.False(resultNoUser.Enabled);

        Assert.NotNull(resultEmptyUser);
        Assert.False(resultEmptyUser.Enabled);
    }

    [Fact]
    public void Evaluate_PartialRollout_DeterministicForSameUser()
    {
        _service.Create(new CreateFeatureFlagRequest
        {
            Key = "partial-flag-det",
            IsEnabled = true,
            RolloutPercentage = 50
        });

        var result1 = _service.Evaluate("partial-flag-det", "  user_abc  ");
        var result2 = _service.Evaluate("partial-flag-det", "user_abc");

        Assert.NotNull(result1);
        Assert.NotNull(result2);
        Assert.Equal(result1.Enabled, result2.Enabled);
    }

    [Fact]
    public void Evaluate_NonExistentFlag_ReturnsNull()
    {
        var result = _service.Evaluate("non-existent-flag", "user1");
        Assert.Null(result);
    }

    [Fact]
    public void Delete_ExistingFlag_DeletesAndReturnsTrue()
    {
        _service.Create(new CreateFeatureFlagRequest { Key = "to-delete" });

        var deleted = _service.Delete("to-delete");
        Assert.True(deleted);

        var fetched = _service.GetByKey("to-delete");
        Assert.Null(fetched);
    }

    [Fact]
    public void Delete_NonExistentFlag_ReturnsFalse()
    {
        var deleted = _service.Delete("non-existent");
        Assert.False(deleted);
    }
}
