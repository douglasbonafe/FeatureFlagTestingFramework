namespace FeatureFlag.Testing.Unleash;

/// <summary>
/// Configuration for the Unleash provider.
/// Bind from appsettings.json: "Unleash" section.
/// </summary>
public sealed class UnleashConfiguration
{
    public const string SectionName = "Unleash";

    public required string ApiUrl { get; init; }
    public required string ApiToken { get; init; }
    public string AppName { get; init; } = "feature-flag-test-framework";
    public string Environment { get; init; } = "test";
    public TimeSpan HttpTimeout { get; init; } = TimeSpan.FromSeconds(10);
    public bool ValidateSsl { get; init; } = true;
}
