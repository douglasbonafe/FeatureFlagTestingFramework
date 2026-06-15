using System.Text.Json.Serialization;

namespace FeatureFlag.Testing.Unleash;

/// <summary>Internal DTOs for Unleash Admin API v5.</summary>
internal sealed class UnleashFeaturesResponse
{
    [JsonPropertyName("features")]
    public List<UnleashFeature> Features { get; set; } = [];
}

internal sealed class UnleashFeature
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("variants")]
    public List<UnleashVariant> Variants { get; set; } = [];
}

internal sealed class UnleashVariant
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("payload")]
    public UnleashPayload? Payload { get; set; }
}

internal sealed class UnleashPayload
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;
}

internal sealed class UnleashOverrideRequest
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }
}
