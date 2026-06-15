using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Validators;

/// <summary>
/// Abstract base for Chain of Responsibility handlers.
/// Passes to the next handler if this one passes.
/// </summary>
public abstract class BaseValidationHandler : ITestValidationHandler
{
    public ITestValidationHandler? Next { get; private set; }

    public ITestValidationHandler SetNext(ITestValidationHandler next)
    {
        Next = next;
        return next;
    }

    public async Task<ValidationResult> HandleAsync(TestContext context)
    {
        var result = await ValidateAsync(context);
        if (!result.IsValid) return result;
        return Next is not null ? await Next.HandleAsync(context) : ValidationResult.Ok();
    }

    protected abstract Task<ValidationResult> ValidateAsync(TestContext context);
}
