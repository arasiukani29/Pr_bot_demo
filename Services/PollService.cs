namespace DummyLoginApi.Services;

using System.Collections.Concurrent;
using DummyLoginApi.Models;
using Microsoft.Extensions.Caching.Memory;

public class PollService : IPollService
{
    private readonly IMemoryCache _cache;
    private const string CacheKey = "AllPolls_Bucket_V1";

    public PollService(IMemoryCache cache)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    private class PollBucket
    {
        public ConcurrentDictionary<Guid, InternalPoll> Polls { get; } = new();
    }

    private class InternalPoll
    {
        public Guid Id { get; set; }
        public string Question { get; set; } = string.Empty;
        public List<InternalOption> Options { get; set; } = new();
        public bool IsClosed { get; set; }
        public DateTime CreatedUtc { get; set; }
        public object Lock { get; } = new();
    }

    private class InternalOption
    {
        public Guid Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public int VoteCount { get; set; }
    }

    private PollBucket GetBucket()
    {
        return _cache.GetOrCreate(CacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24);
            return new PollBucket();
        })!;
    }

    private Poll ToPublicPoll(InternalPoll internalPoll)
    {
        int totalVotes;
        List<PollOption> options;

        lock (internalPoll.Lock)
        {
            totalVotes = internalPoll.Options.Sum(o => o.VoteCount);
            options = internalPoll.Options.Select(o => new PollOption(
                Id: o.Id,
                Text: o.Text,
                VoteCount: o.VoteCount,
                Percentage: totalVotes == 0 ? 0.0 : (double)o.VoteCount / totalVotes * 100.0
            )).ToList();
        }

        return new Poll(
            Id: internalPoll.Id,
            Question: internalPoll.Question,
            Options: options,
            TotalVotes: totalVotes,
            IsClosed: internalPoll.IsClosed,
            CreatedUtc: internalPoll.CreatedUtc
        );
    }

    public IReadOnlyCollection<Poll> GetAll()
    {
        var bucket = GetBucket();
        return bucket.Polls.Values
            .OrderByDescending(p => p.CreatedUtc)
            .Select(ToPublicPoll)
            .ToList();
    }

    public Poll? GetById(Guid id)
    {
        if (id == Guid.Empty) return null;
        var bucket = GetBucket();
        if (!bucket.Polls.TryGetValue(id, out var internalPoll))
        {
            return null;
        }
        return ToPublicPoll(internalPoll);
    }

    public Poll Create(CreatePollRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var question = request.Question?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(question) || question.Length > 300)
        {
            throw new ArgumentException("Question must be non-empty and at most 300 characters.");
        }

        if (request.Options is null)
        {
            throw new ArgumentException("Options are required.");
        }

        var trimmedOptions = request.Options
            .Select(o => o?.Trim() ?? string.Empty)
            .Where(o => !string.IsNullOrEmpty(o))
            .ToList();

        if (trimmedOptions.Count < 2 || trimmedOptions.Count > 10)
        {
            throw new ArgumentException("Options must contain between 2 and 10 non-empty items.");
        }

        foreach (var opt in trimmedOptions)
        {
            if (opt.Length > 100)
            {
                throw new ArgumentException("Each option text must be at most 100 characters.");
            }
        }

        var lowerSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var opt in trimmedOptions)
        {
            if (!lowerSet.Add(opt))
            {
                throw new ArgumentException("Duplicate option texts within the same poll are not allowed.");
            }
        }

        var internalPoll = new InternalPoll
        {
            Id = Guid.NewGuid(),
            Question = question,
            Options = trimmedOptions.Select(t => new InternalOption
            {
                Id = Guid.NewGuid(),
                Text = t,
                VoteCount = 0
            }).ToList(),
            IsClosed = false,
            CreatedUtc = DateTime.UtcNow
        };

        var bucket = GetBucket();
        bucket.Polls[internalPoll.Id] = internalPoll;

        return ToPublicPoll(internalPoll);
    }

    public Poll Vote(Guid id, VoteRequest request)
    {
        if (id == Guid.Empty || request == null || request.OptionId == Guid.Empty)
        {
            throw new ArgumentException("Invalid poll or option identifier.");
        }

        var bucket = GetBucket();
        if (!bucket.Polls.TryGetValue(id, out var internalPoll))
        {
            throw new KeyNotFoundException("Poll not found.");
        }

        lock (internalPoll.Lock)
        {
            if (internalPoll.IsClosed)
            {
                throw new InvalidOperationException("Poll is closed.");
            }

            var option = internalPoll.Options.FirstOrDefault(o => o.Id == request.OptionId);
            if (option == null)
            {
                throw new ArgumentException("Option does not belong to the poll or is invalid.");
            }

            option.VoteCount++;
        }

        return ToPublicPoll(internalPoll);
    }

    public Poll? Close(Guid id)
    {
        if (id == Guid.Empty) return null;

        var bucket = GetBucket();
        if (!bucket.Polls.TryGetValue(id, out var internalPoll))
        {
            return null;
        }

        lock (internalPoll.Lock)
        {
            internalPoll.IsClosed = true;
        }

        return ToPublicPoll(internalPoll);
    }

    public bool Delete(Guid id)
    {
        if (id == Guid.Empty) return false;

        var bucket = GetBucket();
        return bucket.Polls.TryRemove(id, out _);
    }
}
