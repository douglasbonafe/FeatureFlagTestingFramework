using System.Text.Json.Serialization;

namespace FeatureFlag.Testing.Unleash;

/// <summary>Subset of the Unleash Admin API payloads this provider reads.</summary>
internal sealed class UnleashFeaturesResponse
{
    [JsonPropertyName("features")]
    public List<UnleashFeature> Features { get; set; } = [];
}

internal sealed class UnleashFeature
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("environments")]
    public List<UnleashFeatureEnvironment> Environments { get; set; } = [];
}

internal sealed class UnleashFeatureEnvironment
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }
}
