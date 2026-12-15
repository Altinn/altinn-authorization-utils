using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Altinn.Authorization.ServiceDefaults.Cache;

/// <summary>
/// Configures <see cref="RedisCacheOptions"/> from <see cref="AltinnCacheStartupSettings"/>.
/// </summary>
internal sealed partial class ConfigureRedisCacheOptionsFromAltinnCacheSettings
    : IConfigureNamedOptions<RedisCacheOptions>
    , IDisposable
{
    private readonly ConfigurationOptions _connectionOptions = new();
    private readonly IDisposable? _subscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigureRedisCacheOptionsFromAltinnCacheSettings"/> class.
    /// </summary>
    public ConfigureRedisCacheOptionsFromAltinnCacheSettings(
        AltinnCacheStartupSettings settings,
        IOptionsMonitor<AltinnValkeyCacheCredentials> credentials,
        IOptionsMonitorCache<RedisCacheOptions> cache,
        ILogger<ConfigureRedisCacheOptionsFromAltinnCacheSettings> logger)
    {
        settings.Valkey.ConfigureConfigurationOptions(_connectionOptions);
        var initialCredentials = credentials.CurrentValue;
        initialCredentials.Validate();
        TryUpdateCredentials(initialCredentials);
        _subscription = credentials.OnChange((updated, name) =>
        {
            if (string.Equals(name, Microsoft.Extensions.Options.Options.DefaultName, StringComparison.Ordinal))
            {
                if (TryUpdateCredentials(updated))
                {
                    cache.Clear();
                }
                else
                {
                    Log.NoLongerValidCredentials(logger);
                }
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

    private bool TryUpdateCredentials(AltinnValkeyCacheCredentials credentials)
    {
        if (string.IsNullOrWhiteSpace(credentials.Username) || string.IsNullOrWhiteSpace(credentials.Password))
        {
            return false;
        }

        // RedisCache retains its options and multiplexer. Update the shared connection options so
        // subsequent handshakes use the new credentials, including after a failed reconnect.
        _connectionOptions.User = credentials.Username;
        _connectionOptions.Password = credentials.Password;
        return true;
    }

    private static partial class Log
    {
        [LoggerMessage(
            EventId = 1,
            Level = LogLevel.Critical,
            Message = "No longer valid credentials for Redis cache.")]
        public static partial void NoLongerValidCredentials(ILogger logger);
    }
}
