namespace DummyLoginApi.Middleware;

using System.Security.Claims;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Http;

public class TokenAuthenticationMiddleware
{
    private readonly RequestDelegate _next;

    public TokenAuthenticationMiddleware(RequestDelegate next)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
    }

    public async Task InvokeAsync(HttpContext context, IAuthService authService)
    {
        ArgumentNullException.ThrowIfNull(authService);

        var endpoint = context.GetEndpoint();
        var isLoginEndpoint = endpoint?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>()?.HttpMethods
            .Any(m => string.Equals(m, "POST", StringComparison.OrdinalIgnoreCase) && context.Request.Path.Value?.EndsWith("/login", StringComparison.OrdinalIgnoreCase) == true) ?? context.Request.Path.StartsWithSegments("/api/auth/login", StringComparison.OrdinalIgnoreCase);

        if (isLoginEndpoint)
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { message = "Missing Authorization header." });
            return;
        }

        var authHeaderValue = authHeader.ToString();
        if (!authHeaderValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { message = "Invalid Authorization scheme. Use 'Bearer <token>'." });
            return;
        }

        var token = authHeaderValue["Bearer ".Length..].Trim();

        if (!authService.ValidateToken(token, out var username))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { message = "Invalid, expired, or logged-out token." });
            return;
        }

        var claims = new[] { new Claim(ClaimTypes.Name, username) };
        var identity = new ClaimsIdentity(claims, "Bearer");
        context.User = new ClaimsPrincipal(identity);

        await _next(context);
    }
}
