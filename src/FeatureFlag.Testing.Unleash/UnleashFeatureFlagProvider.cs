using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace FeatureFlag.Testing.Unleash;

/// <summary>
/// <see cref="IFeatureFlagProvider"/> that toggles flags through the Unleash Admin API
/// (project-scoped endpoints) for one project + environment:
/// <list type="bullet">
/// <item><c>GET  api/admin/projects/{project}/features/{flag}</c> — read the environment's enabled state</item>
/// <item><c>POST api/admin/projects/{project}/features/{flag}/environments/{env}/on|off</c> — toggle</item>
/// <item><c>GET  api/admin/projects/{project}/features</c> — list flag names</item>
/// <item><c>GET  health</c> — health check</item>
/// </list>
/// The first override of a flag records its original enabled state; <see cref="RemoveOverrideAsync"/>
/// toggles it back. Variants are not supported: Unleash resolves weighted variants per request in the
/// SDK, so forcing one would mean rewriting the flag's variant configuration.
/// </summary>
public sealed class UnleashFeatureFlagProvider : IFeatureFlagProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly UnleashConfiguration _config;
    private readonly ILogger<UnleashFeatureFlagProvider> _logger;
    private readonly Dictionary<string, bool> _originalEnabled = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _lock = new(1, 1);

    public UnleashFeatureFlagProvider(
        HttpClient httpClient,
        UnleashConfiguration config,
        ILogger<UnleashFeatureFlagProvider>? logger = null)
    {
        _http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _logger = logger ?? NullLogger<UnleashFeatureFlagProvider>.Instance;
    }

    public string ProviderId => "unleash";

    public async Task OverrideFlagAsync(FeatureFlagState state, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Variant is not null)
            throw new NotSupportedException(
                $"Unleash provider cannot force variant '{state.Variant}' of '{state.FlagKey}'; only on/off overrides are supported.");

        await _lock.WaitAsync(ct);
        try
        {
            if (!_originalEnabled.ContainsKey(state.FlagKey))
            {
                var original = await FetchEnabledAsync(state.FlagKey, ct)
                    ?? throw new InvalidOperationException(
                        $"Flag '{state.FlagKey}' does not exist in Unleash project '{_config.Project}'.");
                _originalEnabled[state.FlagKey] = original;
            }

            await ToggleAsync(state.FlagKey, state.IsEnabled, ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task RemoveOverrideAsync(string flagKey, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            if (!_originalEnabled.TryGetValue(flagKey, out var original))
                return;

            await ToggleAsync(flagKey, original, ct);
            _originalEnabled.Remove(flagKey);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task RemoveAllOverridesAsync(CancellationToken ct = default)
    {
        List<string> keys;
        await _lock.WaitAsync(ct);
        try { keys = [.. _originalEnabled.Keys]; }
        finally { _lock.Release(); }

        foreach (var key in keys)
            await RemoveOverrideAsync(key, ct);
    }

    public async Task<FeatureFlagState> GetFlagStateAsync(string flagKey, CancellationToken ct = default)
    {
        var enabled = await FetchEnabledAsync(flagKey, ct);
        return enabled == true ? FeatureFlagState.Enabled(flagKey) : FeatureFlagState.Disabled(flagKey);
    }

    public async Task<IReadOnlyList<string>> ListFlagKeysAsync(CancellationToken ct = default)
    {
        using var response = await _http.GetAsync($"api/admin/projects/{Esc(_config.Project)}/features", ct);
        await EnsureSuccessAsync(response, "list flags", ct);
        var body = await response.Content.ReadFromJsonAsync<UnleashFeaturesResponse>(JsonOptions, ct);
        return body?.Features.Select(f => f.Name).ToList() ?? [];
    }

    public async Task<bool> IsHealthyAsync(CancellationToken ct = default)
    {
        try
        {
            using var response = await _http.GetAsync("health", ct);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Unleash health check failed");
            return false;
        }
    }

    /// <summary>Enabled state in the configured environment; null when the flag does not exist.</summary>
    private async Task<bool?> FetchEnabledAsync(string flagKey, CancellationToken ct)
    {
        using var response = await _http.GetAsync($"api/admin/projects/{Esc(_config.Project)}/features/{Esc(flagKey)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        await EnsureSuccessAsync(response, $"read '{flagKey}'", ct);
        var feature = await response.Content.ReadFromJsonAsync<UnleashFeature>(JsonOptions, ct)
            ?? throw new InvalidOperationException($"Empty response reading '{flagKey}'.");

        var env = feature.Environments.FirstOrDefault(e =>
            string.Equals(e.Name, _config.Environment, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                $"Flag '{flagKey}' has no environment '{_config.Environment}' in project '{_config.Project}'.");

        return env.Enabled;
    }

    private async Task ToggleAsync(string flagKey, bool enabled, CancellationToken ct)
    {
        var url = $"api/admin/projects/{Esc(_config.Project)}/features/{Esc(flagKey)}/environments/{Esc(_config.Environment)}/{(enabled ? "on" : "off")}";
        using var response = await _http.PostAsync(url, content: null, ct);
        await EnsureSuccessAsync(response, $"toggle '{flagKey}' {(enabled ? "on" : "off")}", ct);
        _logger.LogInformation("Unleash flag {Flag} set {State} in {Env}", flagKey, enabled ? "on" : "off", _config.Environment);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, string action, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var body = await response.Content.ReadAsStringAsync(ct);
        throw new HttpRequestException(
            $"Unleash failed to {action}: {(int)response.StatusCode} {response.ReasonPhrase} {body}".TrimEnd(),
            null,
            response.StatusCode);
    }

    private static string Esc(string value) => Uri.EscapeDataString(value);
}
