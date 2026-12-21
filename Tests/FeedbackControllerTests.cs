namespace DummyLoginApi.Tests;

using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DummyLoginApi.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class FeedbackControllerTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public FeedbackControllerTests()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task GetFeedback_ReturnsPagedResultWithoutEmailPii()
    {
        using var response = await _client.GetAsync("/api/feedback");
        response.EnsureSuccessStatusCode();

        var rawJson = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("\"email\"", rawJson, StringComparison.OrdinalIgnoreCase);

        var pagedResult = JsonSerializer.Deserialize<PagedResult<FeedbackResponseDto>>(rawJson, JsonOptions);
        Assert.NotNull(pagedResult);
        Assert.Equal(3, pagedResult.TotalCount);
        Assert.NotEmpty(pagedResult.Items);
        Assert.Equal(1, pagedResult.Page);
        Assert.Equal(10, pagedResult.PageSize);
    }

    [Fact]
    public async Task GetFeedback_FilteredByType_ReturnsMatchingRecords()
    {
        using var response = await _client.GetAsync("/api/feedback?feedbackType=bug&pageSize=5");
        response.EnsureSuccessStatusCode();

        var pagedResult = await response.Content.ReadFromJsonAsync<PagedResult<FeedbackResponseDto>>();
        Assert.NotNull(pagedResult);
        Assert.NotEmpty(pagedResult.Items);
        Assert.All(pagedResult.Items, item => Assert.Equal("bug", item.FeedbackType, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetFeedback_FilteredByRating_ReturnsMatchingRecords()
    {
        using var response = await _client.GetAsync("/api/feedback?rating=5");
        response.EnsureSuccessStatusCode();

        var pagedResult = await response.Content.ReadFromJsonAsync<PagedResult<FeedbackResponseDto>>();
        Assert.NotNull(pagedResult);
        Assert.NotEmpty(pagedResult.Items);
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

        using var response = await _client.PostAsJsonAsync("/api/feedback", submission);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var createdItem = await response.Content.ReadFromJsonAsync<FeedbackItem>();
        Assert.NotNull(createdItem);
        Assert.Equal("Test User", createdItem.Name);
        Assert.Equal("test@example.com", createdItem.Email);

        using var getResponse = await _client.GetAsync("/api/feedback?pageSize=100");
        getResponse.EnsureSuccessStatusCode();
        var pagedResult = await getResponse.Content.ReadFromJsonAsync<PagedResult<FeedbackResponseDto>>();
        Assert.NotNull(pagedResult);
        Assert.Contains(pagedResult.Items, item => item.Id == createdItem.Id);
    }

    [Fact]
    public async Task GetFeedback_LargePageNumber_ReturnsEmptyPageInsteadOfOverflow()
    {
        using var response = await _client.GetAsync($"/api/feedback?page={int.MaxValue}&pageSize=100");
        response.EnsureSuccessStatusCode();

        var pagedResult = await response.Content.ReadFromJsonAsync<PagedResult<FeedbackResponseDto>>();
        Assert.NotNull(pagedResult);
        Assert.Empty(pagedResult.Items);
        Assert.Equal(int.MaxValue, pagedResult.Page);
    }

    [Fact]
    public async Task GetFeedback_FeedbackTypeExceedsMaxLength_ReturnsBadRequest()
    {
        var tooLong = new string('a', 51);
        using var response = await _client.GetAsync($"/api/feedback?feedbackType={tooLong}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SubmitFeedback_NullBody_ReturnsBadRequest()
    {
        using var content = new StringContent("null", Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync("/api/feedback", content);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("", "test@example.com", "general", 4, "Valid comment.")]
    [InlineData("   ", "test@example.com", "general", 4, "Valid comment.")]
    [InlineData("Test User", "a@b", "general", 4, "Valid comment.")]
    [InlineData("Test User", "test@example.com", "invalid-type", 4, "Valid comment.")]
    [InlineData("Test User", "test@example.com", "", 4, "Valid comment.")]
    [InlineData("Test User", "test@example.com", "general", 0, "Valid comment.")]
    [InlineData("Test User", "test@example.com", "general", 6, "Valid comment.")]
    [InlineData("Test User", "test@example.com", "general", 4, "   ")]
    public async Task SubmitFeedback_InvalidPayload_ReturnsBadRequest(
        string name,
        string email,
        string feedbackType,
        int rating,
        string comments)
    {
        var submission = new FeedbackSubmissionDto
        {
            Name = name,
            Email = email,
            FeedbackType = feedbackType,
            Rating = rating,
            Comments = comments
        };

        using var response = await _client.PostAsJsonAsync("/api/feedback", submission);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SubmitFeedback_OmittedRatingAndFeedbackType_ReturnsBadRequest()
    {
        var json = """{"name":"Test User","email":"test@example.com","comments":"Missing rating and type."}""";
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync("/api/feedback", content);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SubmitFeedback_ExceedingRateLimit_ReturnsTooManyRequests()
    {
        var submission = new FeedbackSubmissionDto
        {
            Name = "Rate Limit User",
            Email = "ratelimit@example.com",
            FeedbackType = "general",
            Rating = 4,
            Comments = "Rate limit test submission."
        };

        for (var i = 0; i < 30; i++)
        {
            using var okResponse = await _client.PostAsJsonAsync("/api/feedback", submission);
            Assert.Equal(HttpStatusCode.Created, okResponse.StatusCode);
        }

        using var throttledResponse = await _client.PostAsJsonAsync("/api/feedback", submission);
        Assert.Equal(HttpStatusCode.TooManyRequests, throttledResponse.StatusCode);
    }
}
