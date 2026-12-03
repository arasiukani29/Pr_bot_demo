namespace DummyLoginApi.Services;

internal sealed class IssuedTokenCleanupService(AuthService authService, TimeProvider timeProvider)
    : BackgroundService
{
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CleanupInterval, timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            authService.RemoveExpiredTokens();
        }
    }
}
