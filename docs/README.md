# SharpAbp Documentation

This directory contains usage guides for the SharpAbp framework packages and business modules, along with testing and configuration examples.

## Framework Guides

| Guide | Contents |
| --- | --- |
| [Core Modules](Core.md) | DotCommon, Snowflakes, Crypto, FreeRedis, Validation, AspNetCore, Swashbuckle.Versioning |
| [ASP.NET Core Request Info and IP Access Control](AspNetCoreHttpAndIpAccessControl.md) | Forwarded header parsing, RFC 7239, IP allow/deny rules, request URL generation |
| [Concurrency Limiting](ConcurrencyLimiting.md) | Process-local execution limits, leases, partitioning, and interception |
| [Operation Rate Limiting](OperationRateLimiting.md) | Fixed-window quotas, partitions, rules, and storage coordination |
| [ORM Frameworks](ORM.md) | FreeSql, Dapper, SqlBuilder, and EntityFrameworkCore integration |
| [Database Connections](DatabaseConnections.md) | Multi-database connection management and provider configuration |
| [File Storage](FileStorage.md) | Storage abstractions, path building, providers, and FastDFS |
| [Multi-Tenancy](MultiTenancy.md) | MapTenancy and TenancyGrouping |
| [MassTransit](MassTransit.md) | Message bus configuration, transports, usage, and event bus integration |
| [Observability](Observability.md) | OpenTelemetry resources, traces, metrics, logs, and exporters |
| [Security & Encryption](Security.md) | IdentityModel grants and TransformSecurity |

## Business Modules

| Guide | Contents |
| --- | --- |
| [Business Modules](BusinessModules.md) | Account, Identity, OpenIddict, AuditLogging, MinId, FileStoringManagement, DbConnectionsManagement, MapTenancyManagement, TenantGroupManagement, CryptoVault, TransformSecurityManagement |

## Development and Testing

| Document | Contents |
| --- | --- |
| [Testing and Coverage](Testing.md) | Test conventions, commands, and coverage accounting |

## Examples

- [OpenTelemetry appsettings example](OpenTelemetry.appsettings.example.json)
