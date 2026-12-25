# ASP.NET Core Request Info and IP Access Control

This guide covers two packages:

- `SharpAbp.Abp.AspNetCore`: parses `Forwarded`, `X-Forwarded-*`, and the current request information.
- `SharpAbp.Abp.AspNetCore.IpAccessControl`: allows or denies requests by exact IP address and CIDR network.

```bash
dotnet add package SharpAbp.Abp.AspNetCore
dotnet add package SharpAbp.Abp.AspNetCore.IpAccessControl
```

## Module registration

```csharp
[DependsOn(
    typeof(SharpAbpAspNetCoreModule),
    typeof(SharpAbpAspNetCoreIpAccessControlModule)
)]
public class MyHttpApiModule : AbpModule
{
}
```

Load configuration when the application starts. The modules do not read configuration files on their own:

```csharp
public override void ConfigureServices(ServiceConfigurationContext context)
{
    var configuration = context.Services.GetConfiguration();

    Configure<ForwardedHeadersOptions>(options =>
        options.Configure(configuration));

    Configure<AbpIpAccessControlOptions>(options =>
        options.Configure(configuration));
}
```

## Forwarded headers configuration

`ForwardedHeadersOptionsExtensions.Configure(IConfiguration, string sectionName = "ForwardedHeaders")` binds the standard ASP.NET Core `ForwardedHeadersOptions` keys and explicitly parses `KnownProxies` and `KnownIPNetworks` (CIDR strings) from configuration. On .NET 10, trusted networks use the native `KnownIPNetworks` property.

```json
{
  "ForwardedHeaders": {
    "ForwardedHeaders": "XForwardedFor,XForwardedProto,XForwardedHost",
    "ForwardLimit": 1,
    "KnownProxies": [
      "10.0.0.2"
    ],
    "KnownIPNetworks": [
      "10.0.0.0/8",
      "2001:db8:100::/48"
    ]
  },
  "IpAccessControlOptions": {
    "IsEnabled": true,
    "DenyWhenClientAddressUnavailable": true,
    "AllowedAddresses": [
      "198.51.100.10",
      "2001:db8::10"
    ],
    "AllowedNetworks": [
      "192.0.2.0/24",
      "2001:db8:1::/48"
    ],
    "DeniedAddresses": [
      "198.51.100.20",
      "2001:db8::20"
    ],
    "DeniedNetworks": [
      "192.0.2.128/25",
      "2001:db8:1:ffff::/64"
    ]
  }
}
```

The defaults for `ForwardedHeadersOptions` come from ASP.NET Core. Override trusted proxies, trusted networks, and `ForwardLimit` when your deployment has stricter proxy topology requirements.

## IP address and CIDR rules

`AbpIpAccessControlOptions` supports:

- `AllowedAddresses` / `DeniedAddresses`: exact IPv4 or IPv6 addresses.
- `AllowedNetworks` / `DeniedNetworks`: CIDR networks; a single IPv4 address may use `/32` and a single IPv6 address may use `/128`.
- `IsEnabled`: when `false`, access control allows the request and lets the pipeline continue.
- `DenyWhenClientAddressUnavailable`: when `IsEnabled` is `true` and no client address is available, `true` rejects the request with HTTP 403; `false` allows it with reason `ClientAddressUnavailable` without running address or network matching.

Allow rules are combined across addresses and networks: matching any allow entry permits the request. Deny rules take precedence over allow rules: an address matching both a deny and an allow entry is rejected. IPv4-mapped IPv6 addresses are normalized to IPv4 before matching.

## Middleware setup

Register forwarding and access control in the pipeline:

```csharp
app.UseSharpAbpForwardedHeaders();
// ... other middleware ...
app.UseIpAccessControl();
```

`UseSharpAbpForwardedHeaders()` must run before IP access control, URL generation, or any other forwarded-header processing. It captures the original connection, then selects one protocol per request:

- If the request contains a `Forwarded` header (including an empty value), only the RFC 7239 path runs.
- Otherwise, the native ASP.NET Core `UseForwardedHeaders()` path handles `X-Forwarded-*` headers.
- Requests without forwarded headers keep the direct connection behavior.

Both paths use the same `ForwardedHeadersOptions`. `Forwarded` fields map to the `XForwardedFor`, `XForwardedProto`, `XForwardedHost`, and `XForwardedPrefix` switches. The native X-header path uses the ASP.NET Core header name and original-value settings. The RFC path uses the fixed `Forwarded` header and `for`, `proto`, and `host` parameters; `ForwardedPrefixHeaderName` has no RFC equivalent.

Do not run the native forwarded-headers middleware before `UseSharpAbpForwardedHeaders()`. If IIS or another component has already rewritten the connection, scheme, host, or `PathBase`, SharpAbp cannot recover the original values.

