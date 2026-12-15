using Altinn.Authorization.ServiceDefaults.Authorization.Scopes.PlatformAccessToken;
using Altinn.Authorization.ServiceDefaults.Authorization.Tests.Mocks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Altinn.Authorization.ServiceDefaults.Authorization.Tests;

public class PlatformAccessTokenSigningKeyCacheTests
{
    [Fact]
    public async Task SigningCertificates_IgnoreDistributedEntries_AndStayLocal()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDistributedCache, ExternalCache>();
        services.AddHybridCache();
        await using var provider = services.BuildServiceProvider();
        var cache = provider.GetRequiredService<HybridCache>();
        var settings = new PlatformAccessTokenSettings();
        var trusted = new TestPlatformAccessTokenSigningKeyProvider(settings, cache);
        var untrusted = new TestPlatformAccessTokenSigningKeyProvider();
        const string issuer = "test-issuer";
        var key = $"/{nameof(DefaultPlatformAccessTokenSigningKeyProvider)}/pub-keys/{issuer}";
        using var trustedCertificate = trusted.GetOrCreateCertificate(issuer);
        using var untrustedCertificate = untrusted.GetOrCreateCertificate(issuer);
        var cancellationToken = TestContext.Current.CancellationToken;

        // Write through a separate HybridCache to get a valid distributed payload without warming
        // the trusted provider's local tier.
        var writerServices = new ServiceCollection();
        writerServices.AddSingleton(provider.GetRequiredService<IDistributedCache>());
        writerServices.AddHybridCache();
        await using var writer = writerServices.BuildServiceProvider();
        await writer.GetRequiredService<HybridCache>().SetAsync(key, untrustedCertificate.ExportCertificatePem(), cancellationToken: cancellationToken);
        var distributed = provider.GetRequiredService<IDistributedCache>();
        (await distributed.GetAsync(key, cancellationToken)).ShouldNotBeNull();

        var keys = await trusted.GetSigningKeys(issuer, cancellationToken).ToListAsync(cancellationToken);
        keys.ShouldHaveSingleItem().ShouldBeOfType<X509SecurityKey>().Certificate.Thumbprint.ShouldBe(trustedCertificate.Thumbprint);

        await distributed.RemoveAsync(key, cancellationToken);
        // A fresh local cache must retrieve the certificates from the provider and never write L2.
        var freshServices = new ServiceCollection();
        freshServices.AddSingleton(distributed);
        freshServices.AddHybridCache();
        await using var fresh = freshServices.BuildServiceProvider();
        var freshProvider = new TestPlatformAccessTokenSigningKeyProvider(settings, fresh.GetRequiredService<HybridCache>());
        using var freshCertificate = freshProvider.GetOrCreateCertificate(issuer);
        (await freshProvider.GetSigningKeys(issuer, cancellationToken).ToListAsync(cancellationToken)).ShouldHaveSingleItem();
        (await distributed.GetAsync(key, cancellationToken)).ShouldBeNull();
        freshProvider.Delete(issuer);
        (await freshProvider.GetSigningKeys(issuer, cancellationToken).ToListAsync(cancellationToken)).ShouldHaveSingleItem();
    }

    private sealed class ExternalCache()
        : MemoryDistributedCache(Microsoft.Extensions.Options.Options.Create(new MemoryDistributedCacheOptions()));
}
