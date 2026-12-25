# Observability

`SharpAbp.Abp.OpenTelemetry` integrates OpenTelemetry with ABP. The core module configures resources, traces, metrics, and logs; exporter modules add OTLP, Console, or Prometheus export.

- `SharpAbp.Abp.OpenTelemetry`: option models, signal kinds, configuration binding, and OpenTelemetry registration.
- `SharpAbp.Abp.OpenTelemetry.Exporter.Otlp`, `.Console`, `.Prometheus.AspNetCore`, `.Prometheus.HttpListener`: exporter modules.

A complete configuration sample is available in [OpenTelemetry.appsettings.example.json](OpenTelemetry.appsettings.example.json).

## Installation

```bash
dotnet add package SharpAbp.Abp.OpenTelemetry

# Exporters (add only the ones you use)
dotnet add package SharpAbp.Abp.OpenTelemetry.Exporter.Otlp
dotnet add package SharpAbp.Abp.OpenTelemetry.Exporter.Console
dotnet add package SharpAbp.Abp.OpenTelemetry.Exporter.Prometheus.AspNetCore
dotnet add package SharpAbp.Abp.OpenTelemetry.Exporter.Prometheus.HttpListener
```

Add the core module and the required exporter modules to your module dependencies:

```csharp
[DependsOn(
    typeof(AbpOpenTelemetryModule),
    typeof(AbpOpenTelemetryExporterOtlpModule))]
public class OrderingModule : AbpModule
{
}
```

`AbpOpenTelemetryModule` registers OpenTelemetry only when `OpenTelemetry:IsEnabled` is `true` (or `AbpOpenTelemetryOptions.IsEnabled` is set in code) and at least one signal is enabled. The switch defaults to `false`, so an application without an OpenTelemetry backend can keep the module dependency while disabling all registration through configuration.

Exporter modules attach their native exporter directly to the shared OpenTelemetry builder. The exporter modules referenced by the application determine which exporters exist; each exporter's `EnabledSignals` value determines which signals it exports. Multiple exporters can be active for the same signal.

## Quick start

For an application that sends traces, metrics, and logs to an OpenTelemetry Collector over OTLP/HTTP, a minimal `appsettings.json` is:

```json
{
  "OpenTelemetry": {
    "IsEnabled": true,
    "Resource": {
      "ServiceName": "OrderService"
    },
    "Tracing": {
      "IsEnabled": true,
      "SourceNames": [ "SharpAbp.Ordering.Application" ]
    },
    "Metrics": {
      "IsEnabled": true,
      "MeterNames": [ "SharpAbp.Ordering" ]
    },
    "Logging": {
      "IsEnabled": true,
      "IncludeFormattedMessage": true
    }
  },
  "OpenTelemetryExporters": {
    "Otlp": {
      "EnabledSignals": "Tracing, Metrics, Logging",
      "Endpoint": "http://otel-collector:4318",
      "Protocol": "HttpProtobuf"
    }
  }
}
```

Set `OpenTelemetry:IsEnabled` to `false` to keep the module and its configuration in place while registering no providers, exporters, or Prometheus middleware. This is useful for environments without an OpenTelemetry backend.

## Configuration model

Configuration is split into two sections:

- `OpenTelemetry`: `IsEnabled`, `Resource`, `Tracing`, `Metrics`, and `Logging`.
- `OpenTelemetryExporters`: `Otlp`, `Console`, `PrometheusAspNetCore`, and `PrometheusHttpListener`.

Both sections are bound directly to their option types. Code configuration in `PreConfigureServices` runs after the default configuration binding and can override individual values.

## Complete appsettings.json reference

The following reference lists every configuration key. It is available as a standalone file at [OpenTelemetry.appsettings.example.json](OpenTelemetry.appsettings.example.json).

Console and Prometheus HTTP Listener are set to `"None"` in this reference to avoid unexpected console output or a second metrics listener after copying the file. Change `EnabledSignals` when those exporters are needed. Only configure exporters whose modules are referenced by the application.

