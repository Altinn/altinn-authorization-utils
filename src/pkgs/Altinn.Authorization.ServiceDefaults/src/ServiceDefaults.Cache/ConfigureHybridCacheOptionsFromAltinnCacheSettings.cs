using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

namespace Altinn.Authorization.ServiceDefaults.Cache;

/// <summary>
/// Configures <see cref="HybridCacheOptions"/> from reloadable <see cref="AltinnCacheSettings"/> and the startup cache mode.
/// </summary>
internal sealed class ConfigureHybridCacheOptionsFromAltinnCacheSettings
    : IConfigureNamedOptions<HybridCacheOptions>
    , IDisposable
{
    private readonly IOptionsMonitor<AltinnCacheSettings> _settings;
    private readonly bool _hasDistributedCache;
    private readonly IDisposable? _subscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigureHybridCacheOptionsFromAltinnCacheSettings"/> class.
    /// </summary>
    public ConfigureHybridCacheOptionsFromAltinnCacheSettings(
        AltinnCacheStartupSettings startupSettings,
        IOptionsMonitor<AltinnCacheSettings> settings,
        IOptionsMonitorCache<HybridCacheOptions> cache)
    {
        _settings = settings;
        _hasDistributedCache = startupSettings.Valkey.Enabled;
        _subscription = settings.OnChange((_, name) =>
        {
            if (string.Equals(name, Microsoft.Extensions.Options.Options.DefaultName, StringComparison.Ordinal))
            {
                cache.Clear();
            }
        });
    }

    /// <inheritdoc/>
    public void Dispose()
        => _subscription?.Dispose();

    /// <inheritdoc/>
    public void Configure(HybridCacheOptions options)
        => Configure(Microsoft.Extensions.Options.Options.DefaultName, options);

    /// <inheritdoc/>
    public void Configure(string? name, HybridCacheOptions options)
    {
        var settings = _settings.CurrentValue;
        var localExpiration = _hasDistributedCache
            ? settings.DefaultLocalCacheExpirationWithDistributedCache
            : settings.DefaultLocalCacheExpiration;
        options.MaximumPayloadBytes = settings.MaximumPayloadBytes;
        options.DefaultEntryOptions = new HybridCacheEntryOptions
        {
            Expiration = _hasDistributedCache
                ? settings.DefaultDistributedCacheExpiration
                : localExpiration,
            LocalCacheExpiration = localExpiration,
            Flags = options.DefaultEntryOptions?.Flags,
        };
    }
}
