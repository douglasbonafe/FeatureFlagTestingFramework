using FeatureFlag.Testing.Core.Factories;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Observers;
using FeatureFlag.Testing.Core.Strategies;
using Microsoft.Extensions.DependencyInjection;

namespace FeatureFlag.Testing.Core.Extensions;

/// <summary>
/// DI registration helpers following the MS Extensions pattern.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFeatureFlagTestingCore(this IServiceCollection services)
    {
        services.AddSingleton<TestEventBus>();
        services.AddSingleton<FeatureFlagProviderRegistry>();
        services.AddTransient<ITestExecutionStrategy, SequentialExecutionStrategy>();

        return services;
    }

    public static IServiceCollection AddTestReporter<TReporter>(this IServiceCollection services)
        where TReporter : class, ITestReporter
    {
        services.AddSingleton<ITestReporter, TReporter>();
        return services;
    }

    public static IServiceCollection AddTestEventObserver<TObserver>(this IServiceCollection services)
        where TObserver : class, ITestEventObserver
    {
        services.AddTransient<ITestEventObserver, TObserver>();
        return services;
    }

    public static IServiceCollection AddFeatureFlagProvider<TFactory>(this IServiceCollection services)
        where TFactory : class, IFeatureFlagProviderFactory
    {
        services.AddTransient<IFeatureFlagProviderFactory, TFactory>();
        return services;
    }
}
