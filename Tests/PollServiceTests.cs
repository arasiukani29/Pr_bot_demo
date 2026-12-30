namespace DummyLoginApi.Tests;

using DummyLoginApi.Models;
using DummyLoginApi.Services;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

public class PollServiceTests
{
    private readonly IMemoryCache _memoryCache;
    private readonly IPollService _pollService;

    public PollServiceTests()
    {
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
        _pollService = new PollService(_memoryCache);
    }

    [Fact]
    public void Create_ValidRequest_TrimsAndReturnsPoll()
    {
        var request = new CreatePollRequest
        {
            Question = "  What is your favorite color?  ",
            Options = new List<string> { "  Red  ", "  Blue  ", "Green" }
        };

        var poll = _pollService.Create(request);

        Assert.NotNull(poll);
        Assert.Equal("What is your favorite color?", poll.Question);
        Assert.Equal(3, poll.Options.Count);
        Assert.Equal("Red", poll.Options[0].Text);
        Assert.Equal(0, poll.TotalVotes);
        Assert.False(poll.IsClosed);
    }

    [Theory]
    [InlineData("", 2)]
    [InlineData("Valid Question?", 1)]
    [InlineData("Valid Question?", 11)]
    [InlineData("Valid Question?", 2)] // duplicate test handled separately
    public void Create_InvalidOptionsOrQuestion_ThrowsArgumentException(string question, int optionCount)
    {
        var options = Enumerable.Range(1, optionCount).Select(i => $"Option {i}").ToList();
        if (optionCount == 2 && question == "Valid Question?")
        {
            options[1] = "Option 1"; // duplicate
        }

        var request = new CreatePollRequest
        {
            Question = question,
            Options = options
        };

        Assert.Throws<ArgumentException>(() => _pollService.Create(request));
    }

    [Fact]
    public void Create_DuplicateOptionsCaseInsensitive_ThrowsArgumentException()
    {
        var request = new CreatePollRequest
        {
            Question = "Question?",
            Options = new List<string> { "Yes", "YES", "No" }
        };

        Assert.Throws<ArgumentException>(() => _pollService.Create(request));
    }

    [Fact]
    public void Vote_ValidOption_IncrementsCountAndCalculatesPercentage()
    {
        var poll = _pollService.Create(new CreatePollRequest
        {
            Question = "Test?",
            Options = new List<string> { "A", "B" }
        });

        var optionAId = poll.Options[0].Id;

        var updated = _pollService.Vote(poll.Id, new VoteRequest { OptionId = optionAId });

        Assert.Equal(1, updated.TotalVotes);
        Assert.Equal(1, updated.Options[0].VoteCount);
        Assert.Equal(100.0, updated.Options[0].Percentage);
        Assert.Equal(0, updated.Options[1].VoteCount);
        Assert.Equal(0.0, updated.Options[1].Percentage);
    }

    [Fact]
    public void Vote_ClosedPoll_ThrowsInvalidOperationException()
    {
        var poll = _pollService.Create(new CreatePollRequest
        {
            Question = "Test?",
            Options = new List<string> { "A", "B" }
        });

        _pollService.Close(poll.Id);

        Assert.Throws<InvalidOperationException>(() =>
            _pollService.Vote(poll.Id, new VoteRequest { OptionId = poll.Options[0].Id }));
    }

    [Fact]
    public void Vote_UnknownOption_ThrowsArgumentException()
    {
        var poll = _pollService.Create(new CreatePollRequest
        {
            Question = "Test?",
            Options = new List<string> { "A", "B" }
        });

        Assert.Throws<ArgumentException>(() =>
            _pollService.Vote(poll.Id, new VoteRequest { OptionId = Guid.NewGuid() }));
    }

    [Fact]
    public void Vote_ConcurrentVoting_IsThreadSafe()
    {
        var poll = _pollService.Create(new CreatePollRequest
        {
            Question = "Concurrent?",
            Options = new List<string> { "Yes", "No" }
        });

        var optionId = poll.Options[0].Id;

        Parallel.For(0, 100, _ =>
        {
            _pollService.Vote(poll.Id, new VoteRequest { OptionId = optionId });
        });

        var finalPoll = _pollService.GetById(poll.Id);
        Assert.NotNull(finalPoll);
        Assert.Equal(100, finalPoll.TotalVotes);
        Assert.Equal(100, finalPoll.Options.First(o => o.Id == optionId).VoteCount);
    }

    [Fact]
    public void CloseAndDelet_PollOperations()
    {
        var poll = _pollService.Create(new CreatePollRequest
        {
            Question = "Delete me?",
            Options = new List<string> { "A", "B" }
        });

        var closed = _pollService.Close(poll.Id);
        Assert.NotNull(closed);
        Assert.True(closed.IsClosed);

        var deleted = _pollService.Delete(poll.Id);
        Assert.True(deleted);

        var fetched = _pollService.GetById(poll.Id);
        Assert.Null(fetched);
    }
}
