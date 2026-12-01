namespace DummyLoginApi.Models;

public class LoginResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Token { get; set; }
    public string? EmployeeId { get; set; }
    public string? Department { get; set; }
    public string? Role { get; set; }
    public string? Username { get; set; }
}
