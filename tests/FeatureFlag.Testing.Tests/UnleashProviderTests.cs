using System.Net;
using System.Text;
using System.Text.Json;
using FeatureFlag.Testing.Core.Factories;
using FeatureFlag.Testing.Unleash;
using FeatureFlag.Testing.Unleash.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;
using static FeatureFlag.Testing.Tests.Flags;

namespace FeatureFlag.Testing.Tests;

/// <summary>
/// Emulates the slice of the Unleash Admin API the provider uses, with server-side state,
/// so tests check behaviour (what ends up enabled on the server), not just which URLs were hit.
/// </summary>
internal sealed class FakeUnleashServer : HttpMessageHandler
{
    public Dictionary<string, Dictionary<string, bool>> Features { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Requests { get; } = [];
    public List<string?> AuthHeaders { get; } = [];
    public HttpStatusCode? ForceStatus { get; set; }
    public bool Down { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (Down) throw new HttpRequestException("connection refused");

        var path = request.RequestUri!.AbsolutePath;
        Requests.Add($"{request.Method} {path}");
        AuthHeaders.Add(request.Headers.TryGetValues("Authorization", out var v) ? v.Single() : null);

        if (ForceStatus is { } forced)
            return Task.FromResult(new HttpResponseMessage(forced) { Content = new StringContent("server error") });

        var parts = path.Trim('/').Split('/').Select(Uri.UnescapeDataString).ToArray();

        if (parts is ["health"])
            return Json(new { health = "GOOD" });

        if (parts is ["api", "admin", "projects", "default", "features"] && request.Method == HttpMethod.Get)
            return Json(new { features = Features.Keys.Select(k => new { name = k }) });

        if (parts is ["api", "admin", "projects", "default", "features", var flag] && request.Method == HttpMethod.Get)
        {
            return Features.TryGetValue(flag, out var envs)
                ? Json(new { name = flag, environments = envs.Select(e => new { name = e.Key, enabled = e.Value }) })
                : Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        if (parts is ["api", "admin", "projects", "default", "features", var f, "environments", var env, var toggle]
            && request.Method == HttpMethod.Post && Features.TryGetValue(f, out var environments) && environments.ContainsKey(env))
        {
            environments[env] = toggle == "on";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private static Task<HttpResponseMessage> Json(object body) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"),
    });
}

public sealed class UnleashProviderTests
{
    private readonly FakeUnleashServer _server = new();

    public UnleashProviderTests()
    {
        _server.Features["checkout-v2"] = new() { ["development"] = false, ["production"] = true };
        _server.Features["payment-routing"] = new() { ["development"] = true, ["production"] = false };
    }

    private UnleashFeatureFlagProvider Provider() => new(
        new HttpClient(_server) { BaseAddress = new Uri("https://unleash.test/") },
        new UnleashConfiguration { ApiUrl = "https://unleash.test", ApiToken = "*:development.token" });

    [Fact]
    public async Task Override_toggles_only_the_configured_environment_and_restore_puts_the_original_back()
    {
        var provider = Provider();

        await provider.OverrideFlagAsync(On("checkout-v2"));
        Assert.True(_server.Features["checkout-v2"]["development"]);
        Assert.True(_server.Features["checkout-v2"]["production"]);   // untouched

        await provider.OverrideFlagAsync(Off("checkout-v2"));          // second override keeps first original
        await provider.RemoveOverrideAsync("checkout-v2");

        Assert.False(_server.Features["checkout-v2"]["development"]);
        Assert.Contains("POST /api/admin/projects/default/features/checkout-v2/environments/development/on", _server.Requests);
    }

    [Fact]
    public async Task RemoveAll_restores_every_overridden_flag()
    {
        var provider = Provider();
        await provider.OverrideFlagAsync(On("checkout-v2"));
        await provider.OverrideFlagAsync(Off("payment-routing"));

        await provider.RemoveAllOverridesAsync();

        Assert.False(_server.Features["checkout-v2"]["development"]);
        Assert.True(_server.Features["payment-routing"]["development"]);
    }

    [Fact]
    public async Task Overriding_a_flag_unknown_to_Unleash_fails_without_toggling_anything()
    {
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Provider().OverrideFlagAsync(On("chekout-v2")));

        Assert.Contains("does not exist", ex.Message);
        Assert.DoesNotContain(_server.Requests, r => r.StartsWith("POST"));
    }

    [Fact]
    public async Task Variant_overrides_are_rejected_explicitly()
    {
        await Assert.ThrowsAsync<NotSupportedException>(() => Provider().OverrideFlagAsync(On("payment-routing", "adyen")));
        Assert.Empty(_server.Requests);
    }

    [Fact]
    public async Task Reads_environment_state_and_reports_unknown_flags_as_disabled()
    {
        var provider = Provider();

        Assert.True((await provider.GetFlagStateAsync("payment-routing")).IsEnabled);
        Assert.False((await provider.GetFlagStateAsync("checkout-v2")).IsEnabled);
        Assert.False((await provider.GetFlagStateAsync("nope")).IsEnabled);
        Assert.Equal(["checkout-v2", "payment-routing"], (await provider.ListFlagKeysAsync()).Order());
    }

    [Fact]
    public async Task Reads_the_configured_environment_not_the_first_one_returned()
    {
        var production = new UnleashFeatureFlagProvider(
            new HttpClient(_server) { BaseAddress = new Uri("https://unleash.test/") },
            new UnleashConfiguration { ApiUrl = "https://unleash.test", ApiToken = "*:production.token", Environment = "production" });

        Assert.True((await production.GetFlagStateAsync("checkout-v2")).IsEnabled);      // dev=false, prod=true
        Assert.False((await production.GetFlagStateAsync("payment-routing")).IsEnabled); // dev=true, prod=false
    }

    [Fact]
    public async Task Server_errors_surface_as_HttpRequestException_with_status()
    {
        _server.ForceStatus = HttpStatusCode.InternalServerError;

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => Provider().GetFlagStateAsync("checkout-v2"));

        Assert.Equal(HttpStatusCode.InternalServerError, ex.StatusCode);
        Assert.Contains("500", ex.Message);
    }

