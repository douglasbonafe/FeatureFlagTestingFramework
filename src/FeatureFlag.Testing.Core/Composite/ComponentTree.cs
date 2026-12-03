using FeatureFlag.Testing.Core.Decorators;

namespace FeatureFlag.Testing.Core.Composite;

/// <summary>Helpers for walking a component tree (suites, scenarios and decorators).</summary>
public static class ComponentTree
{
    /// <summary>Every flag key pinned anywhere in the tree, de-duplicated case-insensitively.</summary>
    public static IReadOnlyCollection<string> RequiredFlagKeys(ITestComponent root)
    {
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Collect(root, keys);
        return keys;
    }

    private static void Collect(ITestComponent component, HashSet<string> keys)
    {
        foreach (var state in component.RequiredFlagStates)
            keys.Add(state.FlagKey);

        switch (component)
        {
            case TestSuite suite:
                foreach (var child in suite.Children)
                    Collect(child, keys);
                break;
            case TestComponentDecorator decorator:
                Collect(decorator.Inner, keys);
                break;
        }
    }
}
