using Microsoft.Extensions.Options;

namespace Altinn.Authorization.ServiceDefaults.Cache;

/// <summary>
/// Startup cache settings, bound from <c>Altinn:Cache</c>.
/// </summary>
public sealed class AltinnCacheStartupSettings
{
    private bool _isReadOnly;

    /// <summary>
    /// Gets or sets the connection settings for the distributed Valkey cache tier.
    /// </summary>
    [ValidateObjectMembers]
    public AltinnValkeyCacheStartupSettings Valkey
    {
        get => field;
        set
        {
            if (_isReadOnly)
            {
                throw new InvalidOperationException("Cache startup settings are read-only.");
            }

            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    } = new();

    /// <summary>
    /// Makes these settings and their nested Valkey settings read-only. Repeated calls have no effect.
    /// </summary>
    internal void MakeReadOnly()
    {
        Valkey.MakeReadOnly();
        _isReadOnly = true;
    }
}