```json
{
  "OpenTelemetry": {
    "IsEnabled": true,
    "Resource": {
      "ServiceName": "SharpAbp.SampleService",
      "ServiceNamespace": "SharpAbp.Samples",
      "ServiceVersion": "1.0.0",
      "AutoGenerateServiceInstanceId": true,
      "ServiceInstanceId": ""
    },
    "Tracing": {
      "IsEnabled": true,
      "SourceNames": [
        "SharpAbp.Ordering.Application",
        "SharpAbp.Ordering.Domain"
      ]
    },
    "Metrics": {
      "IsEnabled": true,
      "MeterNames": [
        "SharpAbp.Ordering",
        "SharpAbp.Inventory"
      ]
    },
    "Logging": {
      "IsEnabled": true,
      "ClearProviders": false,
      "IncludeFormattedMessage": true,
      "IncludeScopes": true,
      "ParseStateValues": true
    }
  },
  "OpenTelemetryExporters": {
    "Console": {
      "Name": "console",
      "EnabledSignals": "None",
      "Targets": "Console"
    },
    "Otlp": {
      "Name": "otlp",
      "EnabledSignals": "Tracing, Metrics, Logging",
      "Endpoint": "http://otel-collector:4318",
      "Headers": "x-api-key=replace-with-your-api-key",
      "TimeoutMilliseconds": 10000,
      "Protocol": "HttpProtobuf",
      "Tracing": {
        "Endpoint": "http://otel-collector:4318/v1/traces",
        "Headers": "x-api-key=replace-with-your-api-key",
        "TimeoutMilliseconds": 10000,
        "Protocol": "HttpProtobuf"
      },
      "Metrics": {
        "Endpoint": "http://otel-collector:4318/v1/metrics",
        "Headers": "x-api-key=replace-with-your-api-key",
        "TimeoutMilliseconds": 10000,
        "Protocol": "HttpProtobuf"
      },
      "Logging": {
        "Endpoint": "http://otel-collector:4318/v1/logs",
        "Headers": "x-api-key=replace-with-your-api-key",
        "TimeoutMilliseconds": 10000,
        "Protocol": "HttpProtobuf"
      }
    },
    "PrometheusAspNetCore": {
      "Name": "prometheus-aspnetcore",
      "EnabledSignals": "Metrics",
      "ScrapeEndpointPath": "/metrics",
      "ScrapeResponseCacheDurationMilliseconds": 0,
      "UsePrometheusScrapingEndpoint": true
    },
    "PrometheusHttpListener": {
      "Name": "prometheus-httplistener",
      "EnabledSignals": "None",
      "ScrapeEndpointPath": "/metrics",
      "Host": "localhost",
      "Port": 9464
    }
  }
}
```

When both `Endpoint` and a per-signal endpoint are configured, the per-signal value wins. Per-signal endpoints are complete URLs and are not appended again. The shared `Endpoint` is a base address; HTTP/protobuf adds the signal path automatically. Headers can contain credentials, so prefer environment variables or a secret store over committing real values:

```text
OpenTelemetry__IsEnabled=true
OpenTelemetryExporters__Otlp__Endpoint=http://otel-collector:4318
OpenTelemetryExporters__Otlp__Protocol=HttpProtobuf
OpenTelemetryExporters__Otlp__Headers=x-api-key=secret-value
```

### Global switch

| Key | Default | Description |
| --- | --- | --- |
| `IsEnabled` | `false` | Master switch. When `false`, no OpenTelemetry providers, exporters, or Prometheus middleware are registered. |

### Resource

The `OpenTelemetry:Resource` section configures the OpenTelemetry resource:

| Key | Default | Description |
| --- | --- | --- |
| `ServiceName` | Application name, then `SharpAbp` | Logical service name. |
| `ServiceNamespace` | Empty | Optional service namespace. |
| `ServiceVersion` | Empty | Optional service version. |
| `AutoGenerateServiceInstanceId` | `false` | Generates a service instance ID when one is not supplied. |
| `ServiceInstanceId` | Empty | Explicit service instance ID. Empty or whitespace is treated as not supplied, so it can be auto-generated when `AutoGenerateServiceInstanceId` is `true`. |

### Tracing and metrics

The `OpenTelemetry:Tracing` and `OpenTelemetry:Metrics` sections control signal registration:

| Key | Default | Description |
| --- | --- | --- |
| `IsEnabled` | `false` | Enables traces or metrics. |
| `SourceNames` | Empty | `ActivitySource` names to collect (tracing only). Uses `Resource.ServiceName` when empty. |
| `MeterNames` | Empty | `Meter` names to collect (metrics only). Uses `Resource.ServiceName` when empty. |

