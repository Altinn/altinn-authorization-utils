using Altinn.Authorization.ServiceDefaults.Cache;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Altinn.Authorization.ServiceDefaults.Tests;

public class AltinnCacheRegistrationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RepeatedRegistration_Throws(bool useDescriptorOverload)
    {
        var builder = CreateBuilder();
        builder.Services.AddSingleton(new AltinnServiceDescriptor("test", AltinnEnvironment.Create("TEST"), flags: default));
        builder.AddAltinnCache("test");

        Should.Throw<InvalidOperationException>(() =>
        {
            if (useDescriptorOverload)
            {
                builder.AddAltinnCache();
            }
            else
            {
                builder.AddAltinnCache("test");
            }
        });
    }

    [Fact]
    public async Task Unconfigured_UsesLocalCache()
    {
        var builder = CreateBuilder();
        builder.AddAltinnCache("test");
        using var host = builder.Build();
        await host.StartAsync(TestContext.Current.CancellationToken);

        host.Services.GetService<IDistributedCache>().ShouldBeNull();
        var cache = host.Services.GetRequiredService<HybridCache>();
        await cache.SetAsync("key", "value", cancellationToken: TestContext.Current.CancellationToken);
        var value = await cache.GetOrCreateAsync("key", _ => ValueTask.FromResult("fresh"), cancellationToken: TestContext.Current.CancellationToken);
        value.ShouldBe("value");

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public void StartupCallbackAndPolicyOptions_OverrideConfigurationIndependently()
    {
        var builder = CreateBuilder(new()
        {
            ["Altinn:Cache:MaximumPayloadBytes"] = "1024",
            ["Altinn:Cache:Valkey:Enabled"] = "false",
            ["Altinn:Cache:Valkey:Host"] = "old-host:6379",
        });
        builder.AddAltinnCache("callback", settings =>
        {
            settings.Valkey.Enabled = true;
            settings.Valkey.Host = "valkey:6380";
            settings.Valkey.KeyNamespaceVersion = 12;
        });
        builder.Services.Configure<AltinnValkeyCacheCredentials>(credentials =>
        {
            credentials.Username = "app";
            credentials.Password = "password";
        });
        builder.Services.Configure<AltinnCacheSettings>(settings =>
        {
            settings.MaximumPayloadBytes = 4096;
            settings.DefaultDistributedCacheExpiration = TimeSpan.FromMinutes(10);
            settings.DefaultLocalCacheExpirationWithDistributedCache = TimeSpan.FromSeconds(45);
        });
        using var host = builder.Build();

        var hybrid = host.Services.GetRequiredService<IOptions<HybridCacheOptions>>().Value;
        hybrid.MaximumPayloadBytes.ShouldBe(4096);
        hybrid.DefaultEntryOptions.ShouldNotBeNull();
        hybrid.DefaultEntryOptions.Expiration.ShouldBe(TimeSpan.FromMinutes(10));
        hybrid.DefaultEntryOptions.LocalCacheExpiration.ShouldBe(TimeSpan.FromSeconds(45));
        host.Services.GetRequiredService<IDistributedCache>().ShouldBeAssignableTo<RedisCache>();
        var redis = host.Services.GetRequiredService<IOptions<RedisCacheOptions>>().Value;
        redis.InstanceName.ShouldBe("callback:12:");
        var connection = redis.ConfigurationOptions.ShouldNotBeNull();
        connection.EndPoints.ShouldHaveSingleItem().ShouldBe(new System.Net.DnsEndPoint("valkey", 6380));
        connection.User.ShouldBe("app");
        connection.Password.ShouldBe("password");
        connection.ConnectTimeout.ShouldBe(200);
        connection.SyncTimeout.ShouldBe(200);
        connection.AsyncTimeout.ShouldBe(200);
        connection.AbortOnConnectFail.ShouldBeFalse();
        connection.Ssl.ShouldBeFalse();
        connection.BacklogPolicy.ShouldBeSameAs(BacklogPolicy.FailFast);

        builder.Configuration["Altinn:Cache:MaximumPayloadBytes"] = "8192";
        builder.Configuration["Altinn:Cache:DefaultDistributedCacheExpiration"] = "00:20:00";
        ((IConfigurationRoot)builder.Configuration).Reload();
        var reloaded = host.Services.GetRequiredService<IOptionsMonitor<HybridCacheOptions>>().CurrentValue;
        reloaded.MaximumPayloadBytes.ShouldBe(4096);
        reloaded.DefaultEntryOptions.ShouldNotBeNull().Expiration.ShouldBe(TimeSpan.FromMinutes(10));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExceptionDetails_RespectBuildAndOptOut(bool disableExceptionDetails)
    {
        var builder = CreateBuilder(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = "true",
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
            ["Altinn:Cache:Valkey:Username"] = "app",
            ["Altinn:Cache:Valkey:Password"] = "password",
            ["Altinn:Cache:Valkey:DisableExceptionDetails"] = disableExceptionDetails.ToString(),
        });
        builder.AddAltinnCache("test");
        using var host = builder.Build();
        var connection = host.Services.GetRequiredService<IOptions<RedisCacheOptions>>().Value.ConfigurationOptions.ShouldNotBeNull();
#if DEBUG
        connection.IncludeDetailInExceptions.ShouldBe(!disableExceptionDetails);
#else
        connection.IncludeDetailInExceptions.ShouldBeFalse();
#endif
    }

    [Fact]
    public void Callback_CanDisableConfiguredValkey()
    {
        var builder = CreateBuilder(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = "true",
        });
        builder.AddAltinnCache("test", settings => settings.Valkey.Enabled = false);
        using var host = builder.Build();

        host.Services.GetRequiredService<AltinnCacheStartupSettings>().Valkey.Enabled.ShouldBeFalse();
        host.Services.GetService<IDistributedCache>().ShouldBeNull();
        host.Services.GetRequiredService<IOptions<HybridCacheOptions>>().Value.DefaultEntryOptions
            .ShouldNotBeNull().LocalCacheExpiration.ShouldBe(TimeSpan.FromMinutes(5));
    }

    [Theory]
    [InlineData("Altinn:Cache:DefaultDistributedCacheExpiration", "00:00:59")]
    [InlineData("Altinn:Cache:DefaultLocalCacheExpiration", "00:00:09")]
    [InlineData("Altinn:Cache:DefaultLocalCacheExpirationWithDistributedCache", "00:00:09")]
    public async Task InvalidConfiguration_FailsAtHostStartup(string key, string value)
    {
        var builder = CreateBuilder(new() { [key] = value });
        builder.AddAltinnCache("test");
        using var host = builder.Build();

        await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InvalidPolicyOverride_FailsAtHostStartup()
    {
        var builder = CreateBuilder();
        builder.AddAltinnCache("test");
        builder.Services.Configure<AltinnCacheSettings>(settings => settings.DefaultLocalCacheExpiration = TimeSpan.Zero);
        using var host = builder.Build();

        await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("Username", null)]
    [InlineData("Password", " \t")]
    public async Task InvalidCredentials_FailAtHostStartup(string member, string? value)
    {
        var builder = CreateBuilder(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = "true",
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
            ["Altinn:Cache:Valkey:Username"] = "app",
            ["Altinn:Cache:Valkey:Password"] = "password",
            [$"Altinn:Cache:Valkey:{member}"] = value,
        });
        builder.AddAltinnCache("test");
        using var host = builder.Build();

        var exception = await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
        exception.OptionsType.ShouldBe(typeof(AltinnValkeyCacheCredentials));
        exception.Failures.ShouldHaveSingleItem().ShouldContain($"{member} is required");
    }

    [Fact]
    public void DescriptorOverload_UsesRegisteredServiceName()
    {
        var builder = CreateBuilder(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = "true",
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
            ["Altinn:Cache:Valkey:Username"] = "app",
            ["Altinn:Cache:Valkey:Password"] = "password",
        });
        builder.Services.AddSingleton(new AltinnServiceDescriptor("descriptor-service", AltinnEnvironment.Create("TEST"), flags: default));
        builder.AddAltinnCache();
        using var host = builder.Build();

        host.Services.GetRequiredService<IOptions<RedisCacheOptions>>().Value.InstanceName.ShouldBe("descriptor-service:1:");
    }

    [Fact]
    public void DescriptorOverload_RequiresRegisteredServiceDescriptor()
    {
        var builder = CreateBuilder();

        Should.Throw<InvalidOperationException>(() => builder.AddAltinnCache());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConfigurationReload_UpdatesHybridCacheOptions(bool distributed)
    {
        var builder = CreateBuilder(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = distributed.ToString(),
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
            ["Altinn:Cache:Valkey:Username"] = "app",
            ["Altinn:Cache:Valkey:Password"] = "password",
        });
        builder.AddAltinnCache("test");
        using var host = builder.Build();
        var monitor = host.Services.GetRequiredService<IOptionsMonitor<HybridCacheOptions>>();
        string[] names = [Microsoft.Extensions.Options.Options.DefaultName, "named-cache"];
        foreach (var name in names)
        {
            monitor.Get(name).MaximumPayloadBytes.ShouldBe(1024 * 1024);
        }

        // Reloads invalidate every cached name and also apply to names first resolved afterwards.
        for (var revision = 1; revision <= 2; revision++)
        {
            builder.Configuration["Altinn:Cache:MaximumPayloadBytes"] = (revision * 2048).ToString();
            builder.Configuration["Altinn:Cache:DefaultLocalCacheExpiration"] = TimeSpan.FromMinutes(revision + 5).ToString();
            builder.Configuration["Altinn:Cache:DefaultLocalCacheExpirationWithDistributedCache"] = TimeSpan.FromSeconds(revision + 30).ToString();
            builder.Configuration["Altinn:Cache:DefaultDistributedCacheExpiration"] = TimeSpan.FromMinutes(revision + 10).ToString();
            builder.Configuration["Altinn:Cache:Valkey:Enabled"] = (!distributed).ToString();
            builder.Configuration["Altinn:Cache:Valkey:Host"] = "";
            builder.Configuration["Altinn:Cache:Valkey:Password"] = "";
            ((IConfigurationRoot)builder.Configuration).Reload();

            foreach (var name in names.Append($"new-cache-{revision}"))
            {
                var options = monitor.Get(name);
                options.MaximumPayloadBytes.ShouldBe(revision * 2048);
                var entry = options.DefaultEntryOptions.ShouldNotBeNull();
                entry.Expiration.ShouldBe(TimeSpan.FromMinutes(revision + (distributed ? 10 : 5)));
                entry.LocalCacheExpiration.ShouldBe(distributed
                    ? TimeSpan.FromSeconds(revision + 30)
                    : TimeSpan.FromMinutes(revision + 5));
            }
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("named-cache")]
    public void ConfigurationReload_UpdatesCredentials_ButRetainsStartupHost(string name)
    {
        var builder = CreateBuilder(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = "true",
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
            ["Altinn:Cache:Valkey:Username"] = "app",
            ["Altinn:Cache:Valkey:Password"] = "original-password",
        });
        builder.AddAltinnCache("test");
        using var host = builder.Build();
        var monitor = host.Services.GetRequiredService<IOptionsMonitor<RedisCacheOptions>>();
        var original = monitor.Get(name);
        original.ConfigurationOptions.ShouldNotBeNull().Password.ShouldBe("original-password");
        var previous = original;

        foreach (var password in new[] { "rotated-password", "rotated-again" })
        {
            builder.Configuration["Altinn:Cache:Valkey:Password"] = password;
            builder.Configuration["Altinn:Cache:Valkey:Username"] = $"app-{password}";
            builder.Configuration["Altinn:Cache:Valkey:Host"] = $"valkey-{password}:6380";
            ((IConfigurationRoot)builder.Configuration).Reload();

            var updated = monitor.Get(name);
            updated.ShouldNotBeSameAs(previous);
            original.ConfigurationOptions.Password.ShouldBe(password);
            original.ConfigurationOptions.User.ShouldBe($"app-{password}");
            original.ConfigurationOptions.EndPoints.ShouldHaveSingleItem().ShouldBe(new System.Net.DnsEndPoint("valkey", 6379));
            var connection = updated.ConfigurationOptions.ShouldNotBeNull();
            connection.Password.ShouldBe(password);
            connection.User.ShouldBe($"app-{password}");
            connection.EndPoints.ShouldHaveSingleItem().ShouldBe(new System.Net.DnsEndPoint("valkey", 6379));
            previous = updated;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConfigurationReload_RetainsRegistrationModeAndMissingConnectionSettings(bool enabled)
    {
        var builder = CreateBuilder(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = enabled.ToString(),
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
            ["Altinn:Cache:Valkey:Username"] = "app",
            ["Altinn:Cache:Valkey:Password"] = "password",
        });
        builder.AddAltinnCache("test");
        using var host = builder.Build();
        host.Services.GetRequiredService<HybridCache>();
        var startupSettings = host.Services.GetRequiredService<AltinnCacheStartupSettings>();

        // Keep the latest valid credentials, including across repeated incomplete reloads.
        builder.Configuration["Altinn:Cache:Valkey:Password"] = "rotated";
        ((IConfigurationRoot)builder.Configuration).Reload();
        for (var i = 0; i < 2; i++)
        {
            builder.Configuration["Altinn:Cache:Valkey:Enabled"] = (!enabled).ToString();
            builder.Configuration["Altinn:Cache:Valkey:KeyNamespaceVersion"] = "0";
            builder.Configuration["Altinn:Cache:Valkey:Host"] = "";
            builder.Configuration["Altinn:Cache:Valkey:Username"] = "";
            builder.Configuration["Altinn:Cache:Valkey:Password"] = "";
            ((IConfigurationRoot)builder.Configuration).Reload();

            var settings = startupSettings.Valkey;
            settings.Enabled.ShouldBe(enabled);
            settings.KeyNamespaceVersion.ShouldBe((ushort)1);
            settings.Host.ShouldBe("valkey:6379");
            if (enabled)
            {
                var connection = host.Services.GetRequiredService<IOptionsMonitor<RedisCacheOptions>>().CurrentValue.ConfigurationOptions.ShouldNotBeNull();
                connection.Password.ShouldBe("rotated");
            }
        }
    }

    [Fact]
    public void CredentialReload_AppliesCredentialOptions_WithoutRepeatingStartupCallback()
    {
        var builder = CreateBuilder(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = "true",
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
            ["Altinn:Cache:Valkey:Username"] = "app",
            ["Altinn:Cache:Valkey:Password"] = "password",
        });
        var startupCalls = 0;
        builder.AddAltinnCache("test", _ => startupCalls++);
        builder.Services.Configure<AltinnValkeyCacheCredentials>(credentials => credentials.Password += "-override");
        using var host = builder.Build();
        var connection = host.Services.GetRequiredService<IOptions<RedisCacheOptions>>().Value.ConfigurationOptions.ShouldNotBeNull();
        connection.Password.ShouldBe("password-override");
        startupCalls.ShouldBe(1);

        builder.Configuration["Altinn:Cache:Valkey:Password"] = "rotated";
        ((IConfigurationRoot)builder.Configuration).Reload();
        connection.Password.ShouldBe("rotated-override");
        startupCalls.ShouldBe(1);
    }

    [Theory]
    [InlineData("Username")]
    [InlineData("Password")]
    public async Task CredentialReload_BeforeFirstCacheUse_RetainsStartupCredentials(string member)
    {
        var builder = CreateBuilder(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = "true",
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
            ["Altinn:Cache:Valkey:Username"] = "app",
            ["Altinn:Cache:Valkey:Password"] = "password",
        });
        builder.AddAltinnCache("test");
        using var host = builder.Build();
        await host.StartAsync(TestContext.Current.CancellationToken);

        builder.Configuration[$"Altinn:Cache:Valkey:{member}"] = "";
        ((IConfigurationRoot)builder.Configuration).Reload();

        // Resolve the actual cache only after the incomplete reload. Starting the host must
        // establish the last complete credentials, even when no cache entry has been used yet.
        host.Services.GetRequiredService<HybridCache>();
        var connection = host.Services.GetRequiredService<IOptions<RedisCacheOptions>>().Value.ConfigurationOptions.ShouldNotBeNull();
        connection.User.ShouldBe("app");
        connection.Password.ShouldBe("password");

        builder.Configuration["Altinn:Cache:Valkey:Username"] = "new-user";
        builder.Configuration["Altinn:Cache:Valkey:Password"] = "new-password";
        ((IConfigurationRoot)builder.Configuration).Reload();
        connection.User.ShouldBe("new-user");
        connection.Password.ShouldBe("new-password");

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("Username", null)]
    [InlineData("Username", "")]
    [InlineData("Username", " \t")]
    [InlineData("Password", null)]
    [InlineData("Password", "")]
    [InlineData("Password", " \t")]
    public void CredentialReload_RejectsIncompletePair_AndRecovers(string missingMember, string? value)
    {
        var builder = CreateBuilder(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = "true",
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
            ["Altinn:Cache:Valkey:Username"] = "app",
            ["Altinn:Cache:Valkey:Password"] = "password",
        });
        builder.AddAltinnCache("test");
        using var host = builder.Build();
        var connection = host.Services.GetRequiredService<IOptions<RedisCacheOptions>>().Value.ConfigurationOptions.ShouldNotBeNull();

        builder.Configuration["Altinn:Cache:Valkey:Username"] = "new-user";
        builder.Configuration["Altinn:Cache:Valkey:Password"] = "new-password";
        builder.Configuration[$"Altinn:Cache:Valkey:{missingMember}"] = value;
        ((IConfigurationRoot)builder.Configuration).Reload();
        connection.User.ShouldBe("app");
        connection.Password.ShouldBe("password");

        builder.Configuration["Altinn:Cache:Valkey:Username"] = "new-user";
        builder.Configuration["Altinn:Cache:Valkey:Password"] = "new-password";
        ((IConfigurationRoot)builder.Configuration).Reload();
        connection.User.ShouldBe("new-user");
        connection.Password.ShouldBe("new-password");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Disabled_IgnoresExistingDistributedCache(bool registerAfter)
    {
        var builder = CreateBuilder();
        var distributed = new RecordingDistributedCache();
        if (!registerAfter)
        {
            builder.Services.AddSingleton<IDistributedCache>(distributed);
        }

        builder.AddAltinnCache("test");
        if (registerAfter)
        {
            builder.Services.AddSingleton<IDistributedCache>(distributed);
        }

        using var host = builder.Build();
        host.Services.GetRequiredService<IDistributedCache>().ShouldBeSameAs(distributed);
        var cache = host.Services.GetRequiredService<HybridCache>();
        var cancellationToken = TestContext.Current.CancellationToken;
        var options = new HybridCacheEntryOptions { Flags = HybridCacheEntryFlags.None };
        (await cache.GetOrCreateAsync("key", _ => ValueTask.FromResult("local"), options, cancellationToken: cancellationToken)).ShouldBe("local");
        await cache.SetAsync("key", "updated", options, tags: ["tag"], cancellationToken: cancellationToken);
        await cache.RemoveAsync("key", cancellationToken);
        await cache.RemoveByTagAsync("tag", cancellationToken);
        distributed.Calls.ShouldBe(0);
    }

    private sealed class RecordingDistributedCache : IDistributedCache
    {
        private int _calls;

        public int Calls => Volatile.Read(ref _calls);

        public byte[]? Get(string key) => throw UnexpectedCall();

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => throw UnexpectedCall();

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => throw UnexpectedCall();

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => throw UnexpectedCall();

        public void Refresh(string key) => throw UnexpectedCall();

        public Task RefreshAsync(string key, CancellationToken token = default) => throw UnexpectedCall();

        public void Remove(string key) => throw UnexpectedCall();

        public Task RemoveAsync(string key, CancellationToken token = default) => throw UnexpectedCall();

        private InvalidOperationException UnexpectedCall()
        {
            Interlocked.Increment(ref _calls);
            return new InvalidOperationException("The unrelated distributed cache must not be used.");
        }
    }

    private static HostApplicationBuilder CreateBuilder(Dictionary<string, string?>? values = null)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [AltinnPreStartLogger.DisableConfigKey] = "true",
        });
        if (values is not null)
        {
            builder.Configuration.AddInMemoryCollection(values);
        }

        return builder;
    }
}
