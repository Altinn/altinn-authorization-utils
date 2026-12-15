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

The optional `AddAltinnCache` callback configures `AltinnCacheStartupSettings`, which contains the Valkey connection settings. Reloadable lifetimes and payload limits belong to `AltinnCacheSettings` and can be overridden after registering the cache:

```csharp
builder.AddAltinnCache("authorization");
builder.Services.Configure<AltinnCacheSettings>(settings =>
    settings.DefaultDistributedCacheExpiration = TimeSpan.FromMinutes(10));
```

These policy overrides run after configuration binding, including on reload.

The startup callback runs once. Its `Valkey` property is an `AltinnValkeyCacheStartupSettings` containing only `Enabled`, `Host`, `KeyNamespaceVersion` and `DisableExceptionDetails`. Username and password come exclusively from `AltinnValkeyCacheCredentials`, for both the initial connection and reloads. Programmatic credential overrides can be registered separately with `builder.Services.Configure<AltinnValkeyCacheCredentials>(...)` after `AddAltinnCache`. When Valkey is enabled, those credentials are checked during startup validation.

After the callback, fixed connection settings are validated and made deeply read-only. The same `AltinnCacheStartupSettings` instance is registered as a singleton and injected directly. Attempts to replace `Valkey` or modify its properties then throw `InvalidOperationException`. When Valkey is enabled, a one-time hosted initializer validates the initial credentials and starts retaining complete credential updates before the cache is first used. It opens no connection and does not run a background refresh loop.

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

`Altinn.Authorization.ServiceDefaults.Authorization` registers `HybridCache` directly for the platform access token signing keys. These certificates are always cached in memory only, so a writer to Valkey cannot influence trusted signing keys. The application can call `AddAltinnCache` to apply the shared cache settings and enable the configured Valkey tier for other entries.

Calls without entry options use the configured cache lifetimes. When supplying `HybridCacheEntryOptions` with a custom `Expiration`, also set `LocalCacheExpiration` to control the local copy's lifetime. To keep a value in this instance's memory only, set `Flags = HybridCacheEntryFlags.DisableDistributedCache`.

### Configuration

| Key | Value |
| --- | --- |
| `Altinn:Cache:Valkey:Enabled` | Enables the distributed tier. Default `false`; when `true`, host, username and password are required |
| `Altinn:Cache:Valkey:Host` | Valkey host and port: `valkey-<name>.<namespace>.svc.cluster.local:6379` for the `Cache` resource `<name>` |
| `Altinn:Cache:Valkey:Username` | The ACL user, `app`, from the `username` key of the Secret `<name>-cache-auth` |
| `Altinn:Cache:Valkey:Password` | The password, supplied through configuration (for example, a Kubernetes Secret or local user secrets) |
| `Altinn:Cache:Valkey:DisableExceptionDetails` | Disables detailed Redis exceptions in Debug builds. Default `false`; Release builds always disable details |
| `Altinn:Cache:Valkey:KeyNamespaceVersion` | Optional. The key prefix version, from 1 to 65535 when enabled. Default `1` |
| `Altinn:Cache:DefaultLocalCacheExpiration` | Optional. Default lifetime in memory without a distributed tier. Default `00:05:00`, minimum `00:00:10` |
| `Altinn:Cache:DefaultLocalCacheExpirationWithDistributedCache` | Optional. Default lifetime in memory with a distributed tier. Default `00:00:30`, minimum `00:00:10` |

Connection settings are captured at startup and validated before the host starts. Changes to `Enabled`, `Host`, `KeyNamespaceVersion`, or `DisableExceptionDetails` require an application restart. Configuration reloads refresh the mapped `MaximumPayloadBytes` and default cache lifetimes, while retaining the startup choice of local or distributed mode. The underlying cache library may capture these options when its instances are created, so changes may still require an application restart to take effect. Valkey username and password reload separately.

Username and password changes from reloadable configuration are applied to subsequent connection handshakes with the Valkey server selected at startup without restarting the application. This supports credential rotation for that server. The client does not use TLS.

If a credential reload contains an empty username or password, the connection keeps the last complete credential pair. A later complete update replaces both credentials. Required connection settings are still validated strictly at startup.

Example Kubernetes configuration:

```yaml
env:
  - name: Altinn__Cache__Valkey__Enabled
    value: "true"
  - name: Altinn__Cache__Valkey__Host
    value: valkey-<name>.<namespace>.svc.cluster.local:6379
volumeMounts:
  - name: cache-auth
    mountPath: /var/run/secrets/cache-auth
    readOnly: true
# Pod spec:
volumes:
  - name: cache-auth
    secret:
      secretName: <name>-cache-auth
      items:
        - key: username
          path: Altinn__Cache__Valkey__Username
        - key: password
          path: Altinn__Cache__Valkey__Password
```

Load the mounted files before calling `AddAltinnCache` (requires `Microsoft.Extensions.Configuration.KeyPerFile`):

```csharp
builder.Configuration.AddKeyPerFile("/var/run/secrets/cache-auth", optional: false, reloadOnChange: true);
builder.AddAltinnCache("authorization");
```

Mount the directory without `subPath` so Kubernetes can update it when the Secret rotates. If filesystem notifications are unavailable, set `DOTNET_USE_POLLING_FILE_WATCHER=true`. Secret updates propagate asynchronously; allow overlap between old and new credentials. Environment variables sourced through `secretKeyRef` require a pod restart and do not support live rotation.

The Secret and its required keys must exist before the pod can start. If Valkey is enabled but the application receives incomplete connection settings, startup validation fails.

### Keys, limits and staleness

- Keys in Valkey are prefixed `{serviceName}:{keyNamespaceVersion}:`. Bump `Altinn:Cache:Valkey:KeyNamespaceVersion` when the shape of a cached type changes, so the new version never reads entries written by the old one.
- Cross-instance key removal and tag invalidation follow the upstream `HybridCache` implementation. This library does not guarantee whether or when another instance observes an invalidation. See upstream discussions on [cross-node synchronization](https://github.com/dotnet/extensions/issues/5517) and [tag timestamp refresh](https://github.com/dotnet/extensions/issues/7411).
- The configured default lifetimes apply to calls without entry options (5 minutes in Valkey, 30 seconds in memory). Custom entry options use the upstream `HybridCache` lifetime rules. With the local tier only, values use `DefaultLocalCacheExpiration` (5 minutes by default), unless overridden by per-entry options.
- `MaximumPayloadBytes` is 1 MB. A larger value is kept in memory only and `HybridCache` logs an error on every write of it, so keep cached values small.
- Unreachable Valkey: `GetOrCreateAsync` succeeds from the local tier or the factory. Invalidation calls can propagate distributed-cache failures; callers must handle them according to their invalidation requirements. The client connects with 200 ms connect, sync and async timeouts, keeps retrying in the background, and fails fast while disconnected. `HybridCache` logs failed Valkey operations; detailed Redis exception output is disabled in Release builds (and optionally in Debug builds) to keep cache keys out of these exceptions. Avoid putting sensitive identifiers in cache keys.
- Values must be serializable by `HybridCache`: `string`, `byte[]`, or a type `System.Text.Json` can round-trip. Mutable types are deserialized on every hit; `sealed` types marked `[ImmutableObject(true)]` are reused from memory.

## Contributing

Contributions to Altinn.Authorization.ServiceDefaults are welcome! Feel free to open issues for bug reports, feature requests, or submit pull requests with improvements.

## License

Altinn.Authorization.ServiceDefaults is licensed under the [MIT License](LICENSE).