`SourceNames` must match the `ActivitySource` names used by your code, not the service name unless they are the same. Likewise, `MeterNames` must match the `Meter` names in your code.

### Logging

The `OpenTelemetry:Logging` section configures OpenTelemetry logging:

| Key | Default | Description |
| --- | --- | --- |
| `IsEnabled` | `false` | Enables OpenTelemetry logging. |
| `ClearProviders` | `false` | Clears existing logging providers before adding OpenTelemetry. Only applies when logging is enabled. |
| `IncludeFormattedMessage` | `false` | Includes the formatted log message. |
| `IncludeScopes` | `false` | Includes log scopes. |
| `ParseStateValues` | `false` | Parses structured state values. |

### Exporters

Every exporter supports `EnabledSignals`, an `OpenTelemetrySignalKinds` flags value. It defaults to `All` for Console and OTLP, and to `Metrics` for the Prometheus exporters. In configuration use `None`, `Tracing`, `Metrics`, `Logging`, `All`, or a comma-separated combination such as `"Tracing, Logging"`.

`OpenTelemetryExporters:Otlp` configures the OTLP exporter:

| Key | Default | Description |
| --- | --- | --- |
| `Name` | Empty | Optional exporter name passed to the OpenTelemetry OTLP exporter for tracing, metrics, and logging. |
| `EnabledSignals` | `All` | Signals exported by OTLP. |
| `Endpoint` | SDK/environment default | Shared OTLP base endpoint, for example `http://otel-collector:4318`. HTTP/protobuf signal paths are appended. |
| `Headers` | Empty | Optional exporter headers. |
| `TimeoutMilliseconds` | SDK/environment default | Optional export timeout. When omitted, the SDK default or OpenTelemetry environment configuration applies. |
| `Protocol` | SDK/environment default | Optional OTLP protocol. When omitted, the SDK default or OpenTelemetry environment configuration applies. Set `HttpProtobuf` explicitly when using an HTTP base endpoint. |
| `Tracing`, `Metrics`, `Logging` | Empty overrides | Optional per-signal overrides with keys `Endpoint`, `Headers`, `TimeoutMilliseconds`, and `Protocol`. A per-signal `Endpoint` is a complete endpoint and is used as-is. |

Explicit values set through this options class or `ConfigureExporterOptions` override the corresponding environment or SDK defaults. Values left unset keep the standard generic OpenTelemetry environment variables (`OTEL_EXPORTER_OTLP_ENDPOINT`, `OTEL_EXPORTER_OTLP_PROTOCOL`, `OTEL_EXPORTER_OTLP_TIMEOUT`, and `OTEL_EXPORTER_OTLP_HEADERS`) and SDK defaults. The signal-specific `OTEL_EXPORTER_OTLP_TRACES_*`, `OTEL_EXPORTER_OTLP_METRICS_*`, and `OTEL_EXPORTER_OTLP_LOGS_*` variables are not applied by the exporter overloads used here; configure per-signal options in JSON or code instead. Additional exporter settings can be configured in code through `ConfigureExporterOptions` or `ConfigureTracing` / `ConfigureMetrics` / `ConfigureLogging`; those delegates are not bound from JSON.

An OpenTelemetry Collector is not a separate exporter type: point the OTLP endpoint at the collector or at a backend. Per-signal endpoints can be used when the collector receives traces, metrics, and logs on separate paths. When using the shared `Endpoint` with HTTP/protobuf, the exporter appends `/v1/traces`, `/v1/metrics`, or `/v1/logs`; the per-signal paths below are already complete and override the shared endpoint:

```json
{
  "OpenTelemetry": {
    "IsEnabled": true,
    "Resource": {
      "ServiceName": "MyApplication"
    },
    "Tracing": {
      "IsEnabled": true
    },
    "Metrics": {
      "IsEnabled": true
    },
    "Logging": {
      "IsEnabled": true,
      "IncludeFormattedMessage": true,
      "IncludeScopes": true,
      "ParseStateValues": true
    }
  },
  "OpenTelemetryExporters": {
    "Otlp": {
      "EnabledSignals": "Tracing, Metrics, Logging",
      "Endpoint": "http://otel-collector:4318",
      "Protocol": "HttpProtobuf",
      "TimeoutMilliseconds": 10000,
      "Tracing": {
        "Endpoint": "http://otel-collector:4318/v1/traces"
      },
      "Metrics": {
        "Endpoint": "http://otel-collector:4318/v1/metrics"
      },
      "Logging": {
        "Endpoint": "http://otel-collector:4318/v1/logs"
      }
    }
  }
}
```

