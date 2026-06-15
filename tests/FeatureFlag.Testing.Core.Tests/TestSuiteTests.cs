using FeatureFlag.Testing.Core.Composite;
using FeatureFlag.Testing.Core.Models;
using Moq;
using Xunit;

namespace FeatureFlag.Testing.Core.Tests;

public sealed class TestSuiteTests
{
    private static TestContext MakeContext() =>
        new(Guid.NewGuid().ToString("N"), []);

    [Fact]
    public void AddChild_IncreasesChildCount()
    {
        var suite = new TestSuite("s1", "Suite");
        var child = new Mock<ITestComponent>();
        child.Setup(c => c.ShouldExecute(It.IsAny<TestContext>())).Returns(true);
        child.Setup(c => c.RequiredFlagStates).Returns([]);

        suite.Add(child.Object);

        Assert.Single(suite.Children);
    }

    [Fact]
    public async Task ExecuteAsync_RunsAllChildren()
    {
        var suite = new TestSuite("s2", "Suite");

        var child1 = new Mock<ITestComponent>();
        var child2 = new Mock<ITestComponent>();

        var result1 = TestResult.Pass("c1", "Child 1", TimeSpan.Zero, [], []);
        var result2 = TestResult.Pass("c2", "Child 2", TimeSpan.Zero, [], []);

        child1.Setup(c => c.ShouldExecute(It.IsAny<TestContext>())).Returns(true);
        child1.Setup(c => c.RequiredFlagStates).Returns([]);
        child1.Setup(c => c.ExecuteAsync(It.IsAny<TestContext>()))
              .ReturnsAsync([result1]);

        child2.Setup(c => c.ShouldExecute(It.IsAny<TestContext>())).Returns(true);
        child2.Setup(c => c.RequiredFlagStates).Returns([]);
        child2.Setup(c => c.ExecuteAsync(It.IsAny<TestContext>()))
              .ReturnsAsync([result2]);

        suite.Add(child1.Object);
        suite.Add(child2.Object);

        await suite.ExecuteAsync(MakeContext());

        child1.Verify(c => c.ExecuteAsync(It.IsAny<TestContext>()), Times.Once);
        child2.Verify(c => c.ExecuteAsync(It.IsAny<TestContext>()), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsCombinedResults()
    {
        var suite = new TestSuite("s3", "Suite");

        var result1 = TestResult.Pass("c1", "Child 1", TimeSpan.Zero, [], []);
        var result2 = TestResult.Fail("c2", "Child 2", TimeSpan.Zero, [], [], "oops");

        var child1 = new Mock<ITestComponent>();
        child1.Setup(c => c.ShouldExecute(It.IsAny<TestContext>())).Returns(true);
        child1.Setup(c => c.RequiredFlagStates).Returns([]);
        child1.Setup(c => c.ExecuteAsync(It.IsAny<TestContext>())).ReturnsAsync([result1]);

        var child2 = new Mock<ITestComponent>();
        child2.Setup(c => c.ShouldExecute(It.IsAny<TestContext>())).Returns(true);
        child2.Setup(c => c.RequiredFlagStates).Returns([]);
        child2.Setup(c => c.ExecuteAsync(It.IsAny<TestContext>())).ReturnsAsync([result2]);

        suite.Add(child1.Object);
        suite.Add(child2.Object);

        var results = (await suite.ExecuteAsync(MakeContext())).ToList();

        Assert.Equal(2, results.Count);
        Assert.Contains(results, r => r.Status == TestStatus.Passed);
        Assert.Contains(results, r => r.Status == TestStatus.Failed);
    }

    [Fact]
    public void ShouldExecute_AlwaysReturnsTrue()
    {
        var suite = new TestSuite("s4", "Suite");
        Assert.True(suite.ShouldExecute(MakeContext()));
    }
}
