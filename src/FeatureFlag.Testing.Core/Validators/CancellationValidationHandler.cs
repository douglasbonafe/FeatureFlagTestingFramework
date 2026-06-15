using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Validators;

/// <summary>
/// Short-circuits the chain if cancellation has been requested.
/// </summary>
public sealed class CancellationValidationHandler : BaseValidationHandler
{
    protected override Task<ValidationResult> ValidateAsync(TestContext context)
    {
        return Task.FromResult(context.CancellationToken.IsCancellationRequested
            ? ValidationResult.Fail("Test run cancelled.")
            : ValidationResult.Ok());
    }
}
