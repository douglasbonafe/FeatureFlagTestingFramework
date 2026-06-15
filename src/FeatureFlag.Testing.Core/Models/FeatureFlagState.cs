namespace FeatureFlag.Testing.Core.Models;

/// <summary>
/// Represents the state of a feature flag during a test scenario.
/// Immutable value object.
/// </summary>
public sealed record FeatureFlagState
{
    public required string FlagKey { get; init; }
    public required bool IsEnabled { get; init; }
    public string? Variant { get; init; }
    public IReadOnlyDictionary<string, string> Payload { get; init; } = new Dictionary<string, string>();

    public static FeatureFlagState Enabled(string flagKey, string? variant = null) =>
        new() { FlagKey = flagKey, IsEnabled = true, Variant = variant };

    public static FeatureFlagState Disabled(string flagKey) =>
        new() { FlagKey = flagKey, IsEnabled = false };

    public override string ToString() =>
        $"[{FlagKey}={IsEnabled}{(Variant != null ? $":{Variant}" : "")}]";
}
