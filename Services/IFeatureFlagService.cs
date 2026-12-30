namespace DummyLoginApi.Services;

using DummyLoginApi.Models;

public interface IFeatureFlagService
{
    IReadOnlyCollection<FeatureFlag> GetAll();
    FeatureFlag? GetByKey(string key);
    FeatureFlag Create(CreateFeatureFlagRequest request);
    FeatureFlag? Update(string key, UpdateFeatureFlagRequest request);
    FeatureFlagEvaluationResult? Evaluate(string key, string? userId);
    bool Delete(string key);
}
