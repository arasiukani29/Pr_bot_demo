namespace DummyLoginApi.Models;

public class FeatureFlag
{
    public string Key { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnabled { get; set; }
    public int RolloutPercentage { get; set; } = 100;
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }

    public FeatureFlag Clone() => new FeatureFlag
    {
        Key = Key,
        Description = Description,
        IsEnabled = IsEnabled,
        RolloutPercentage = RolloutPercentage,
        CreatedUtc = CreatedUtc,
        UpdatedUtc = UpdatedUtc
    };
}

public class CreateFeatureFlagRequest
{
    public string Key { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnabled { get; set; } = false;
    public int RolloutPercentage { get; set; } = 100;
}

public class UpdateFeatureFlagRequest
{
    public string? Description { get; set; }
    public bool? IsEnabled { get; set; }
    public int? RolloutPercentage { get; set; }
}

public record FeatureFlagEvaluationResult(string Key, bool Enabled);
