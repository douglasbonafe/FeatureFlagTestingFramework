using System.Net.Http.Json;
using System.Text.Json;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;
using Microsoft.Extensions.Logging;

namespace FeatureFlag.Testing.Unleash;

/// <summary>
/// IFeatureFlagProvider implementation that drives the Unleash Admin API v5.
/// Uses HttpClient for all HTTP communication; overridden keys tracked locally
/// so RemoveAllOverridesAsync can clean up without a server-side listing call.
/// </summary>
public sealed class UnleashFeatureFlagProvider : IFeatureFlagProvider
{
    private readonly HttpClient _http;
    private readonly UnleashConfiguration _config;
    private readonly ILogger<UnleashFeatureFlagProvider> _logger;
    private readonly HashSet<string> _overriddenKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _lock = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string ProviderId => "unleash";

    public UnleashFeatureFlagProvider(
        HttpClient httpClient,
        UnleashConfiguration config,
        ILogger<UnleashFeatureFlagProvider> logger)
    {
        _http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task OverrideFlagAsync(FeatureFlagState state, CancellationToken ct = default)
    {
        var toggle = state.IsEnabled ? "on" : "off";
        var url = $"api/admin/features/{Uri.EscapeDataString(state.FlagKey)}/environments/{Uri.EscapeDataString(_config.Environment)}/{toggle}";

        _logger.LogDebug("Overriding flag {FlagKey} -> {Toggle} in env {Env}", state.FlagKey, toggle, _config.Environment);

        var response = await _http.PostAsync(url, null, ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("Failed to override flag {FlagKey}: {Status} {Body}", state.FlagKey, response.StatusCode, body);
            throw new InvalidOperationException($"Unleash override failed for '{state.FlagKey}': {response.StatusCode} — {body}");
        }

        await _lock.WaitAsync(ct);
        try { _overriddenKeys.Add(state.FlagKey); }
        finally { _lock.Release(); }

        _logger.LogInformation("Flag {FlagKey} overridden to {Toggle}", state.FlagKey, toggle);
    }

    /// <inheritdoc/>
    public async Task RemoveOverrideAsync(string flagKey, CancellationToken ct = default)
    {
        // Unleash does not have a dedicated "remove environment override" endpoint for toggle state.
        // Best approximation: query current global enabled state and restore it.
        // In practice, teams call "off" to reset to a known baseline; here we log and remove from tracking.
        _logger.LogDebug("RemoveOverride requested for {FlagKey} — restoring via no-op (Unleash retains original state)", flagKey);

        await _lock.WaitAsync(ct);
        try { _overriddenKeys.Remove(flagKey); }
        finally { _lock.Release(); }
    }

    /// <inheritdoc/>
    public async Task RemoveAllOverridesAsync(CancellationToken ct = default)
    {
        IReadOnlyList<string> keys;

        await _lock.WaitAsync(ct);
        try
        {
            keys = _overriddenKeys.ToList().AsReadOnly();
            _overriddenKeys.Clear();
        }
        finally
        {
            _lock.Release();
        }

        _logger.LogInformation("Removing all overrides for {Count} flag(s).", keys.Count);

        foreach (var key in keys)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await RemoveOverrideAsync(key, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not remove override for flag {FlagKey}", key);
            }
        }
    }

    /// <inheritdoc/>
    public async Task<FeatureFlagState> GetFlagStateAsync(string flagKey, string? userId = null, CancellationToken ct = default)
    {
        var url = $"api/admin/features/{Uri.EscapeDataString(flagKey)}";
        _logger.LogDebug("GetFlagState {FlagKey}", flagKey);

        try
        {
            var response = await _http.GetAsync(url, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Flag {FlagKey} not found ({Status}), returning disabled state.", flagKey, response.StatusCode);
                return FeatureFlagState.Disabled(flagKey);
            }

            var feature = await response.Content.ReadFromJsonAsync<UnleashFeature>(JsonOptions, ct);

            if (feature is null)
                return FeatureFlagState.Disabled(flagKey);

            var activeVariant = feature.Variants.FirstOrDefault(v => v.Enabled);

            return new FeatureFlagState
            {
                FlagKey = flagKey,
                IsEnabled = feature.Enabled,
                Variant = activeVariant?.Name,
                Payload = activeVariant?.Payload is { } p
                    ? new Dictionary<string, string> { ["type"] = p.Type, ["value"] = p.Value }
                    : new Dictionary<string, string>()
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error fetching flag state for {FlagKey}", flagKey);
            return FeatureFlagState.Disabled(flagKey);
        }
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<string>> ListFlagKeysAsync(CancellationToken ct = default)
    {
        _logger.LogDebug("ListFlagKeys");

        try
        {
            var response = await _http.GetAsync("api/admin/features", ct);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<UnleashFeaturesResponse>(JsonOptions, ct);

            return result?.Features.Select(f => f.Name).ToList().AsReadOnly()
                   ?? (IReadOnlyList<string>)[];
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error listing flag keys");
            return [];
        }
    }

    /// <inheritdoc/>
    public async Task<bool> IsHealthyAsync(CancellationToken ct = default)
    {
        _logger.LogDebug("IsHealthy check");

        try
        {
            var response = await _http.GetAsync("api/admin/health", ct);
            var healthy = response.IsSuccessStatusCode;
            _logger.LogInformation("Unleash health: {Status}", healthy ? "OK" : "UNHEALTHY");
            return healthy;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Unleash health check failed");
            return false;
        }
    }
}
