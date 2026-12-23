namespace DummyLoginApi.Tests;

using System.Security.Claims;
using DummyLoginApi.Controllers;
using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class TodoControllerTests
{
    [Fact]
    public void MarkCompleted_OwnTodoItem_ReturnsNoContentAndMarksItemCompleted()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var item = todoService.Create("alice", new CreateTodoRequest { Title = "Alice task", Description = "Details" });
        Assert.False(item.IsCompleted);
        var controller = CreateController(todoService, "alice");

        var result = controller.MarkCompleted(item.Id);

        Assert.IsType<NoContentResult>(result);
        var updated = todoService.GetById("alice", item.Id);
        Assert.NotNull(updated);
        Assert.True(updated.IsCompleted);
        Assert.Equal(item.Id, updated.Id);
        Assert.Equal(item.Owner, updated.Owner);
        Assert.Equal(item.Title, updated.Title);
        Assert.Equal(item.Description, updated.Description);
        Assert.Equal(item.CreatedAtUtc, updated.CreatedAtUtc);
    }

    [Fact]
    public void MarkCompleted_AlreadyCompletedTodoItem_ReturnsNoContentAndRemainsCompleted()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var item = todoService.Create("alice", new CreateTodoRequest { Title = "Alice task" });
        var controller = CreateController(todoService, "alice");

        var firstResult = controller.MarkCompleted(item.Id);
        var secondResult = controller.MarkCompleted(item.Id);

        Assert.IsType<NoContentResult>(firstResult);
        Assert.IsType<NoContentResult>(secondResult);
        var updated = todoService.GetById("alice", item.Id);
        Assert.NotNull(updated);
        Assert.True(updated.IsCompleted);
    }

    [Fact]
    public void MarkCompleted_AnotherUsersTodoItem_ReturnsNotFoundAndLeavesItemIncomplete()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var adminItem = todoService.Create("admin", new CreateTodoRequest { Title = "Admin task" });
        var controller = CreateController(todoService, "bob");

        var result = controller.MarkCompleted(adminItem.Id);

        Assert.IsType<NotFoundResult>(result);
        var item = todoService.GetById("admin", adminItem.Id);
        Assert.NotNull(item);
        Assert.False(item.IsCompleted);
    }

    [Fact]
    public void MarkCompleted_NonExistentId_ReturnsNotFound()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var controller = CreateController(todoService, "alice");

        var result = controller.MarkCompleted(Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void MarkCompleted_EmptyGuid_ReturnsBadRequest()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var controller = CreateController(todoService, "alice");

        var result = controller.MarkCompleted(Guid.Empty);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MarkCompleted_UnauthenticatedOrBlankUser_ReturnsUnauthorized(string? username)
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var controller = CreateController(todoService, username);

        var result = controller.MarkCompleted(Guid.NewGuid());

        Assert.IsType<UnauthorizedResult>(result);
    }

    [Fact]
    public void Delete_OwnTodoItem_ReturnsNoContentAndRemovesItem()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var item = todoService.Create("alice", new CreateTodoRequest { Title = "Alice task" });
        var controller = CreateController(todoService, "alice");

        var result = controller.Delete(item.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.Null(todoService.GetById("alice", item.Id));
    }

    [Fact]
    public void Delete_AnotherUsersTodoItem_ReturnsNotFoundAndDoesNotDeleteItem()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var adminItem = todoService.Create("admin", new CreateTodoRequest { Title = "Admin secret task" });
        var controller = CreateController(todoService, "bob");

        var result = controller.Delete(adminItem.Id);

        Assert.IsType<NotFoundResult>(result);
        Assert.NotNull(todoService.GetById("admin", adminItem.Id));
    }

    [Fact]
    public void Delete_NonExistentId_ReturnsNotFound()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var controller = CreateController(todoService, "alice");

        var result = controller.Delete(Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void Delete_EmptyGuid_ReturnsBadRequest()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var controller = CreateController(todoService, "alice");

        var result = controller.Delete(Guid.Empty);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Delete_UnauthenticatedOrBlankUser_ReturnsUnauthorized(string? username)
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var todoService = new TodoService(cache);
        var controller = CreateController(todoService, username);

        var result = controller.Delete(Guid.NewGuid());

        Assert.IsType<UnauthorizedResult>(result);
    }

    [Fact]
    public void Delete_DoesNotAcceptOwnerQueryParameter()
    {
        var deleteMethod = typeof(TodoController).GetMethod(nameof(TodoController.Delete));
        Assert.NotNull(deleteMethod);

        var parameters = deleteMethod!.GetParameters();
        Assert.Single(parameters);
        Assert.Equal("id", parameters[0].Name);
        Assert.Equal(typeof(Guid), parameters[0].ParameterType);
    }

    private static TodoController CreateController(ITodoService todoService, string? username)
    {
        var identity = username is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(ClaimTypes.Name, username)], "TestAuth");

        return new TodoController(todoService, NullLogger<TodoController>.Instance)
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
}