    [Fact]
    public async Task Health_is_false_when_unreachable_or_non_success()
    {
        Assert.True(await Provider().IsHealthyAsync());
        _server.ForceStatus = HttpStatusCode.ServiceUnavailable;
        Assert.False(await Provider().IsHealthyAsync());
        _server.Down = true;
        Assert.False(await Provider().IsHealthyAsync());
    }

    [Fact]
    public async Task DI_registration_wires_base_address_auth_header_and_registry()
    {
        var services = new ServiceCollection();
        services.AddUnleashFeatureFlagProvider(cfg =>
        {
            cfg.ApiUrl = "https://unleash.test/";
            cfg.ApiToken = "*:development.secret";
        });
        services.Configure<HttpClientFactoryOptions>(UnleashProviderFactory.HttpClientName,
            o => o.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = _server));

        using var sp = services.BuildServiceProvider();
        var registry = sp.GetRequiredService<FeatureFlagProviderRegistry>();
        var provider = registry.Create("UNLEASH");

        await provider.OverrideFlagAsync(On("checkout-v2"));

        Assert.Equal(["unleash"], registry.RegisteredProviderIds);
        Assert.True(_server.Features["checkout-v2"]["development"]);
        Assert.All(_server.AuthHeaders, h => Assert.Equal("*:development.secret", h));
    }

    [Theory]
    [InlineData("", "token", "ApiUrl")]
    [InlineData("ftp://unleash", "token", "ApiUrl")]
    [InlineData("https://unleash", " ", "ApiToken")]
    public void Configuration_validation_names_the_bad_setting(string url, string token, string expected)
    {
        var errors = new UnleashConfiguration { ApiUrl = url, ApiToken = token }.Validate();
        Assert.Contains(errors, e => e.StartsWith(expected));
    }

    [Fact]
    public void Invalid_configuration_fails_when_the_factory_is_resolved()
    {
        var services = new ServiceCollection();
        services.AddUnleashFeatureFlagProvider(cfg => cfg.ApiUrl = "not a url");
        using var sp = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => sp.GetRequiredService<FeatureFlagProviderRegistry>());
    }

    [Fact]
    public void Registry_reports_registered_ids_for_unknown_provider()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => new FeatureFlagProviderRegistry().Create("launchdarkly"));
        Assert.Contains("launchdarkly", ex.Message);
    }
}
