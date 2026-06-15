using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Validators;

/// <summary>
/// Validates that all flags required by a scenario are present in the context.
/// </summary>
public sealed class RequiredFlagsValidationHandler : BaseValidationHandler
{
    private readonly ITestComponent _component;

    public RequiredFlagsValidationHandler(ITestComponent component)
    {
        _component = component;
    }

    protected override Task<ValidationResult> ValidateAsync(TestContext context)
    {
        var missingFlags = _component.RequiredFlagStates
            .Select(f => f.FlagKey)
            .Where(k => !context.FlagStates.ContainsKey(k))
            .ToList();

        return Task.FromResult(missingFlags.Count == 0
            ? ValidationResult.Ok()
            : ValidationResult.Fail($"Missing required flags: {string.Join(", ", missingFlags)}"));
    }
}
