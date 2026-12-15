using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using CommunityToolkit.Diagnostics;

namespace Altinn.Authorization.ServiceDefaults.Cache;

/// <summary>
/// Initializes connection options and credential reload handling before requests can resolve the cache.
/// </summary>
internal sealed class ValkeyCacheStartupInitializer(IOptions<RedisCacheOptions> options)
    : IHostedService
{
    /// <inheritdoc/>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        // This validates initial credentials and starts retaining complete updates. It creates
        // neither the Redis cache nor a connection to the server.
        var value = options.Value;
        Guard.IsNotNull(value);

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task StopAsync(CancellationToken cancellationToken)
        => Task.CompletedTask;
}
