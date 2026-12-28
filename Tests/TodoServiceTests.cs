namespace DummyLoginApi.Tests;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

public class TodoServiceTests
{
    private readonly IMemoryCache _memoryCache;
    private readonly ITodoService _todoService;

    public TodoServiceTests()
    {
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
        _todoService = new TodoService(_memoryCache);
    }

    [Fact]
    public void Create_ValidRequest_TrimsWhitespaceAndReturnsItem()
    {
        var owner = "testuser";
        var request = new CreateTodoRequest
        {
            Title = "  Test Title  ",
            Description = "  Test Description  "
        };

        var item = _todoService.Create(owner, request);

        Assert.NotNull(item);
        Assert.Equal("Test Title", item.Title);
        Assert.Equal("Test Description", item.Description);
        Assert.Equal(owner, item.Owner);
    }

    [Fact]
    public void Update_ExistingItem_UpdatesAndTrimsWhitespace()
    {
        var owner = "testuser";
        var created = _todoService.Create(owner, new CreateTodoRequest
        {
            Title = "Original Title",
            Description = "Original Desc"
        });

        var updateRequest = new UpdateTodoRequest
        {
            Title = "  Updated Title  ",
            Description = "  Updated Desc  "
        };

        var updatedItem = _todoService.Update(owner, created.Id, updateRequest);

        Assert.NotNull(updatedItem);
        Assert.Equal("Updated Title", updatedItem.Title);
        Assert.Equal("Updated Desc", updatedItem.Description);
        Assert.Equal(created.Id, updatedItem.Id);

        var fetched = _todoService.GetById(owner, created.Id);
        Assert.NotNull(fetched);
        Assert.Equal("Updated Title", fetched.Title);
    }

    [Fact]
    public void Update_NonExistentItem_ReturnsNull()
    {
        var owner = "testuser";
        var updateRequest = new UpdateTodoRequest
        {
            Title = "Updated Title"
        };

        var result = _todoService.Update(owner, Guid.NewGuid(), updateRequest);

        Assert.Null(result);
    }

    [Fact]
    public void Update_DifferentOwner_ReturnsNull()
    {
        var owner1 = "user1";
        var owner2 = "user2";
        var created = _todoService.Create(owner1, new CreateTodoRequest
        {
            Title = "User1 Todo"
        });

        var updateRequest = new UpdateTodoRequest
        {
            Title = "Hacked Title"
        };

        var result = _todoService.Update(owner2, created.Id, updateRequest);

        Assert.Null(result);

        var fetched = _todoService.GetById(owner1, created.Id);
        Assert.NotNull(fetched);
        Assert.Equal("User1 Todo", fetched.Title);
    }

    [Fact]
    public void GetStats_EmptyState_ReturnsZeros()
    {
        var owner = "testuser";
        var stats = _todoService.GetStats(owner);

        Assert.NotNull(stats);
        Assert.Equal(0, stats.Total);
        Assert.Equal(0, stats.Completed);
        Assert.Equal(0, stats.Pending);
    }

    [Fact]
    public void GetStats_MixedItemsAndStateChanges_ReflectsAccurateCounts()
    {
        var owner = "testuser";

        // Create 3 items
        var item1 = _todoService.Create(owner, new CreateTodoRequest { Title = "Task 1" });
        var item2 = _todoService.Create(owner, new CreateTodoRequest { Title = "Task 2" });
        var item3 = _todoService.Create(owner, new CreateTodoRequest { Title = "Task 3" });

        var stats1 = _todoService.GetStats(owner);
        Assert.Equal(3, stats1.Total);
        Assert.Equal(0, stats1.Completed);
        Assert.Equal(3, stats1.Pending);

        // Mark item1 completed
        _todoService.MarkCompleted(owner, item1.Id);
        var stats2 = _todoService.GetStats(owner);
        Assert.Equal(3, stats2.Total);
        Assert.Equal(1, stats2.Completed);
        Assert.Equal(2, stats2.Pending);

        // Delete item2
        _todoService.Delete(owner, item2.Id);
        var stats3 = _todoService.GetStats(owner);
        Assert.Equal(2, stats3.Total);
        Assert.Equal(1, stats3.Completed);
        Assert.Equal(1, stats3.Pending);
    }

    [Fact]
    public void GetStats_PerUserIsolation_DoesNotLeakCounts()
    {
        var user1 = "alice";
        var user2 = "bob";

        _todoService.Create(user1, new CreateTodoRequest { Title = "Alice Task 1" });
        _todoService.Create(user1, new CreateTodoRequest { Title = "Alice Task 2" });
        var bobItem = _todoService.Create(user2, new CreateTodoRequest { Title = "Bob Task 1" });
        _todoService.MarkCompleted(user2, bobItem.Id);

        var aliceStats = _todoService.GetStats(user1);
        Assert.Equal(2, aliceStats.Total);
        Assert.Equal(0, aliceStats.Completed);
        Assert.Equal(2, aliceStats.Pending);

        var bobStats = _todoService.GetStats(user2);
        Assert.Equal(1, bobStats.Total);
        Assert.Equal(1, bobStats.Completed);
        Assert.Equal(0, bobStats.Pending);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetStats_InvalidOwner_ThrowsArgumentException(string? invalidOwner)
    {
        Assert.ThrowsAny<ArgumentException>(() => _todoService.GetStats(invalidOwner!));
    }
}
