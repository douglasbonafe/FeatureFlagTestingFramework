namespace FeatureFlag.Testing.Unleash;

/// <summary>
/// Settings for <see cref="UnleashFeatureFlagProvider"/>. Bind from the "Unleash" config section
/// or set in code. <see cref="ApiToken"/> must be an Admin API token (or a PAT).
/// </summary>
public sealed class UnleashConfiguration
{
    public const string SectionName = "Unleash";

    public string ApiUrl { get; set; } = string.Empty;
    public string ApiToken { get; set; } = string.Empty;
    public string Project { get; set; } = "default";
    public string Environment { get; set; } = "development";
    public TimeSpan HttpTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>Returns the configuration problems, empty when valid.</summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (!Uri.TryCreate(ApiUrl, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            errors.Add("ApiUrl must be an absolute http(s) URL.");
        if (string.IsNullOrWhiteSpace(ApiToken))
            errors.Add("ApiToken is required.");
        if (string.IsNullOrWhiteSpace(Project))
            errors.Add("Project is required.");
        if (string.IsNullOrWhiteSpace(Environment))
            errors.Add("Environment is required.");
        if (HttpTimeout <= TimeSpan.Zero)
            errors.Add("HttpTimeout must be positive.");
        return errors;
    }
}
