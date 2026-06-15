namespace FeatureFlag.Testing.Core.Composite;

/// <summary>
/// Thrown when a test assertion fails. Distinct from generic exceptions
/// so the runner can differentiate test failures from system errors.
/// </summary>
public sealed class TestAssertionException : Exception
{
    public TestAssertionException(string message) : base(message) { }
    public TestAssertionException(string message, Exception inner) : base(message, inner) { }
}
