namespace DummyLoginApi.Tests;

using System.Net;
using System.Net.Http.Json;
using DummyLoginApi.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class AuthControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public AuthControllerTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokenAndSucceeds()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = "admin",
            Password = "admin123"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var loginResult = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(loginResult);
        Assert.True(loginResult.Success);
        Assert.NotNull(loginResult.Token);
        Assert.Equal("admin", loginResult.Username);
    }

    [Fact]
    public async Task GetMe_And_Logout_Flow_WorksCorrectly()
    {
        var client = _factory.CreateClient();

        // 1. Login
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = "user",
            Password = "password123"
        });
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(loginResult?.Token);

        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", loginResult.Token);

        // 2. Get Current User (/me)
        var meResponse = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var meResult = await meResponse.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.Equal("user", meResult?["username"]);

        // 3. Logout
        var logoutResponse = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);

        // 4. Try Get Current User again with logged-out token
        var meAfterLogout = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meAfterLogout.StatusCode);
    }

    [Fact]
    public async Task Unauthorized_When_Token_Missing_Or_Invalid()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "invalid-token-xyz");
        var responseInvalid = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, responseInvalid.StatusCode);
    }
}
