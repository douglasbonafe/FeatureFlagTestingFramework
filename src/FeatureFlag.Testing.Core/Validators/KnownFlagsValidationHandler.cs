using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Validators;

/// <summary>
/// Fails when a scenario (or the run's baseline) pins a flag the provider does not know.
/// Catches typos and flags that were renamed or archived in the flag service — otherwise
/// the override would silently create or target the wrong flag.
/// </summary>
public sealed class KnownFlagsValidationHandler : BaseValidationHandler
{
    private readonly IFeatureFlagProvider _provider;
    private readonly ITestComponent _root;

    public KnownFlagsValidationHandler(IFeatureFlagProvider provider, ITestComponent root)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _root = root ?? throw new ArgumentNullException(nameof(root));
    }

    protected override async Task<ValidationResult> ValidateAsync(TestContext context)
    {
        var required = ComponentTree.RequiredFlagKeys(_root)
            .Concat(context.FlagStates.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase);

        var known = new HashSet<string>(await _provider.ListFlagKeysAsync(context.CancellationToken),
            StringComparer.OrdinalIgnoreCase);

        var unknown = required.Where(k => !known.Contains(k)).OrderBy(k => k, StringComparer.Ordinal).ToList();

        return unknown.Count == 0
            ? ValidationResult.Ok()
            : ValidationResult.Fail($"Unknown flag(s) for provider '{_provider.ProviderId}': {string.Join(", ", unknown)}");
    }
}
