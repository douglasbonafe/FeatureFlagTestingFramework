namespace FeatureFlag.Testing.Core.Models;

/// <summary>
/// Immutable state of a feature flag: on/off plus an optional variant name.
/// </summary>
public sealed record FeatureFlagState
{
    public required string FlagKey { get; init; }
    public required bool IsEnabled { get; init; }
    public string? Variant { get; init; }

    public static FeatureFlagState Enabled(string flagKey, string? variant = null) =>
        new() { FlagKey = flagKey, IsEnabled = true, Variant = variant };

    public static FeatureFlagState Disabled(string flagKey) =>
        new() { FlagKey = flagKey, IsEnabled = false };

    public override string ToString() =>
        $"[{FlagKey}={(IsEnabled ? "on" : "off")}{(Variant != null ? $":{Variant}" : "")}]";
}
