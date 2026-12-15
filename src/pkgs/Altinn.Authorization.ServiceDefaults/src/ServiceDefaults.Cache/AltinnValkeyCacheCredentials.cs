using Microsoft.Extensions.Options;

namespace Altinn.Authorization.ServiceDefaults.Cache;

/// <summary>
/// Reloadable credentials for the Valkey server selected at startup.
/// </summary>
public sealed class AltinnValkeyCacheCredentials
{
    /// <summary>
    /// Gets or sets the ACL user name.
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// Gets or sets the password.
    /// </summary>
    public string? Password { get; set; }

    internal void Validate()
    {
        List<string> failures = [];
        if (string.IsNullOrWhiteSpace(Username))
        {
            failures.Add("Username is required when Valkey is enabled");
        }

        if (string.IsNullOrWhiteSpace(Password))
        {
            failures.Add("Password is required when Valkey is enabled");
        }

        if (failures.Count > 0)
        {
            throw new OptionsValidationException(Microsoft.Extensions.Options.Options.DefaultName, typeof(AltinnValkeyCacheCredentials), failures);
        }
    }
}
