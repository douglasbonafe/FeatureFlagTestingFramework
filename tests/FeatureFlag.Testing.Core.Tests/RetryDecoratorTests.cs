using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Decorators;
using FeatureFlag.Testing.Core.Models;
using Moq;
using Xunit;

namespace FeatureFlag.Testing.Core.Tests;

public sealed class RetryDecoratorTests
{
    private static TestContext MakeContext() =>
        new(Guid.NewGuid().ToString("N"), []);

    private static IEnumerable<TestResult> PassResult() =>
        [TestResult.Pass("id", "name", TimeSpan.Zero, [], [])];

    private static IEnumerable<TestResult> FailResult() =>
        [TestResult.Fail("id", "name", TimeSpan.Zero, [], [], "failed")];

    [Fact]
    public async Task Execute_PassesOnFirstAttempt_NeverRetries()
    {
        var inner = new Mock<ITestComponent>();
        inner.Setup(c => c.Name).Returns("Inner");
        inner.Setup(c => c.Id).Returns("inner-id");
        inner.Setup(c => c.RequiredFlagStates).Returns([]);
        inner.Setup(c => c.ShouldExecute(It.IsAny<TestContext>())).Returns(true);
        inner.Setup(c => c.ExecuteAsync(It.IsAny<TestContext>()))
             .ReturnsAsync(PassResult());

        var decorator = new RetryTestComponentDecorator(inner.Object, maxAttempts: 3, delay: TimeSpan.Zero);

        var results = (await decorator.ExecuteAsync(MakeContext())).ToList();

        Assert.Single(results);
        Assert.Equal(TestStatus.Passed, results[0].Status);
        // Should only be called once — no retry needed.
        inner.Verify(c => c.ExecuteAsync(It.IsAny<TestContext>()), Times.Once);
    }

    [Fact]
    public async Task Execute_FailsThenPasses_RetriesSuccessfully()
    {
        var inner = new Mock<ITestComponent>();
        inner.Setup(c => c.Name).Returns("Inner");
        inner.Setup(c => c.Id).Returns("inner-id");
        inner.Setup(c => c.RequiredFlagStates).Returns([]);
        inner.Setup(c => c.ShouldExecute(It.IsAny<TestContext>())).Returns(true);

        // Fail first call, pass second.
        var callCount = 0;
        inner.Setup(c => c.ExecuteAsync(It.IsAny<TestContext>()))
             .ReturnsAsync(() =>
             {
                 callCount++;
                 return callCount == 1 ? FailResult() : PassResult();
             });

        var decorator = new RetryTestComponentDecorator(inner.Object, maxAttempts: 3, delay: TimeSpan.Zero);

        var results = (await decorator.ExecuteAsync(MakeContext())).ToList();

        Assert.Single(results);
        Assert.Equal(TestStatus.Passed, results[0].Status);
        inner.Verify(c => c.ExecuteAsync(It.IsAny<TestContext>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Execute_AlwaysFails_ReturnsLastFailure()
    {
        var inner = new Mock<ITestComponent>();
        inner.Setup(c => c.Name).Returns("Inner");
        inner.Setup(c => c.Id).Returns("inner-id");
        inner.Setup(c => c.RequiredFlagStates).Returns([]);
        inner.Setup(c => c.ShouldExecute(It.IsAny<TestContext>())).Returns(true);
        inner.Setup(c => c.ExecuteAsync(It.IsAny<TestContext>()))
             .ReturnsAsync(FailResult());

        var decorator = new RetryTestComponentDecorator(inner.Object, maxAttempts: 3, delay: TimeSpan.Zero);

        var results = (await decorator.ExecuteAsync(MakeContext())).ToList();

        Assert.Single(results);
        Assert.Equal(TestStatus.Failed, results[0].Status);
        // All 3 attempts should be made.
        inner.Verify(c => c.ExecuteAsync(It.IsAny<TestContext>()), Times.Exactly(3));
    }
}