`OpenTelemetryExporters:Console` writes telemetry to the process console or debug output:

| Key | Default | Description |
| --- | --- | --- |
| `Name` | Empty | Optional exporter name for tracing and metrics. The logging SDK overload uses the default name. |
| `EnabledSignals` | `All` | Signals exported to console output. |
| `Targets` | `Console` | Output target: `Console`, `Debug`, or a comma-separated combination. Use `EnabledSignals: "None"` to disable the console exporter. |

`OpenTelemetryExporters:PrometheusAspNetCore` exposes metrics through ASP.NET Core middleware:

| Key | Description |
| --- | --- |
| `Name` | Optional exporter name. |
| `EnabledSignals` | Signals exported by the Prometheus middleware exporter. Defaults to `Metrics`. |
| `ScrapeEndpointPath` | Scrape path. Defaults to `/metrics`. |
| `ScrapeResponseCacheDurationMilliseconds` | Response cache duration. Defaults to `0`. |
| `UsePrometheusScrapingEndpoint` | Registers the default scraping endpoint middleware. Defaults to `true`. |

The endpoint is registered only when `OpenTelemetry:IsEnabled` and `Metrics.IsEnabled` are `true`, and `EnabledSignals` includes `Metrics`. When `PrometheusScrapingEndpointConfigure` is supplied in code, it replaces the default endpoint registration:

```json
{
  "OpenTelemetry": {
    "IsEnabled": true,
    "Resource": {
      "ServiceName": "MyApplication"
    },
    "Metrics": {
      "IsEnabled": true
    }
  },
  "OpenTelemetryExporters": {
    "PrometheusAspNetCore": {
      "Name": "prometheus-aspnetcore",
      "EnabledSignals": "Metrics",
      "ScrapeEndpointPath": "/metrics",
      "ScrapeResponseCacheDurationMilliseconds": 0,
      "UsePrometheusScrapingEndpoint": true
    }
  }
}
```

`OpenTelemetryExporters:PrometheusHttpListener` exposes metrics through a standalone HTTP listener, outside ASP.NET Core middleware:

| Key | Description |
| --- | --- |
| `Name` | Optional exporter name. |
| `EnabledSignals` | Signals exported by the Prometheus HTTP listener. Defaults to `Metrics`. |
| `ScrapeEndpointPath` | Scrape path. Defaults to `/metrics`. |
| `Host` | Listener host. Defaults to `localhost`; must be non-empty. |
| `Port` | Listener port. Defaults to `9464`; must be between `1` and `65535`. |

```json
{
  "OpenTelemetry": {
    "IsEnabled": true,
    "Resource": {
      "ServiceName": "MyApplication"
    },
    "Metrics": {
      "IsEnabled": true
    }
  },
  "OpenTelemetryExporters": {
    "PrometheusHttpListener": {
      "Name": "prometheus-httplistener",
      "EnabledSignals": "Metrics",
      "ScrapeEndpointPath": "/metrics",
      "Host": "localhost",
      "Port": 9464
    }
  }
}
```

Use `PrometheusAspNetCore` for ASP.NET Core applications and `PrometheusHttpListener` for standalone processes. Enable only the metrics exporters your process actually needs.

### Migrating from exporter-name selection

- Move `OpenTelemetry:Resource:IsEnabled` to `OpenTelemetry:IsEnabled` (or `AbpOpenTelemetryOptions.IsEnabled` in code).
- Configure resource properties only through `AbpOpenTelemetryOptions.Resource`; the standalone resource pre-configuration channel, including `AbpOpenTelemetryResourceOptions.PreConfigure`, has been removed.
- Remove `OpenTelemetry:Tracing`, `Metrics`, and `Logging` `ExporterName` values. Exporters are now active based on the exporter modules referenced by the application and their `EnabledSignals` configuration.
- Replace `UseExporter` / `UseOtlpExporter`, `OpenTelemetryExporterNames`, and the exporter dictionaries with exporter module dependencies and `EnabledSignals`.
- For custom exporters or processors, register them directly on the OpenTelemetry builder, or use `Tracing.BuilderConfigures`, `Metrics.BuilderConfigures`, or `Logging.BuilderConfigures`.
- The former `SharpAbp.Abp.OpenTelemetry.Abstractions` package is merged into `SharpAbp.Abp.OpenTelemetry`. Remove the separate package reference; namespaces and type names are unchanged.

