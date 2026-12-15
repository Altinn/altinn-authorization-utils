using Altinn.Authorization.ServiceDefaults.Cache;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Altinn.Authorization.ServiceDefaults.Tests;

public class AltinnCacheSettingsTests
{
    [Fact]
    public void Unconfigured_UsesDefaultsWithoutRequiringValkeyCredentials()
    {
        using var provider = CreateProvider([]);

        var settings = provider.GetRequiredService<AltinnCacheStartupSettings>();

        settings.Valkey.Enabled.ShouldBeFalse();
        settings.Valkey.KeyNamespaceVersion.ShouldBe((ushort)1);
        settings.Valkey.Host.ShouldBeNull();
        var credentials = provider.GetRequiredService<IOptions<AltinnValkeyCacheCredentials>>().Value;
        credentials.Username.ShouldBeNull();
        credentials.Password.ShouldBeNull();
        var policy = provider.GetRequiredService<IOptions<AltinnCacheSettings>>().Value;
        policy.MaximumPayloadBytes.ShouldBe(1024 * 1024);
        policy.DefaultDistributedCacheExpiration.ShouldBe(TimeSpan.FromMinutes(5));
        policy.DefaultLocalCacheExpiration.ShouldBe(TimeSpan.FromMinutes(5));
        policy.DefaultLocalCacheExpirationWithDistributedCache.ShouldBe(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void Configured_BindsAndValidatesNestedSettings()
    {
        using var provider = CreateProvider(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = "true",
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
            ["Altinn:Cache:Valkey:Username"] = "app",
            ["Altinn:Cache:Valkey:Password"] = "password",
            ["Altinn:Cache:Valkey:KeyNamespaceVersion"] = "65535",
            ["Altinn:Cache:MaximumPayloadBytes"] = "2048",
            ["Altinn:Cache:DefaultDistributedCacheExpiration"] = "00:10:00",
            ["Altinn:Cache:DefaultLocalCacheExpiration"] = "00:00:15",
            ["Altinn:Cache:DefaultLocalCacheExpirationWithDistributedCache"] = "00:00:20",
        });

        var settings = provider.GetRequiredService<AltinnCacheStartupSettings>();

        settings.Valkey.Enabled.ShouldBeTrue();
        settings.Valkey.KeyNamespaceVersion.ShouldBe(ushort.MaxValue);
        settings.Valkey.Host.ShouldBe("valkey:6379");
        var credentials = provider.GetRequiredService<IOptions<AltinnValkeyCacheCredentials>>().Value;
        credentials.Username.ShouldBe("app");
        credentials.Password.ShouldBe("password");
        var policy = provider.GetRequiredService<IOptions<AltinnCacheSettings>>().Value;
        policy.MaximumPayloadBytes.ShouldBe(2048);
        policy.DefaultDistributedCacheExpiration.ShouldBe(TimeSpan.FromMinutes(10));
        policy.DefaultLocalCacheExpiration.ShouldBe(TimeSpan.FromSeconds(15));
        policy.DefaultLocalCacheExpirationWithDistributedCache.ShouldBe(TimeSpan.FromSeconds(20));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t")]
    public async Task Disabled_HostStartsWithInvalidConnectionSettings(string? value)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [AltinnPreStartLogger.DisableConfigKey] = "true",
            ["Altinn:Cache:Valkey:Enabled"] = "false",
            ["Altinn:Cache:Valkey:Host"] = value,
            ["Altinn:Cache:Valkey:Username"] = value,
            ["Altinn:Cache:Valkey:Password"] = value,
        });
        builder.AddAltinnCache("settings-test");
        using var host = builder.Build();
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(nameof(AltinnValkeyCacheStartupSettings.Host), null)]
    [InlineData(nameof(AltinnValkeyCacheStartupSettings.Host), "")]
    [InlineData(nameof(AltinnValkeyCacheStartupSettings.Host), " \t")]
    [InlineData(nameof(AltinnValkeyCacheCredentials.Username), null)]
    [InlineData(nameof(AltinnValkeyCacheCredentials.Username), "")]
    [InlineData(nameof(AltinnValkeyCacheCredentials.Username), " \t")]
    [InlineData(nameof(AltinnValkeyCacheCredentials.Password), null)]
    [InlineData(nameof(AltinnValkeyCacheCredentials.Password), "")]
    [InlineData(nameof(AltinnValkeyCacheCredentials.Password), " \t")]
    public void Enabled_RejectsMissingCredential(string member, string? value)
    {
        var configuration = new Dictionary<string, string?>
        {
            ["Altinn:Cache:Valkey:Enabled"] = "true",
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
            ["Altinn:Cache:Valkey:Username"] = "app",
            ["Altinn:Cache:Valkey:Password"] = "password",
        };
        configuration[$"Altinn:Cache:Valkey:{member}"] = value;
        var exception = Should.Throw<OptionsValidationException>(() =>
        {
            using var provider = CreateProvider(configuration);
            provider.GetRequiredService<IOptions<RedisCacheOptions>>().Value.ShouldNotBeNull();
        });

        var failure = exception.Failures.ShouldHaveSingleItem();
        if (member == nameof(AltinnValkeyCacheStartupSettings.Host))
        {
            failure.ShouldContain($"{nameof(AltinnCacheStartupSettings)}.Valkey");
        }
        failure.ShouldContain($"{member} is required when Valkey is enabled");
    }

    [Fact]
    public void EnabledWithoutCredentials_ReportsBothMissingCredentials()
    {
        using var provider = CreateProvider(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = "true",
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
        });

        var exception = Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IOptions<RedisCacheOptions>>().Value);

        exception.Failures.Count().ShouldBe(2);
        exception.Failures.ShouldContain(f => f.Contains("Username is required"));
        exception.Failures.ShouldContain(f => f.Contains("Password is required"));
    }

    [Theory]
    [InlineData(nameof(AltinnCacheSettings.DefaultDistributedCacheExpiration), "-00:00:01")]
    [InlineData(nameof(AltinnCacheSettings.DefaultDistributedCacheExpiration), "00:00:00")]
    [InlineData(nameof(AltinnCacheSettings.DefaultDistributedCacheExpiration), "00:00:59.9999999")]
    [InlineData(nameof(AltinnCacheSettings.DefaultLocalCacheExpiration), "-00:00:01")]
    [InlineData(nameof(AltinnCacheSettings.DefaultLocalCacheExpiration), "00:00:00")]
    [InlineData(nameof(AltinnCacheSettings.DefaultLocalCacheExpiration), "00:00:09.9999999")]
    [InlineData(nameof(AltinnCacheSettings.DefaultLocalCacheExpirationWithDistributedCache), "-00:00:01")]
    [InlineData(nameof(AltinnCacheSettings.DefaultLocalCacheExpirationWithDistributedCache), "00:00:00")]
    [InlineData(nameof(AltinnCacheSettings.DefaultLocalCacheExpirationWithDistributedCache), "00:00:09.9999999")]
    public void ExpirationBelowMinimum_IsRejected(string member, string value)
    {
        using var provider = CreateProvider(new()
        {
            [$"Altinn:Cache:{member}"] = value,
        });

        var exception = Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IOptions<AltinnCacheSettings>>().Value);

        exception.Failures.ShouldHaveSingleItem().ShouldContain(member);
    }

    [Theory]
    [InlineData("00:01:00", "00:00:10")]
    [InlineData("00:01:00.0000001", "00:00:10.0000001")]
    public void ExpirationsAtOrAboveMinimum_AreAccepted(string distributed, string local)
    {
        using var provider = CreateProvider(new()
        {
            ["Altinn:Cache:DefaultDistributedCacheExpiration"] = distributed,
            ["Altinn:Cache:DefaultLocalCacheExpiration"] = local,
            ["Altinn:Cache:DefaultLocalCacheExpirationWithDistributedCache"] = local,
        });

        var settings = provider.GetRequiredService<IOptions<AltinnCacheSettings>>().Value;

        settings.DefaultDistributedCacheExpiration.ShouldBe(TimeSpan.Parse(distributed));
        settings.DefaultLocalCacheExpiration.ShouldBe(TimeSpan.Parse(local));
        settings.DefaultLocalCacheExpirationWithDistributedCache.ShouldBe(TimeSpan.Parse(local));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ZeroKeyVersion_IsRejectedOnlyWhenEnabled(bool enabled)
    {
        var configuration = new Dictionary<string, string?>
        {
            ["Altinn:Cache:Valkey:Enabled"] = enabled.ToString(),
            ["Altinn:Cache:Valkey:Host"] = "valkey:6379",
            ["Altinn:Cache:Valkey:Username"] = "app",
            ["Altinn:Cache:Valkey:Password"] = "password",
            ["Altinn:Cache:Valkey:KeyNamespaceVersion"] = "0",
        };

        if (enabled)
        {
            var exception = Should.Throw<OptionsValidationException>(() =>
            {
                using var provider = CreateProvider(configuration);
            });
            exception.Failures.ShouldHaveSingleItem().ShouldContain(nameof(AltinnValkeyCacheStartupSettings.KeyNamespaceVersion));
        }
        else
        {
            using var provider = CreateProvider(configuration);
            provider.GetRequiredService<AltinnCacheStartupSettings>().Valkey.KeyNamespaceVersion.ShouldBe((ushort)0);
        }
    }

    [Theory]
    [InlineData(false, 300, 300)]
    [InlineData(true, 300, 30)]
    public void HybridCache_DefaultExpirationsDependOnDistributedTier(bool enabled, int expirationSeconds, int localSeconds)
    {
        using var provider = CreateHybridCacheProvider(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = enabled.ToString(),
        });

        var options = provider.GetRequiredService<IOptions<HybridCacheOptions>>().Value.DefaultEntryOptions.ShouldNotBeNull();

        options.Expiration.ShouldBe(TimeSpan.FromSeconds(expirationSeconds));
        options.LocalCacheExpiration.ShouldBe(TimeSpan.FromSeconds(localSeconds));
    }

    [Theory]
    [InlineData(false, 600, 600)]
    [InlineData(true, 120, 15)]
    public void HybridCache_CustomExpirationsDependOnDistributedTier(bool enabled, int expirationSeconds, int localSeconds)
    {
        using var provider = CreateHybridCacheProvider(new()
        {
            ["Altinn:Cache:Valkey:Enabled"] = enabled.ToString(),
            ["Altinn:Cache:DefaultDistributedCacheExpiration"] = "00:02:00",
            ["Altinn:Cache:DefaultLocalCacheExpiration"] = "00:10:00",
            ["Altinn:Cache:DefaultLocalCacheExpirationWithDistributedCache"] = "00:00:15",
        });

        var options = provider.GetRequiredService<IOptions<HybridCacheOptions>>().Value.DefaultEntryOptions.ShouldNotBeNull();

        options.Expiration.ShouldBe(TimeSpan.FromSeconds(expirationSeconds));
        options.LocalCacheExpiration.ShouldBe(TimeSpan.FromSeconds(localSeconds));
    }

    private static ServiceProvider CreateHybridCacheProvider(Dictionary<string, string?> values)
    {
        values["Altinn:Cache:Valkey:Host"] = "valkey:6379";
        values["Altinn:Cache:Valkey:Username"] = "app";
        values["Altinn:Cache:Valkey:Password"] = "password";
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(values);
        builder.AddAltinnCache("settings-test");

        return builder.Services.BuildServiceProvider();
    }

    private static ServiceProvider CreateProvider(Dictionary<string, string?> values)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        values[AltinnPreStartLogger.DisableConfigKey] = "true";
        builder.Configuration.AddInMemoryCollection(values);
        builder.AddAltinnCache("settings-test");

        return builder.Services.BuildServiceProvider();
    }
}
