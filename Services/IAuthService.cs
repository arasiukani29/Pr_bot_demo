namespace DummyLoginApi.Services;

using DummyLoginApi.Models;

public interface IAuthService
{
    LoginResponseDto Authenticate(LoginRequestDto request);
    bool ValidateToken(string token, out string username);
    bool Logout(string token);
}