## Configuration precedence and disabling

Configuration is applied in this order:

1. Option defaults.
2. `appsettings.json` and the host's other `IConfiguration` sources, bound automatically to `OpenTelemetry` and `OpenTelemetryExporters:*`.
3. Code in `PreConfigureServices` using `PreConfigure<T>`, which overrides individual bound values.
4. Code-only callbacks such as `ConfigureBuilder`, `BuilderConfigures`, `SamplerConfigure`, `ViewConfigures`, and exporter `Configure*` delegates.

Provider registration, exporter selection, and exporter settings are captured at startup from the defaults, configuration binding, and `PreConfigure<T>` actions. `Configure<T>` callbacks registered in `ConfigureServices` are deferred to Microsoft Options resolution and do not change what was registered at startup; use `PreConfigureServices` with `PreConfigure<T>` for startup switches and exporter settings.

The effective conditions are:

- `OpenTelemetry:IsEnabled` must be `true`. Setting it to `false` leaves all providers and Prometheus middleware unregistered while keeping module dependencies and configuration intact.
- The corresponding core signal (`Tracing`, `Metrics`, or `Logging`) must have `IsEnabled = true`.
- The exporter module must be referenced by the application or one of its modules.
- The exporter's `EnabledSignals` must include that signal.

Exporter modules are additive. For example, OTLP and Console can both export traces, and OTLP and Prometheus can both export metrics. Use `EnabledSignals = "None"` to disable one exporter temporarily, or remove its module dependency when the package is not needed. An exporter module is not activated merely because its configuration section exists.

`OpenTelemetry:Logging:ClearProviders` removes other `ILoggerProvider` registrations. Only enable it when OpenTelemetry should replace the other logging providers; leaving it `false` keeps console, Serilog, or other host providers alongside OpenTelemetry.

## Code configuration

Configure options in `PreConfigureServices` with `PreConfigure<AbpOpenTelemetryOptions>`:

```csharp
public override void PreConfigureServices(ServiceConfigurationContext context)
{
    PreConfigure<AbpOpenTelemetryOptions>(options =>
    {
        options.IsEnabled = true;
        options.Resource.ServiceName = "OrderService";
        options.Resource.ServiceVersion = "1.0.0";

        options.EnableTracing("SharpAbp.Ordering.Application", "SharpAbp.Ordering.Domain");
        options.EnableMetrics("SharpAbp.Ordering", "SharpAbp.Inventory");

        options.ConfigureLogging(
            includeFormattedMessage: true,
            includeScopes: true,
            parseStateValues: true);
    });
}
```

The core code-only members used to compose OpenTelemetry are:

| Member | Purpose |
| --- | --- |
| `IsEnabled` | Master switch. Use `false` to disable all registration without removing modules. |
| `EnableTracing(...)`, `AddSource(...)` | Enable tracing and add `ActivitySource` names. |
| `EnableMetrics(...)`, `AddMeter(...)` | Enable metrics and add `Meter` names. |
| `EnableLogging(...)`, `ConfigureLogging(...)` | Enable logging and set `ClearProviders`, formatted message, scope, and state-value options. |
| `AddTracingInstrumentation(...)`, `AddMetricsInstrumentation(...)` | Register OpenTelemetry instrumentation callbacks. |
| `ConfigureBuilder(...)`, `PostConfigureBuilder(...)` | Run low-level `IOpenTelemetryBuilder` configuration before or after signal setup. |
| `Tracing.SamplerConfigure` | Select the OTel sampler. Defaults to `AlwaysOnSampler`; set a sampling policy explicitly for production. |
| `Tracing.BuilderConfigures`, `Metrics.BuilderConfigures`, `Logging.BuilderConfigures` | Add processors, readers, views, or other provider-specific configuration. |
| `Metrics.ViewConfigures`, `Metrics.ExemplarFilterConfigure` | Configure metric views and exemplar filtering. |

