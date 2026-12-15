using Altinn.Authorization.ServiceDefaults.Cache;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Altinn.Authorization.ServiceDefaults.Tests;

public class AltinnCacheStartupSettingsTests
{
    [Fact]
    public void MakeReadOnly_ProtectsEntireObjectGraph_AndIsIdempotent()
    {
        var valkey = new AltinnValkeyCacheStartupSettings
        {
            Enabled = true,
            Host = "valkey:6379",
            KeyNamespaceVersion = 2,
            DisableExceptionDetails = true,
        };
        var settings = new AltinnCacheStartupSettings { Valkey = valkey };

        settings.MakeReadOnly();
        settings.MakeReadOnly();

        Should.Throw<InvalidOperationException>(() => settings.Valkey = new());
        Should.Throw<InvalidOperationException>(() => valkey.Enabled = false);
        Should.Throw<InvalidOperationException>(() => valkey.Host = "other:6379");
        Should.Throw<InvalidOperationException>(() => valkey.KeyNamespaceVersion = 3);
        Should.Throw<InvalidOperationException>(() => valkey.DisableExceptionDetails = false);

        settings.Valkey.ShouldBeSameAs(valkey);
        valkey.Enabled.ShouldBeTrue();
        valkey.Host.ShouldBe("valkey:6379");
        valkey.KeyNamespaceVersion.ShouldBe((ushort)2);
        valkey.DisableExceptionDetails.ShouldBeTrue();
    }

    [Fact]
    public void Registration_FreezesAndRegistersTheCallbackInstance()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        var nested = new AltinnValkeyCacheStartupSettings();
        AltinnCacheStartupSettings? captured = null;
        builder.AddAltinnCache("test", settings =>
        {
            settings.Valkey = nested;
            captured = settings;
        });
        using var host = builder.Build();

        var registered = host.Services.GetRequiredService<AltinnCacheStartupSettings>();
        registered.ShouldBeSameAs(captured);
        registered.Valkey.ShouldBeSameAs(nested);
        Should.Throw<InvalidOperationException>(() => captured!.Valkey = new());
        Should.Throw<InvalidOperationException>(() => nested.Enabled = true);
    }
}
