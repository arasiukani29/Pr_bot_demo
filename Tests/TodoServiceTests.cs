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
    public void Update_ExistingItem_PreservesIsCompletedStatus()
    {
        var owner = "testuser";
        var created = _todoService.Create(owner, new CreateTodoRequest
        {
            Title = "Original Title",
            Description = "Original Desc"
        });

        _todoService.MarkCompleted(owner, created.Id);
        var completedItem = _todoService.GetById(owner, created.Id);
        Assert.NotNull(completedItem);
        Assert.True(completedItem.IsCompleted);

        var updateRequest = new UpdateTodoRequest
        {
            Title = "Updated Title",
            Description = "Updated Desc"
        };

        var updatedItem = _todoService.Update(owner, created.Id, updateRequest);

        Assert.NotNull(updatedItem);
        Assert.Equal("Updated Title", updatedItem.Title);
        Assert.Equal("Updated Desc", updatedItem.Description);
        Assert.True(updatedItem.IsCompleted);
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
}
