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
    public void GetAll_WithStatusAndQueryFiltering_ReturnsFilteredResults()
    {
        var owner = "testuser";
        var t1 = _todoService.Create(owner, new CreateTodoRequest { Title = "Buy Milk", Description = "Grocery store" });
        var t2 = _todoService.Create(owner, new CreateTodoRequest { Title = "Buy Bread", Description = "Bakery" });
        var t3 = _todoService.Create(owner, new CreateTodoRequest { Title = "Read Book", Description = "Library" });

        _todoService.MarkCompleted(owner, t1.Id);

        // Filter Pending
        var pending = _todoService.GetAll(owner, status: "Pending");
        Assert.Equal(2, pending.Count);
        Assert.Contains(pending, t => t.Id == t2.Id);
        Assert.Contains(pending, t => t.Id == t3.Id);

        // Filter Completed
        var completed = _todoService.GetAll(owner, status: "Completed");
        Assert.Single(completed);
        Assert.Equal(t1.Id, completed.First().Id);

        // Filter query without status
        var searched = _todoService.GetAll(owner, q: "Buy");
        Assert.Equal(2, searched.Count);

        // Filter query with Pending status
        var searchedPending = _todoService.GetAll(owner, status: "Pending", q: "Milk");
        Assert.Empty(searchedPending);

        var searchedPendingBread = _todoService.GetAll(owner, status: "Pending", q: "Bread");
        Assert.Single(searchedPendingBread);

        // Invalid status throws ArgumentException
        Assert.Throws<ArgumentException>(() => _todoService.GetAll(owner, status: "InvalidStatus"));
    }
}
