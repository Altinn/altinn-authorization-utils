using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using StackExchange.Redis;
using System.Diagnostics;
using Testcontainers.Redis;

namespace Altinn.Authorization.ServiceDefaults.Tests;

public class AltinnCacheTests(ITestOutputHelper output)
    : IAsyncLifetime
{
    private const string User = "app";

    private readonly RedisContainer _valkey = new RedisBuilder("valkey/valkey:9.0-alpine3.24").Build();
    private ConnectionMultiplexer _admin = null!;

    public async ValueTask InitializeAsync()
    {
        await _valkey.StartAsync();

        // Like the platform's Valkey, require authentication: the container's default user is open, and
        // StackExchange.Redis silently falls back to it when AUTH fails.
        var bootstrap = await ConnectionMultiplexer.ConnectAsync($"{_valkey.GetConnectionString()},allowAdmin=true");
        await bootstrap.GetServer(bootstrap.GetEndPoints()[0]).ExecuteAsync("ACL", "SETUSER", "admin", "on", ">admin-password", "~*", "&*", "+@all");
        await bootstrap.DisposeAsync();
        _admin = await ConnectionMultiplexer.ConnectAsync($"{_valkey.GetConnectionString()},user=admin,password=admin-password,allowAdmin=true");
        await Server.ExecuteAsync("ACL", "SETUSER", "default", "off");

        await Server.ExecuteAsync("ACL", "SETUSER", User, "on", "resetpass", ">password-1", "~*", "&*", "+@all");
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);

        await _admin.DisposeAsync();
        await _valkey.DisposeAsync();
    }

    [Fact]
    public async Task PasswordFromConfiguration_Authenticates()
    {
        await using var instance = CreateInstance();

        var distributedCache = instance.GetRequiredService<IDistributedCache>();
        await distributedCache.SetStringAsync("key", "value", TestContext.Current.CancellationToken);
        var value = await distributedCache.GetStringAsync("key", TestContext.Current.CancellationToken);

        value.ShouldBe("value");
    }

    [Fact]
    public async Task PasswordRotation_ExistingCacheReconnectsAfterConfigurationReload()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var instance = CreateInstance(out var configuration);
        var cache = instance.GetRequiredService<IDistributedCache>();
        await cache.SetStringAsync("key", "value", cancellationToken);

        foreach (var password in new[] { "password-2", "password-3" })
        {
            await Server.ExecuteAsync("ACL", "SETUSER", User, "resetpass", $">{password}");
            configuration["Altinn:Cache:Valkey:Password"] = password;
            ((IConfigurationRoot)configuration).Reload();

            // An incomplete subsequent update must not replace the working credential pair.
            configuration["Altinn:Cache:Valkey:Username"] = "";
            ((IConfigurationRoot)configuration).Reload();

            // Force a new handshake; an already authenticated connection can survive a password change.
            var killed = await Server.ExecuteAsync("CLIENT", "KILL", "USER", User);
            ((long)killed).ShouldBeGreaterThan(0);

            var stopwatch = Stopwatch.StartNew();
            while (true)
            {
                try
                {
                    (await cache.GetStringAsync("key", cancellationToken)).ShouldBe("value");
                    break;
                }
                catch (RedisConnectionException) when (stopwatch.Elapsed < TimeSpan.FromSeconds(15))
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken);
                }
            }

            configuration["Altinn:Cache:Valkey:Username"] = User;
            ((IConfigurationRoot)configuration).Reload();
        }
    }

    [Fact]
    public async Task ValueSetByOneInstance_IsReadByAnother()
    {
        await using var instanceA = CreateInstance();
        await using var instanceB = CreateInstance();

        await instanceA.GetRequiredService<HybridCache>().SetAsync("key", "value", cancellationToken: TestContext.Current.CancellationToken);
        var value = await instanceB.GetRequiredService<HybridCache>().GetOrCreateAsync("key", _ => ValueTask.FromResult("fresh"), cancellationToken: TestContext.Current.CancellationToken);

        value.ShouldBe("value");
        Server.Keys(pattern: "test:1:*").ShouldNotBeEmpty();
    }

    [Fact]
    public async Task NamespaceVersions_DoNotCollideWhenKeysStartWithDigits()
    {
        await using var instanceA = CreateInstance(keyNamespaceVersion: 1);
        await using var instanceB = CreateInstance(keyNamespaceVersion: 12);
        var cacheA = instanceA.GetRequiredService<IDistributedCache>();
        var cacheB = instanceB.GetRequiredService<IDistributedCache>();

        await cacheA.SetStringAsync("23", "version-1", TestContext.Current.CancellationToken);
        await cacheB.SetStringAsync("3", "version-12", TestContext.Current.CancellationToken);

        (await cacheA.GetStringAsync("23", TestContext.Current.CancellationToken)).ShouldBe("version-1");
        (await cacheB.GetStringAsync("3", TestContext.Current.CancellationToken)).ShouldBe("version-12");
    }

    [Fact]
    public async Task UnreachableValkey_ReadsSucceed_LogsExcludeKeys()
    {
        await using var instance = CreateInstance(disableExceptionDetails: true);
        var logs = instance.GetRequiredService<FakeLogCollector>();
        var cache = instance.GetRequiredService<HybridCache>();
        await cache.SetAsync("key", "value", cancellationToken: TestContext.Current.CancellationToken);

        await _valkey.StopAsync(TestContext.Current.CancellationToken);
        logs.Clear();

        var budget = TimeSpan.FromSeconds(3);
        const string sensitiveKey = "party:ssn:12345678901";
        for (var i = 0; i < 5; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            var value = await cache.GetOrCreateAsync($"{sensitiveKey}:{i}", _ => ValueTask.FromResult("fresh"), cancellationToken: TestContext.Current.CancellationToken);
            stopwatch.Stop();

            output.WriteLine($"miss {i}: {stopwatch.ElapsedMilliseconds} ms");
            value.ShouldBe("fresh");
            stopwatch.Elapsed.ShouldBeLessThan(budget);
        }

        var entries = logs.GetSnapshot();
        entries.ShouldNotBeEmpty();
        foreach (var entry in entries)
        {
            entry.Message.ShouldNotContain(sensitiveKey);
            entry.Exception?.ToString().ShouldNotContain(sensitiveKey);
            foreach (var item in entry.StructuredState ?? [])
            {
                item.Value?.ToString().ShouldNotContain(sensitiveKey);
            }
        }
    }

    private IServer Server
        => _admin.GetServer(_admin.GetEndPoints()[0]);

    private ServiceProvider CreateInstance(ushort keyNamespaceVersion = 1, bool disableExceptionDetails = false)
        => CreateInstance(out _, keyNamespaceVersion, disableExceptionDetails);

    private ServiceProvider CreateInstance(out ConfigurationManager configuration, ushort keyNamespaceVersion = 1, bool disableExceptionDetails = false)
    {
        var builder = Host.CreateApplicationBuilder();
        configuration = builder.Configuration;
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Altinn:Cache:Valkey:Enabled"] = "true",
            ["Altinn:Cache:Valkey:Host"] = _valkey.GetConnectionString(),
            ["Altinn:Cache:Valkey:Username"] = User,
            ["Altinn:Cache:Valkey:Password"] = "password-1",
            ["Altinn:Cache:Valkey:DisableExceptionDetails"] = disableExceptionDetails.ToString(),
            ["Altinn:Cache:Valkey:KeyNamespaceVersion"] = keyNamespaceVersion.ToString(),
            [AltinnPreStartLogger.DisableConfigKey] = "true",
        }.Where(setting => setting.Value is not null));
        builder.AddAltinnCache("test");
        builder.Logging.AddFakeLogging();

        return builder.Services.BuildServiceProvider();
    }
}
