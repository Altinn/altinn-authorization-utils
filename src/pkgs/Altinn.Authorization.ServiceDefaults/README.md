# Altinn.Authorization.ServiceDefaults

Service defaults for altinn authorization services.

## Caching

`AddAltinnCache` registers Microsoft `HybridCache` for the service. The local in-memory tier is always on. Valkey (Redis protocol, provided by the platform's `dis-cache-operator`) is used as the distributed tier when enabled through `Altinn:Cache:Valkey:Enabled` or the settings callback. When disabled, the cache is local only. When enabled, missing or invalid required connection settings cause startup to fail so a configuration error cannot silently disable distributed caching. The pre-start logger reports the selected mode during registration, unless `Altinn:Logging:PreStart:Disable` is set to `true`.

```csharp
// Host built with AltinnHost or AddAltinnServiceDefaults:
builder.AddAltinnCache();

// IHostApplicationBuilder without an Altinn service descriptor:
builder.AddAltinnCache("authorization");
```

Enable Valkey L2 through configuration, for example in `appsettings.json`:

```json
{
  "Altinn:Cache": {
    "Valkey": {
      "Enabled": true,
      "Host": "valkey:6379"
    }
  }
}
```

Supply `Altinn:Cache:Valkey:Username` and `Altinn:Cache:Valkey:Password` through a secret configuration provider. The choice to register Valkey L2 is evaluated once during application startup; changing `Enabled` requires restarting the application. Credential reloads are handled separately, as described below.

`Altinn.Authorization.ServiceDefaults.Authorization` registers `HybridCache` directly for the platform access token signing keys. The application can call `AddAltinnCache` to apply the shared cache settings and enable the configured Valkey tier.

Calls without entry options use the configured cache lifetimes. When supplying `HybridCacheEntryOptions` with a custom `Expiration`, also set `LocalCacheExpiration` to bound how long the local copy can remain stale after another instance removes the entry. To keep a value in this instance's memory only, set `Flags = HybridCacheEntryFlags.DisableDistributedCache`.

### Configuration

| Key | Value |
| --- | --- |
| `Altinn:Cache:Valkey:Enabled` | Enables the distributed tier. Default `false`; when `true`, host, username and password are required |
| `Altinn:Cache:Valkey:Host` | Valkey host and port: `valkey-<name>.<namespace>.svc.cluster.local:6379` for the `Cache` resource `<name>` |
| `Altinn:Cache:Valkey:Username` | The ACL user, `app`, from the `username` key of the Secret `<name>-cache-auth` |
| `Altinn:Cache:Valkey:Password` | The password, supplied through configuration (for example, a Kubernetes Secret or local user secrets) |
| `Altinn:Cache:Valkey:KeyNamespaceVersion` | Optional. The key prefix version, from 1 to 65535 when enabled. Default `1` |
| `Altinn:Cache:DefaultLocalCacheExpiration` | Optional. Default lifetime in memory without a distributed tier. Default `00:05:00`, minimum `00:00:10` |
| `Altinn:Cache:DefaultLocalCacheExpirationWithDistributedCache` | Optional. Default lifetime in memory with a distributed tier. Default `00:00:30`, minimum `00:00:10` |

Configuration reloads refresh the mapped cache options, but the underlying cache libraries may capture settings when their instances are created. Changes to the Valkey `Host`, `MaximumPayloadBytes`, or default cache lifetimes may therefore require an application restart to take effect. In particular, refreshing the configured host does not guarantee that an existing connection switches servers; restart the application when moving to another Valkey server, especially if its credentials also differ. `Enabled` and `KeyNamespaceVersion` are used during service registration and require a restart to change. Runtime reconfiguration support for other settings depends on the underlying library versions.

Password changes from reloadable configuration are applied to subsequent connection handshakes with the configured Valkey server without restarting the application. This supports credential rotation for that server, rather than moving the connection to another host. The client does not use TLS.

Example Kubernetes configuration:

```yaml
env:
  - name: Altinn__Cache__Valkey__Enabled
    value: "true"
  - name: Altinn__Cache__Valkey__Host
    value: valkey-<name>.<namespace>.svc.cluster.local:6379
  - name: Altinn__Cache__Valkey__Username
    valueFrom:
      secretKeyRef:
        name: <name>-cache-auth
        key: username
  - name: Altinn__Cache__Valkey__Password
    valueFrom:
      secretKeyRef:
        name: <name>-cache-auth
        key: password
```

The Secret and its required keys must exist before the pod can start. If Valkey is enabled but the application receives incomplete connection settings, startup validation fails.

### Keys, limits and staleness

- Keys in Valkey are prefixed `{serviceName}:{keyNamespaceVersion}:`. Bump `Altinn:Cache:Valkey:KeyNamespaceVersion` when the shape of a cached type changes, so the new version never reads entries written by the old one.
- Key removal with the distributed tier on: `RemoveAsync` removes the key from Valkey, but other pods can serve their local copies until the local lifetime expires (`Altinn:Cache:DefaultLocalCacheExpirationWithDistributedCache`, 30 seconds by default). There is no backplane to notify other pods; upstream tracks cross-node synchronization in [dotnet/extensions#5517](https://github.com/dotnet/extensions/issues/5517).
- Tag invalidation has a longer staleness window in `Microsoft.Extensions.Caching.Hybrid` 10.11.0. `RemoveByTagAsync` writes an invalidation timestamp to Valkey rather than deleting the tagged values. Other pods may have cached the previous tag timestamp and do not refresh it when their local values expire, so they can reload and serve an invalidated value from Valkey. Assuming Valkey remains reachable and the stale value is not rewritten, the window is bounded by the value's remaining distributed lifetime: up to five minutes with the defaults, rather than 30 seconds. Reloaded local copies are capped at the distributed entry's remaining lifetime. Upstream tracks refreshing cached tag timestamps in [dotnet/extensions#7411](https://github.com/dotnet/extensions/issues/7411).
- These lifetimes apply to calls without entry options (5 minutes in Valkey, 30 seconds in memory). Custom entry options determine their own bounds: setting only `Expiration` also sets the local lifetime. Entries with the distributed tier disabled are unaffected by removals on other instances. With the local tier only, values use `DefaultLocalCacheExpiration` (5 minutes by default), unless overridden by per-entry options.
- `MaximumPayloadBytes` is 1 MB. A larger value is kept in memory only and `HybridCache` logs an error on every write of it, so keep cached values small.
- Unreachable Valkey: requests succeed from the local tier and the factory. The client connects with 200 ms connect, sync and async timeouts, keeps retrying in the background, and fails fast while disconnected. Measured with the test container stopped: about 7 ms added per miss, dominated by the error logging. `HybridCache` logs an error for every failed Valkey operation while it is down.
- Values must be serializable by `HybridCache`: `string`, `byte[]`, or a type `System.Text.Json` can round-trip. Mutable types are deserialized on every hit; `sealed` types marked `[ImmutableObject(true)]` are reused from memory.

## Contributing

Contributions to Altinn.Authorization.ServiceDefaults are welcome! Feel free to open issues for bug reports, feature requests, or submit pull requests with improvements.

## License

Altinn.Authorization.ServiceDefaults is licensed under the [MIT License](LICENSE).
