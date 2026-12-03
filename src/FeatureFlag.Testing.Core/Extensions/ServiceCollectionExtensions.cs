using FeatureFlag.Testing.Core.Factories;
using FeatureFlag.Testing.Core.Interfaces;
using FeatureFlag.Testing.Core.Observers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FeatureFlag.Testing.Core.Extensions;

/// <summary>
/// DI registration helpers.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers the event bus and a provider registry fed by every registered factory.</summary>
    public static IServiceCollection AddFeatureFlagTestingCore(this IServiceCollection services)
    {
        services.TryAddSingleton<TestEventBus>();
        services.TryAddSingleton(sp => new FeatureFlagProviderRegistry(sp.GetServices<IFeatureFlagProviderFactory>()));
        return services;
    }

    public static IServiceCollection AddFeatureFlagProvider<TFactory>(this IServiceCollection services)
        where TFactory : class, IFeatureFlagProviderFactory
    {
        services.AddSingleton<IFeatureFlagProviderFactory, TFactory>();
        return services;
    }
}
