namespace DummyLoginApi.Tests;

using System.Security.Claims;
using DummyLoginApi.Controllers;
using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

public class TodoSummaryControllerTests
{
    [Fact]
    public void GetSummary_NoOwnerSpecified_ReturnsCurrentUsersSummary()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var first = todoService.Create("alice", new CreateTodoRequest { Title = "Alice task 1" });
        todoService.Create("alice", new CreateTodoRequest { Title = "Alice task 2" });
        todoService.MarkCompleted("alice", first.Id);
        todoService.Create("bob", new CreateTodoRequest { Title = "Bob task" });
        var controller = CreateController(todoService, "alice");

        var result = controller.GetSummary();

        var okResult = Assert.IsType<OkObjectResult>(result);
        AssertSummary(okResult.Value, "alice", total: 2, completed: 1, pending: 1);
    }

    [Fact]
    public void GetSummary_MatchingOwnerSpecified_ReturnsCurrentUsersSummary()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        todoService.Create("alice", new CreateTodoRequest { Title = "Alice task" });
        var controller = CreateController(todoService, "alice");

        var result = controller.GetSummary("alice");

        var okResult = Assert.IsType<OkObjectResult>(result);
        AssertSummary(okResult.Value, "alice", total: 1, completed: 0, pending: 1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetSummary_BlankOwnerSpecified_ReturnsCurrentUsersSummary(string? owner)
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        todoService.Create("alice", new CreateTodoRequest { Title = "Alice task" });
        var controller = CreateController(todoService, "alice");

        var result = controller.GetSummary(owner);

        var okResult = Assert.IsType<OkObjectResult>(result);
        AssertSummary(okResult.Value, "alice", total: 1, completed: 0, pending: 1);
    }

    [Fact]
    public void GetSummary_DifferentOwnerSpecified_ReturnsForbid()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        todoService.Create("admin", new CreateTodoRequest { Title = "Admin secret task" });
        var controller = CreateController(todoService, "bob");

        var result = controller.GetSummary("admin");

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public void GetSummary_DifferentCaseOwnerSpecified_ReturnsForbid()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        todoService.Create("Alice", new CreateTodoRequest { Title = "Upper Alice task" });
        var controller = CreateController(todoService, "alice");

        var result = controller.GetSummary("Alice");

        Assert.IsType<ForbidResult>(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetSummary_UnauthenticatedOrBlankUser_ReturnsUnauthorized(string? username)
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var controller = CreateController(todoService, username);

        var result = controller.GetSummary("alice");

        Assert.IsType<UnauthorizedResult>(result);
    }

    [Fact]
    public void GetSummary_NoTodoItems_ReturnsZeroCounts()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var controller = CreateController(todoService, "alice");

        var result = controller.GetSummary();

        var okResult = Assert.IsType<OkObjectResult>(result);
        AssertSummary(okResult.Value, "alice", total: 0, completed: 0, pending: 0);
    }

    private static TodoSummaryController CreateController(ITodoService todoService, string? username)
    {
        var identity = username is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(ClaimTypes.Name, username)], "TestAuth");

        return new TodoSummaryController(todoService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            }
        };
    }

    private static void AssertSummary(object? payload, string expectedOwner, int total, int completed, int pending)
    {
        Assert.NotNull(payload);
        var type = payload!.GetType();
        Assert.Equal(expectedOwner, type.GetProperty("owner")?.GetValue(payload));
        Assert.Equal(total, type.GetProperty("total")?.GetValue(payload));
        Assert.Equal(completed, type.GetProperty("completed")?.GetValue(payload));
        Assert.Equal(pending, type.GetProperty("pending")?.GetValue(payload));
    }
}
