using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Validators;

/// <summary>Fails when the flag provider reports itself unhealthy.</summary>
public sealed class ProviderHealthValidationHandler : BaseValidationHandler
{
    private readonly IFeatureFlagProvider _provider;

    public ProviderHealthValidationHandler(IFeatureFlagProvider provider) =>
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));

    protected override async Task<ValidationResult> ValidateAsync(TestContext context) =>
        await _provider.IsHealthyAsync(context.CancellationToken)
            ? ValidationResult.Ok()
            : ValidationResult.Fail($"Feature flag provider '{_provider.ProviderId}' is not healthy.");
}
