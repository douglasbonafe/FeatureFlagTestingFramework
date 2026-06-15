using FeatureFlag.Testing.Core.Models;

namespace FeatureFlag.Testing.Core.Validators;

/// <summary>
/// Chain of Responsibility (GoF) — each handler validates one aspect
/// of the test context before execution begins.
/// </summary>
public interface ITestValidationHandler
{
    ITestValidationHandler? Next { get; }
    ITestValidationHandler SetNext(ITestValidationHandler next);
    Task<ValidationResult> HandleAsync(TestContext context);
}

public sealed record ValidationResult(bool IsValid, string? Error = null)
{
    public static ValidationResult Ok() => new(true);
    public static ValidationResult Fail(string error) => new(false, error);
}
