namespace DummyLoginApi.Tests;

using System.Net.Http.Json;
using DummyLoginApi.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class FeedbackControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public FeedbackControllerTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetFeedback_ReturnsPagedResultSuccessfully()
    {
        var response = await _client.GetAsync("/api/feedback");
        response.EnsureSuccessStatusCode();

        var pagedResult = await response.Content.ReadFromJsonAsync<PagedResult<FeedbackItem>>();
        Assert.NotNull(pagedResult);
        Assert.True(pagedResult.TotalCount >= 3);
        Assert.NotEmpty(pagedResult.Items);
        Assert.Equal(1, pagedResult.Page);
        Assert.Equal(10, pagedResult.PageSize);
    }

    [Fact]
    public async Task GetFeedback_FilteredByType_ReturnsMatchingRecords()
    {
        var response = await _client.GetAsync("/api/feedback?feedbackType=bug&pageSize=5");
        response.EnsureSuccessStatusCode();

        var pagedResult = await response.Content.ReadFromJsonAsync<PagedResult<FeedbackItem>>();
        Assert.NotNull(pagedResult);
        Assert.All(pagedResult.Items, item => Assert.Equal("bug", item.FeedbackType, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetFeedback_FilteredByRating_ReturnsMatchingRecords()
    {
        var response = await _client.GetAsync("/api/feedback?rating=5");
        response.EnsureSuccessStatusCode();

        var pagedResult = await response.Content.ReadFromJsonAsync<PagedResult<FeedbackItem>>();
        Assert.NotNull(pagedResult);
        Assert.All(pagedResult.Items, item => Assert.Equal(5, item.Rating));
    }

    [Fact]
    public async Task SubmitFeedback_ValidRequest_ReturnsCreated()
    {
        var submission = new FeedbackSubmissionDto
        {
            Name = "Test User",
            Email = "test@example.com",
            FeedbackType = "general",
            Rating = 4,
            Comments = "Integration test submission."
        };

        var response = await _client.PostAsJsonAsync("/api/feedback", submission);
        response.EnsureSuccessStatusCode();

        var createdItem = await response.Content.ReadFromJsonAsync<FeedbackItem>();
        Assert.NotNull(createdItem);
        Assert.Equal("Test User", createdItem.Name);
        Assert.Equal("test@example.com", createdItem.Email);
    }
}
