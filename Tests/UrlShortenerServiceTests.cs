namespace DummyLoginApi.Tests;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Xunit;

public class UrlShortenerServiceTests
{
    private readonly IUrlShortenerService _service;

    public UrlShortenerServiceTests()
    {
        _service = new UrlShortenerService();
    }

    [Fact]
    public void Create_ValidUrl_GeneratesCodeAndStores()
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "  https://example.com/very/long/url  "
        };

        var item = _service.Create(request, out var error);

        Assert.Null(error);
        Assert.NotNull(item);
        Assert.Equal("https://example.com/very/long/url", item.OriginalUrl);
        Assert.NotEmpty(item.Code);
        Assert.Equal(0, item.ClickCount);

        var fetched = _service.GetByCode(item.Code);
        Assert.NotNull(fetched);
        Assert.Equal(item.Code, fetched.Code);
    }

    [Fact]
    public void Create_CustomAlias_UsesAliasAndTrimsWhitespace()
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "https://github.com",
            CustomAlias = "  my-alias_123  "
        };

        var item = _service.Create(request, out var error);

        Assert.Null(error);
        Assert.NotNull(item);
        Assert.Equal("my-alias_123", item.Code);
        Assert.Equal("https://github.com", item.OriginalUrl);

        // Case-insensitive lookup and conflict test
        var duplicateRequest = new CreateShortUrlRequest
        {
            OriginalUrl = "https://other.com",
            CustomAlias = "MY-ALIAS_123"
        };

        Assert.Throws<InvalidOperationException>(() => _service.Create(duplicateRequest, out _));
    }

    [Theory]
    [InlineData("not-a-url")]
    [InlineData("ftp://example.com")]
    [InlineData("http://")]
    [InlineData("")]
    public void Create_InvalidUrl_ThrowsArgumentException(string invalidUrl)
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = invalidUrl
        };

        Assert.Throws<ArgumentException>(() => _service.Create(request, out _));
    }

    [Theory]
    [InlineData("ab")] // too short
    [InlineData("this-alias-is-way-too-long-to-be-accepted-by-the-system")] // too long
    [InlineData("alias with space")]
    [InlineData("alias.dot")]
    public void Create_InvalidCustomAlias_ThrowsArgumentException(string invalidAlias)
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com",
            CustomAlias = invalidAlias
        };

        Assert.Throws<ArgumentException>(() => _service.Create(request, out _));
    }

    [Fact]
    public void Redirect_ValidCode_IncrementsClickCountAndReturnsUrl()
    {
        var item = _service.Create(new CreateShortUrlRequest { OriginalUrl = "https://example.com" }, out _);

        var success = _service.Redirect(item.Code, out var originalUrl);

        Assert.True(success);
        Assert.Equal("https://example.com", originalUrl);

        var fetched = _service.GetByCode(item.Code);
        Assert.NotNull(fetched);
        Assert.Equal(1, fetched.ClickCount);

        // Second redirect
        _service.Redirect(item.Code, out _);
        fetched = _service.GetByCode(item.Code);
        Assert.NotNull(fetched);
        Assert.Equal(2, fetched!.ClickCount);
    }

    [Fact]
    public void Redirect_UnknownCode_ReturnsFalse()
    {
        var success = _service.Redirect("unknown", out var originalUrl);

        Assert.False(success);
        Assert.Null(originalUrl);
    }

    [Fact]
    public void Delete_ExistingCode_RemovesLink()
    {
        var item = _service.Create(new CreateShortUrlRequest { OriginalUrl = "https://example.com" }, out _);

        var deleted = _service.Delete(item.Code);
        Assert.True(deleted);

        var fetched = _service.GetByCode(item.Code);
        Assert.Null(fetched);

        var deletedAgain = _service.Delete(item.Code);
        Assert.False(deletedAgain);
    }

    [Fact]
    public void GetAll_ReturnsAllLinksOrderedNewestFirst()
    {
        var item1 = _service.Create(new CreateShortUrlRequest { OriginalUrl = "https://first.com" }, out _);
        Thread.Sleep(10);
        var item2 = _service.Create(new CreateShortUrlRequest { OriginalUrl = "https://second.com" }, out _);

        var all = _service.GetAll().ToList();

        Assert.Equal(2, all.Count);
        Assert.Equal(item2.Code, all[0].Code);
        Assert.Equal(item1.Code, all[1].Code);
    }
}