Exporter selection is controlled by the exporter modules referenced by the application and each module's `EnabledSignals` option. For example, with both the OTLP and Prometheus.AspNetCore modules referenced, send traces and logs to OTLP and metrics to Prometheus:

```csharp
public override void PreConfigureServices(ServiceConfigurationContext context)
{
    PreConfigure<AbpOpenTelemetryExporterOtlpOptions>(options =>
    {
        options.EnabledSignals = OpenTelemetrySignalKinds.Tracing | OpenTelemetrySignalKinds.Logging;
    });

    PreConfigure<AbpOpenTelemetryExporterPrometheusAspNetCoreOptions>(options =>
    {
        options.ScrapeEndpointPath = "/internal-metrics";
        options.EnabledSignals = OpenTelemetrySignalKinds.Metrics;
    });

    PreConfigure<AbpOpenTelemetryOptions>(options =>
    {
        options.IsEnabled = true;
        options.Resource.ServiceName = "OrderService";

        options.EnableTracing();
        options.EnableMetrics();

        options.AddSource("SharpAbp.Ordering.Application");
        options.AddSource("SharpAbp.Ordering.Domain");
        options.AddMeter("SharpAbp.Ordering");
        options.AddMeter("SharpAbp.Inventory");
    });
}
```

Exporter options also expose code-only delegates:

- OTLP: `ConfigureExporterOptions` (also set through `Configure(...)`), `Tracing.ConfigureExporterOptions`, `Metrics.ConfigureExporterOptions`, and `Logging.ConfigureExporterOptions` through `ConfigureTracing` / `ConfigureMetrics` / `ConfigureLogging`.
- Prometheus.AspNetCore: `PrometheusScrapingEndpointConfigure` replaces the default middleware registration.
- Custom exporters or processors: register them with native `context.Services.AddOpenTelemetry().WithTracing/WithMetrics/WithLogging`, or append to the matching `BuilderConfigures` list.

Delegate members cannot be represented in JSON and therefore have no `appsettings.json` keys.

To disable telemetry while keeping the module dependencies, set `OpenTelemetry:IsEnabled` to `false` (or `options.IsEnabled = false`). All metrics, tracing, and logging registration is skipped.

Additional instrumentation is registered through the builder hooks:

```csharp
PreConfigure<AbpOpenTelemetryOptions>(options =>
{
    options.AddTracingInstrumentation(builder =>
    {
        builder.AddAspNetCoreInstrumentation();
        builder.AddHttpClientInstrumentation();
    });

    options.AddMetricsInstrumentation(builder =>
    {
        builder.AddAspNetCoreInstrumentation();
        builder.AddHttpClientInstrumentation();
    });
});
```

`AddTracingInstrumentation` and `AddMetricsInstrumentation` require the corresponding OpenTelemetry instrumentation packages. Use `ConfigureBuilder` / `PostConfigureBuilder` for lower-level `IOpenTelemetryBuilder` customization, and option-specific delegates such as `Tracing.SamplerConfigure`, `Tracing.BuilderConfigures`, `Metrics.ViewConfigures`, or `Metrics.BuilderConfigures` for advanced setup.

## Manual instrumentation

Automatic instrumentation covers common HTTP, client, and database activity. Add `ActivitySource` spans and `Meter` instruments for business-specific traces and metrics.

### Traces

Use an `ActivitySource` whose name is listed in `Tracing.SourceNames` (or equals `Resource.ServiceName` when `SourceNames` is empty):

```csharp
using System.Diagnostics;

public class OrderAppService : ApplicationService
{
    private static readonly ActivitySource ActivitySource = new("SharpAbp.Ordering.Application");

    public async Task<OrderDto> CreateAsync(CreateOrderInput input)
    {
        using var activity = ActivitySource.StartActivity("Order.Create");

        activity?.SetTag("order.customer_id", input.CustomerId);
        activity?.SetTag("order.item_count", input.Items.Count);
        activity?.SetTag("order.currency", input.Currency);

        try
        {
            var order = await CreateOrderInternalAsync(input);
            activity?.SetTag("order.id", order.Id);
            activity?.SetStatus(ActivityStatusCode.Ok);
            return ObjectMapper.Map<Order, OrderDto>(order);
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            activity?.RecordException(ex);
            throw;
        }
    }
}
```

