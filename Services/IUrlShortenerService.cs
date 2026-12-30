namespace DummyLoginApi.Services;

using DummyLoginApi.Models;

public interface IUrlShortenerService
{
    IEnumerable<ShortUrlItem> GetAll();
    ShortUrlItem? GetByCode(string code);
    ShortUrlItem Create(CreateShortUrlRequest request, out string? errorReason);
    bool Redirect(string code, out string? originalUrl);
    bool Delete(string code);
}
