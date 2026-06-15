namespace FeatureFlag.Testing.Core.Composite;

/// <summary>
/// Fluent assertion helpers. Throws TestAssertionException on failure
/// so the runner knows to record a FAIL rather than an ERROR.
/// </summary>
public static class TestAssert
{
    public static void IsTrue(bool condition, string message = "Expected true but got false") =>
        Execute(condition, message);

    public static void IsFalse(bool condition, string message = "Expected false but got true") =>
        Execute(!condition, message);

    public static void AreEqual<T>(T expected, T actual, string? message = null) where T : IEquatable<T>
    {
        if (!expected.Equals(actual))
            throw new TestAssertionException(message ?? $"Expected [{expected}] but got [{actual}]");
    }

    public static void IsNotNull(object? value, string message = "Expected non-null value") =>
        Execute(value is not null, message);

    public static void IsNull(object? value, string message = "Expected null value") =>
        Execute(value is null, message);

    public static void Contains(string haystack, string needle, StringComparison comparison = StringComparison.Ordinal)
    {
        if (!haystack.Contains(needle, comparison))
            throw new TestAssertionException($"Expected string to contain '{needle}' but got '{haystack}'");
    }

    public static void Throws<TException>(Action action, string? message = null)
        where TException : Exception
    {
        try
        {
            action();
            throw new TestAssertionException(message ?? $"Expected {typeof(TException).Name} but no exception was thrown");
        }
        catch (TException) { /* expected */ }
    }

    public static async Task ThrowsAsync<TException>(Func<Task> action, string? message = null)
        where TException : Exception
    {
        try
        {
            await action();
            throw new TestAssertionException(message ?? $"Expected {typeof(TException).Name} but no exception was thrown");
        }
        catch (TException) { /* expected */ }
    }

    public static void FlagIsEnabled(Models.TestContext context, string flagKey) =>
        Execute(context.IsFlagEnabled(flagKey), $"Expected flag '{flagKey}' to be enabled");

    public static void FlagIsDisabled(Models.TestContext context, string flagKey) =>
        Execute(!context.IsFlagEnabled(flagKey), $"Expected flag '{flagKey}' to be disabled");

    private static void Execute(bool condition, string message)
    {
        if (!condition) throw new TestAssertionException(message);
    }
}