Break complex operations into child spans when the steps need separate timing or diagnostics:

```csharp
using var activity = ActivitySource.StartActivity("Order.Create");

using (var validateActivity = ActivitySource.StartActivity("Order.Validate"))
{
    await ValidateAsync(input);
}

using (var pricingActivity = ActivitySource.StartActivity("Order.CalculatePrice"))
{
    await CalculatePriceAsync(input);
}

using (var persistActivity = ActivitySource.StartActivity("Order.Persist"))
{
    await SaveAsync(input);
}
```

Tags should describe business context such as keys, tenant, channel, or payment method. Do not record sensitive data, long text bodies, or unbounded high-cardinality values.

### Metrics

Use a `Meter` whose name is listed in `Metrics.MeterNames` (or equals `Resource.ServiceName` when `MeterNames` is empty):

```csharp
using System.Diagnostics.Metrics;

public static class OrderingMetrics
{
    public static readonly Meter Meter = new("SharpAbp.Ordering");

    public static readonly Counter<long> OrderCreatedCounter =
        Meter.CreateCounter<long>("orders.created");

    public static readonly Counter<long> OrderFailedCounter =
        Meter.CreateCounter<long>("orders.failed");

    public static readonly Histogram<double> OrderAmountHistogram =
        Meter.CreateHistogram<double>("orders.amount");

    public static readonly Histogram<double> OrderDurationHistogram =
        Meter.CreateHistogram<double>("orders.duration.ms");
}
```

Record measurements with bounded tags:

```csharp
OrderingMetrics.OrderCreatedCounter.Add(1,
    new KeyValuePair<string, object?>("payment_method", input.PaymentMethod),
    new KeyValuePair<string, object?>("currency", input.Currency));

OrderingMetrics.OrderAmountHistogram.Record(input.TotalAmount,
    new KeyValuePair<string, object?>("currency", input.Currency));
```

Use metrics for aggregate trends such as success/failure counts, request duration, amount distributions, queue length, or job executions. Stable, low-cardinality tags such as `status`, `payment_method`, `currency`, `channel`, and `tenant_type` are safe; avoid user IDs, order IDs, and request IDs as metric tags.

## Naming recommendations

- `Resource.ServiceName`: service-level name, for example `OrderService`.
- `ActivitySource` / `Meter`: module-level names, for example `SharpAbp.Ordering.Application` and `SharpAbp.Ordering`.
- Keep trace tag and metric names consistent across modules; use stable English names and control label cardinality.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| No telemetry at all | `OpenTelemetry:IsEnabled` is `true`, at least one signal is enabled, and the exporter module is in the module dependency chain. |
| Code configuration has no effect on registration | Startup switches and exporter settings must be set in `PreConfigureServices` with `PreConfigure<T>`. `Configure<T>` actions in `ConfigureServices` do not change provider registration. |
| Configuration section seems ignored | The matching exporter module is referenced. A section alone does not activate an exporter. |
| Custom spans are missing | The `ActivitySource` name is in `Tracing:SourceNames`, or it equals `Resource.ServiceName` when the list is empty. |
| Custom metrics are missing | The `Meter` name is in `Metrics:MeterNames`, or it equals `Resource.ServiceName` when the list is empty. |
| OTLP collector returns 404 | For `HttpProtobuf`, `Protocol` is explicit and the endpoint includes the correct path. A shared base `Endpoint` gets `/v1/traces`, `/v1/metrics`, or `/v1/logs` appended; per-signal endpoints are used verbatim. |
| Prometheus endpoint is missing | The Prometheus module is referenced, `Metrics:IsEnabled` is `true`, `EnabledSignals` includes `Metrics`, and `UsePrometheusScrapingEndpoint` is `true` unless a custom callback is supplied. |
| Logs are missing | `Logging:IsEnabled` is `true`, a logging-capable exporter includes `Logging`, and `ClearProviders` did not remove the only intended provider. |
| Telemetry is duplicated | Multiple exporter modules are active for the same signal. Set `EnabledSignals` to `"None"` on the unwanted exporter or remove its module dependency. |
| Configuration changes do not apply at runtime | OpenTelemetry provider and exporter registration is startup configuration; restart the process after changing `IsEnabled`, signal switches, `EnabledSignals`, or exporter endpoints. |
