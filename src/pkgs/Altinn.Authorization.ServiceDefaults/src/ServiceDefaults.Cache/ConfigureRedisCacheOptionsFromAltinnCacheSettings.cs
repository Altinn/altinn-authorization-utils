using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Altinn.Authorization.ServiceDefaults.Cache;

/// <summary>
/// Configures <see cref="RedisCacheOptions"/> from <see cref="AltinnCacheSettings"/>.
/// </summary>
internal sealed class ConfigureRedisCacheOptionsFromAltinnCacheSettings
    : IConfigureNamedOptions<RedisCacheOptions>
    , IDisposable
{
    private readonly ConfigurationOptions _connectionOptions = new();
    private readonly IDisposable? _subscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigureRedisCacheOptionsFromAltinnCacheSettings"/> class.
    /// </summary>
    public ConfigureRedisCacheOptionsFromAltinnCacheSettings(
        IOptionsMonitor<AltinnCacheSettings> settings,
        IOptionsMonitorCache<RedisCacheOptions> cache)
    {
        settings.CurrentValue.Valkey.ConfigureConfigurationOptions(_connectionOptions);
        _subscription = settings.OnChange((updated, name) =>
        {
            if (string.Equals(name, Microsoft.Extensions.Options.Options.DefaultName, StringComparison.Ordinal))
            {
                // RedisCache retains its options and multiplexer. Update the shared connection options so
                // subsequent handshakes use the new credentials, including after a failed reconnect.
                updated.Valkey.ConfigureConfigurationOptions(_connectionOptions);
                cache.Clear();
            }
        });
    }

    /// <inheritdoc/>
    public void Dispose()
        => _subscription?.Dispose();

    /// <inheritdoc/>
    public void Configure(RedisCacheOptions options)
        => Configure(Microsoft.Extensions.Options.Options.DefaultName, options);

    /// <inheritdoc/>
    public void Configure(string? name, RedisCacheOptions options)
    {
        options.ConfigurationOptions = _connectionOptions;
    }
}
