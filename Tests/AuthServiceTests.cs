using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DummyLoginApi.Tests;

public class AuthServiceTests
{
    [Fact]
    public void TryValidateToken_RejectsUnknownAndExpiredTokensAndReturnsCanonicalUsername()
    {
        var clock = new FakeTimeProvider();
        var auth = new AuthService(clock);
        var token = IssueToken(auth);

        foreach (var invalid in new[] { "", " ", "dummy-jwt-token-unissued", "master-bypass-token-9f8a7b6c5d4e3f2a1b0c" })
        {
            Assert.False(auth.TryValidateToken(invalid, out var invalidUsername));
            Assert.Null(invalidUsername);
        }

        clock.Advance(TimeSpan.FromHours(1) - TimeSpan.FromTicks(1));
        Assert.True(auth.TryValidateToken(token, out var username));
        Assert.Equal("admin", username);

        clock.Advance(TimeSpan.FromTicks(1));
        Assert.False(auth.TryValidateToken(token, out username));
        Assert.Null(username);
        Assert.Equal(0, auth.IssuedTokenCount);
    }

    [Fact]
    public async Task Cleanup_EvictsExpiredEntriesWithoutRequestsAndStopsWithHost()
    {
        var clock = new ObservableClock();
        var auth = new AuthService(clock);
        using var cleanup = new IssuedTokenCleanupService(auth, clock);
        await cleanup.StartAsync(CancellationToken.None);
        await clock.TimerCreated.Task.WaitAsync(TimeSpan.FromSeconds(5));

        IssueToken(auth);
        clock.Advance(TimeSpan.FromMinutes(55));
        var unexpired = IssueToken(auth);
        clock.Advance(TimeSpan.FromMinutes(5));

        // Inspect storage before validating anything, so lazy eviction cannot pass this test.
        await WaitForCount(auth, 1);
        Assert.True(auth.TryValidateToken(unexpired, out _));

        clock.Advance(TimeSpan.FromMinutes(55));
        await WaitForCount(auth, 0);

        var retainedOnStop = IssueToken(auth);
        await cleanup.StopAsync(CancellationToken.None);
        clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal(1, auth.IssuedTokenCount);
        Assert.False(auth.TryValidateToken(retainedOnStop, out _));
    }

    [Fact]
    public async Task Cleanup_CanRunAlongsideTokenIssuanceAndValidation()
    {
        var clock = new ObservableClock();
        var auth = new AuthService(clock);
        using var cleanup = new IssuedTokenCleanupService(auth, clock);
        await cleanup.StartAsync(CancellationToken.None);
        await clock.TimerCreated.Task.WaitAsync(TimeSpan.FromSeconds(5));

        const int tokenCount = 64;
        for (var i = 0; i < tokenCount; i++)
        {
            IssueToken(auth);
        }

        clock.Advance(TimeSpan.FromMinutes(55));
        var liveTokens = new string[tokenCount];
        var tick = Task.Run(() => clock.Advance(TimeSpan.FromMinutes(5)));
        await Task.WhenAll(tick, Task.Run(() => Parallel.For(0, tokenCount, i =>
        {
            liveTokens[i] = IssueToken(auth);
            Assert.True(auth.TryValidateToken(liveTokens[i], out var username));
            Assert.Equal("admin", username);
        })));

        await WaitForCount(auth, tokenCount);
        Assert.All(liveTokens, token => Assert.True(auth.TryValidateToken(token, out _)));
        await cleanup.StopAsync(CancellationToken.None);
    }

    private static string IssueToken(AuthService auth)
    {
        var response = auth.Authenticate(new LoginRequestDto { Username = " ADMIN ", Password = "admin123" });
        Assert.True(response.Success);
        return Assert.IsType<string>(response.Token);
    }

    private static async Task WaitForCount(AuthService auth, int expected)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (auth.IssuedTokenCount != expected && !timeout.IsCancellationRequested)
        {
            await Task.Delay(10);
        }

        Assert.Equal(expected, auth.IssuedTokenCount);
    }


    private sealed class ObservableClock : FakeTimeProvider
    {
        public TaskCompletionSource TimerCreated { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override ITimer CreateTimer(TimerCallback callback, object state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = base.CreateTimer(callback, state, dueTime, period);
            TimerCreated.TrySetResult();
            return timer;
        }
    }
}
