using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Diagnostics;
using StackExchange.Redis;

namespace Altinn.Authorization.ServiceDefaults.Cache;

/// <summary>
/// Startup connection settings for the distributed Valkey cache tier, bound from <c>Altinn:Cache:Valkey</c>.
/// </summary>
public sealed class AltinnValkeyCacheStartupSettings
    : IValidatableObject
{
    private const int TimeoutMilliseconds = 200;
    private bool _isReadOnly;

    /// <summary>
    /// Gets or sets whether the distributed Valkey cache tier is enabled. Defaults to false.
    /// </summary>
    public bool Enabled
    {
        get => field;
        set
        {
            ThrowIfReadOnly();
            field = value;
        }
    }

    /// <summary>
    /// Gets or sets the version included in the cache key prefix. Bump it when the shape of a cached type changes.
    /// Must be at least one when Valkey is enabled. Defaults to one.
    /// </summary>
    public ushort KeyNamespaceVersion
    {
        get => field;
        set
        {
            ThrowIfReadOnly();
            field = value;
        }
    } = 1;

    /// <summary>
    /// Gets or sets the Valkey host, optionally with port (<c>host:6379</c>).
    /// </summary>
    public string? Host
    {
        get => field;
        set
        {
            ThrowIfReadOnly();
            field = value;
        }
    }

    /// <summary>
    /// Gets or sets whether Redis exception details are disabled in Debug builds. Defaults to false.
    /// Details are always disabled in Release builds.
    /// </summary>
    public bool DisableExceptionDetails
    {
        get => field;
        set
        {
            ThrowIfReadOnly();
            field = value;
        }
    }

    /// <summary>
    /// Makes these settings read-only. Repeated calls have no effect.
    /// </summary>
    internal void MakeReadOnly()
        => _isReadOnly = true;

    private void ThrowIfReadOnly()
    {
        if (_isReadOnly)
        {
            throw new InvalidOperationException("Valkey startup settings are read-only.");
        }
    }

    /// <summary>
    /// Configures connection options with no TLS (the mesh encrypts), 200 ms timeouts, no abort when the first connect
    /// fails, and fail-fast behavior while disconnected.
    /// </summary>
    internal void ConfigureConfigurationOptions(ConfigurationOptions options)
    {
        if (!Enabled)
        {
            ThrowHelper.ThrowInvalidOperationException("Valkey is not enabled");
        }

        options.AbortOnConnectFail = false;
        options.ConnectTimeout = TimeoutMilliseconds;
        options.SyncTimeout = TimeoutMilliseconds;
        options.AsyncTimeout = TimeoutMilliseconds;
        options.Ssl = false;
        options.BacklogPolicy = BacklogPolicy.FailFast;
        options.EndPoints.Clear();
        options.EndPoints.Add(Host!);

#if !DEBUG
        options.IncludeDetailInExceptions = false;
#else
        options.IncludeDetailInExceptions = !DisableExceptionDetails;
#endif
    }

    /// <inheritdoc/>
    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (!Enabled)
        {
            yield break;
        }

        if (string.IsNullOrWhiteSpace(Host))
        {
            yield return new ValidationResult("Host is required when Valkey is enabled", [nameof(Host)]);
        }

        if (KeyNamespaceVersion == 0)
        {
            yield return new ValidationResult("Key version must be at least one when Valkey is enabled", [nameof(KeyNamespaceVersion)]);
        }
    }
}
