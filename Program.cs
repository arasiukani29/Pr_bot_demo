using System.Text.Json.Serialization;
using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter<LeaveType>());
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter<LeaveStatus>());
});
builder.Services.AddSingleton<TokenSigner>();
builder.Services.AddAuthentication("Bearer")
    .AddScheme<AuthenticationSchemeOptions, BearerTokenAuthenticationHandler>("Bearer", null);
builder.Services.AddAuthorization();

// Register application services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<LeavePolicyValidator>();
builder.Services.AddSingleton<ILeaveBalanceService, LeaveBalanceService>();
builder.Services.AddSingleton<ILeaveRequestService, LeaveRequestService>();

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