Use the RFC-only entry point when the application processes only RFC 7239 headers:

```csharp
app.UseSharpAbpRfc7239ForwardedHeaders();
```

Both entry points are idempotent for SharpAbp's registrations. ASP.NET Core's native middleware does not set the SharpAbp registration marker.

### RFC 7239 behavior

- Hops are evaluated from right to left. The original connection source is validated first, then each accepted `for` address validates the previous proxy. `by` identifies a proxy node and is never used as the client address or to bypass trust checks.
- IPv4-mapped IPv6 addresses match the corresponding IPv4 trust and access rules and are exposed as normalized IPv4 addresses.
- Processing stops at the first untrusted proxy beyond the accepted near-side hops; headers to the left cannot change the client IP or URL.
- `ForwardLimit` caps processed hops. When the limit is reached, the accepted RFC result is kept; `0` accepts no hops. `Resolved` means a usable boundary `for` was found, not necessarily that the leftmost original client was reached.
- A missing `for`, `for=unknown`, or an obfuscated node such as `_hidden` can still apply valid URL fields from the current trusted hop, but validation cannot continue further left. The connection IP, `by`, or X-header IP is never used as the RFC client address.
- Malformed syntax or node formats (duplicate parameters, unclosed quotes, invalid IP addresses, invalid client ports) reject the entire RFC header.
- When `RequireHeaderSymmetry` is `true`, the enabled `for`, `proto`, and `host` fields must have matching counts and valid values on every processed hop; otherwise the header is ignored. When `false`, invalid or disallowed URL fields keep the original request values, while a valid client IP from the same RFC hop may still be used.
- Trusted proxies and networks should be configured for production. If both trusted proxy and trusted network collections are empty, all proxies are trusted, matching native behavior.

Quoted node and host values support ports, IPv6 addresses, and hostnames:

```http
Forwarded: for="[2001:db8::10]:4711";proto=https;host="example.com:8443";by=203.0.113.43
```

## Request information and URL generation

Inject `IHttpRequestInfoAccessor` to read the resolved request information:

```csharp
var info = requestInfoAccessor.GetRequestInfo();
var host = info.Port.HasValue
    ? new HostString(info.Host!, info.Port.Value)
    : new HostString(info.Host!);
var downloadUrl = routeTranslationUrlService.GetTranslationUrl(
    info.Scheme, host.ToUriComponent(), httpContext.Request.PathBase + "/download", null);
```

`HttpRequestInfo` contains `ClientIpAddress` and `ClientPort` (only when the request is `Resolved`), `Scheme`, `Host`, `Port`, `ConnectionIpAddress`, `ConnectionPort`, `Source`, `ResolutionStatus`, and `ForwardedHops`. Original connection values remain available separately from the resolved client address.

`Source` is `Direct`, `Forwarded`, or `XForwarded`; `ResolutionStatus` is one of `Resolved`, `NoHttpContext`, `NoClientAddress`, `UntrustedProxy`, `InvalidHeader`, `ConflictingHeaders`, or `ForwardLimitExceeded`. `ConflictingHeaders` is retained as a public enum value for compatibility; the current forwarding pipeline does not produce it.

## IP access control service and diagnostics

`IIpAccessControlService` is available for programmatic decisions:

```csharp
var decision = ipAccessControlService.EvaluateCurrentRequest();
// decision.IsAllowed, decision.Reason, decision.ClientIpAddress
```

`IpAccessControlMiddleware` rejects denied requests with HTTP 403. Denied requests are logged at Warning level under `SharpAbp.Abp.AspNetCore.IpAccessControl.IpAccessControlService` with `Reason`, `ResolutionStatus`, `Source`, `ClientIpAddress`, `ConnectionIpAddress`, and `ConnectionPort`. Raw forwarded headers and credentials are not logged:

```text
IP access denied. Reason: DeniedAddress; ResolutionStatus: Resolved; Source: Forwarded; ClientIpAddress: 172.16.0.148; ConnectionIpAddress: 172.16.2.0; ConnectionPort: 54321.
IP access denied. Reason: ClientAddressUnavailable; ResolutionStatus: UntrustedProxy; Source: Forwarded; ClientIpAddress: (null); ConnectionIpAddress: 172.16.2.10; ConnectionPort: 54321.
```

`KnownProxies` / `KnownIPNetworks` trust proxy connection addresses. `Allowed*` / `Denied*` match the resolved client address. For example, a trusted network of `172.16.2.0/32` trusts only `172.16.2.0`, not `172.16.2.10`; configure the actual proxy address or an appropriate network. Do not add a client IP to the trusted proxy list to work around a 403, and do not disable proxy trust validation.
