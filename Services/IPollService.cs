namespace DummyLoginApi.Services;

using DummyLoginApi.Models;

public interface IPollService
{
    IReadOnlyCollection<Poll> GetAll();
    Poll? GetById(Guid id);
    Poll Create(CreatePollRequest request);
    Poll Vote(Guid id, VoteRequest request);
    Poll? Close(Guid id);
    bool Delete(Guid id);
}
