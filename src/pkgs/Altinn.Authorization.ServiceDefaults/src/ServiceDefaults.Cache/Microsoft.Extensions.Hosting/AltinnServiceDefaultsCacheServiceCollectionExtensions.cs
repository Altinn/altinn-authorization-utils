using System.Diagnostics.CodeAnalysis;
using Altinn.Authorization.ServiceDefaults;
using Altinn.Authorization.ServiceDefaults.Cache;
using CommunityToolkit.Diagnostics;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Microsoft.Extensions.Hosting;

/// <summary>
/// Host builder extensions for hybrid caching.
/// </summary>
[ExcludeFromCodeCoverage]
public static class AltinnServiceDefaultsCacheServiceCollectionExtensions
{
    /// <param name="builder">The host application builder.</param>
    extension(IHostApplicationBuilder builder)
    {
        /// <summary>
        /// Registers <see cref="HybridCache"/> using the configured <see cref="AltinnServiceDescriptor"/> service name.
        /// The local tier is always available; the distributed Valkey tier is registered when enabled in
        /// <c>Altinn:Cache:Valkey</c>.
        /// </summary>
        /// <param name="configure">An optional callback to customize startup connection settings after binding configuration.</param>
        /// <returns>An <see cref="IHybridCacheBuilder"/> for further cache configuration.</returns>
        /// <exception cref="InvalidOperationException">No Altinn service descriptor is registered.</exception>
        public IHybridCacheBuilder AddAltinnCache(
            Action<AltinnCacheStartupSettings>? configure = null)
        {
            Guard.IsNotNull(builder);

            var serviceDescriptor = builder.Services.GetAltinnServiceDescriptor();

            return AddAltinnCache(builder, serviceDescriptor.Name, configure);
        }

        /// <summary>
        /// Registers <see cref="HybridCache"/> with settings from <c>Altinn:Cache</c> and the specified service name.
        /// The local tier is always available; the distributed Valkey tier is registered when enabled in
        /// <c>Altinn:Cache:Valkey</c>. The selected mode is reported by the pre-start logger.
        /// </summary>
        /// <param name="serviceName">The service name included in the distributed cache key prefix.</param>
        /// <param name="configure">An optional callback to customize startup connection settings after binding configuration.</param>
        /// <returns>An <see cref="IHybridCacheBuilder"/> for further cache configuration.</returns>
        /// <exception cref="ArgumentException"><paramref name="serviceName"/> is empty or whitespace.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="serviceName"/> is null.</exception>
        public IHybridCacheBuilder AddAltinnCache(
            string serviceName,
            Action<AltinnCacheStartupSettings>? configure = null)
        {
            Guard.IsNotNull(builder);
            Guard.IsNotNullOrWhiteSpace(serviceName);

            var services = builder.Services;
            var logger = AltinnPreStartLogger.Create(builder.Configuration, nameof(AltinnServiceDefaultsCacheServiceCollectionExtensions));

            var cacheBuilder = services.AddHybridCache();
            if (services.Contains(Marker.Descriptor))
            {
                ThrowHelper.ThrowInvalidOperationException("Altinn cache has already been registered.");
            }

            services.Add(Marker.Descriptor);
            AltinnCacheStartupSettings settings = new();
            builder.Configuration.GetSection(AltinnCacheSettings.SectionName).Bind(settings);
            configure?.Invoke(settings);

            var validation = new DataAnnotationValidateOptions<AltinnCacheStartupSettings>(Microsoft.Extensions.Options.Options.DefaultName)
                .Validate(Microsoft.Extensions.Options.Options.DefaultName, settings);
            if (validation.Failed)
            {
                throw new OptionsValidationException(Microsoft.Extensions.Options.Options.DefaultName, typeof(AltinnCacheStartupSettings), validation.Failures);
            }

            settings.MakeReadOnly();
            services.AddSingleton(settings);

            // Keep the reloadable view separate from the startup snapshot. Validate cache policy
            // here; connection settings are validated at startup and credentials reload separately.
            services.AddOptions<AltinnCacheSettings>()
                .BindConfiguration(AltinnCacheSettings.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddSingleton<IConfigureOptions<HybridCacheOptions>, ConfigureHybridCacheOptionsFromAltinnCacheSettings>();

            if (settings.Valkey is { Enabled: true })
            {
                var instanceName = $"{serviceName}:{settings.Valkey.KeyNamespaceVersion}:";
                logger.Log($"Configuring Valkey distributed cache with instance name '{instanceName}'");
                services.AddStackExchangeRedisCache(o => o.InstanceName = instanceName);
                services.AddOptions<AltinnValkeyCacheCredentials>()
                    .BindConfiguration($"{AltinnCacheSettings.SectionName}:Valkey");
                services.AddHostedService<ValkeyCacheStartupInitializer>();
                services.AddSingleton<IConfigureOptions<RedisCacheOptions>, ConfigureRedisCacheOptionsFromAltinnCacheSettings>();
            }
            else
            {
                logger.Log("Configuring local (in-memory) cache only");
                // Isolate HybridCache from distributed caches registered by other components,
                // including for removals and calls with explicit entry options.
                services.AddKeyedSingleton<IDistributedCache, MemoryDistributedCache>(Marker.Descriptor);
                services.Configure<HybridCacheOptions>(options => options.DistributedCacheServiceKey = Marker.Descriptor);
            }

            return cacheBuilder;
        }
    }

    private sealed class Marker
    {
        public static readonly ServiceDescriptor Descriptor = ServiceDescriptor.Singleton<Marker, Marker>();
    }
}
