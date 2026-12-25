# Observability

`SharpAbp.Abp.OpenTelemetry` integrates OpenTelemetry with ABP. The core module configures resources, traces, metrics, and logs; exporter modules add OTLP, Console, or Prometheus export.

- `SharpAbp.Abp.OpenTelemetry.Abstractions`: option models, exporter names, and signal kinds.
- `SharpAbp.Abp.OpenTelemetry`: option binding and OpenTelemetry registration.
- `SharpAbp.Abp.OpenTelemetry.Exporter.Otlp`, `.Console`, `.Prometheus.AspNetCore`, `.Prometheus.HttpListener`: exporter modules.

A complete configuration sample is available in [OpenTelemetry.appsettings.example.json](OpenTelemetry.appsettings.example.json).

## Installation

```bash
dotnet add package SharpAbp.Abp.OpenTelemetry
dotnet add package SharpAbp.Abp.OpenTelemetry.Abstractions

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

`AbpOpenTelemetryModule` registers OpenTelemetry only when `OpenTelemetry:Resource:IsEnabled` is `true` (or `AbpOpenTelemetryOptions.Resource.IsEnabled` is set in code). Exporter modules depend on the core module and register an exporter under its `OpenTelemetryExporterNames` value.

## Configuration model

Configuration is split into two sections:

- `OpenTelemetry`: `Resource`, `Tracing`, `Metrics`, and `Logging`.
- `OpenTelemetryExporters`: `Otlp`, `Console`, `PrometheusAspNetCore`, and `PrometheusHttpListener`.

### Resource

The `OpenTelemetry:Resource` section configures the OpenTelemetry resource:

| Key | Description |
| --- | --- |
| `IsEnabled` | Enables OpenTelemetry registration. |
| `ServiceName` | Logical service name. Falls back to the application name, then `SharpAbp`. |
| `ServiceNamespace` | Optional service namespace. |
| `ServiceVersion` | Optional service version. |
| `AutoGenerateServiceInstanceId` | Generates a service instance ID when one is not supplied. |
| `ServiceInstanceId` | Explicit service instance ID. |

### Tracing and metrics

The `OpenTelemetry:Tracing` and `OpenTelemetry:Metrics` sections control signal registration:

| Key | Description |
| --- | --- |
| `IsEnabled` | Enables traces or metrics. |
| `ExporterName` | Registered exporter name for the signal, for example `Otlp`, `Console`, `PrometheusAspNetCore`, or `PrometheusHttpListener`. |
| `SourceNames` | `ActivitySource` names to collect (tracing only). Defaults to `Resource.ServiceName` when empty. |
| `MeterNames` | `Meter` names to collect (metrics only). Defaults to `Resource.ServiceName` when empty. |

`SourceNames` must match the `ActivitySource` names used by your code, not the service name unless they are the same. Likewise, `MeterNames` must match the `Meter` names in your code.

### Logging

The `OpenTelemetry:Logging` section configures OpenTelemetry logging:

| Key | Description |
| --- | --- |
| `IsEnabled` | Enables OpenTelemetry logging. |
| `ExporterName` | Registered exporter name. |
| `ClearProviders` | Clears existing logging providers before adding OpenTelemetry. |
| `IncludeFormattedMessage` | Includes the formatted log message. |
| `IncludeScopes` | Includes log scopes. |
| `ParseStateValues` | Parses structured state values. |

### Exporters

`OpenTelemetryExporters:Otlp` configures the OTLP exporter:

| Key | Description |
| --- | --- |
| `Name` | Optional exporter name passed to the OpenTelemetry OTLP exporter. |
| `Endpoint` | OTLP endpoint, for example `http://otel-collector:4318`. |
| `Headers` | Optional exporter headers. |
| `TimeoutMilliseconds` | Export timeout. Defaults to `10000`. |
| `Protocol` | OTLP protocol. Defaults to `HttpProtobuf`. |
| `Tracing`, `Metrics`, `Logging` | Optional per-signal `Endpoint`, `Headers`, `TimeoutMilliseconds`, and `Protocol` overrides. |

An OpenTelemetry Collector is not a separate exporter type: point the OTLP endpoint at the collector or at a backend. Per-signal endpoints can be used when the collector receives traces, metrics, and logs on separate paths:

```json
{
  "OpenTelemetry": {
    "Resource": {
      "IsEnabled": true,
      "ServiceName": "MyApplication"
    },
    "Tracing": {
      "IsEnabled": true,
      "ExporterName": "Otlp"
    },
    "Metrics": {
      "IsEnabled": true,
      "ExporterName": "Otlp"
    },
    "Logging": {
      "IsEnabled": true,
      "ExporterName": "Otlp",
      "IncludeFormattedMessage": true,
      "IncludeScopes": true,
      "ParseStateValues": true
    }
  },
  "OpenTelemetryExporters": {
    "Otlp": {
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

`OpenTelemetryExporters:Console` supports `Name` and `Targets` (`ConsoleExporterOutputTargets`).

`OpenTelemetryExporters:PrometheusAspNetCore` exposes metrics through ASP.NET Core middleware:

| Key | Description |
| --- | --- |
| `Name` | Optional exporter name. |
| `ScrapeEndpointPath` | Scrape path. Defaults to `/metrics`. |
| `ScrapeResponseCacheDurationMilliseconds` | Response cache duration. Defaults to `0`. |
| `UsePrometheusScrapingEndpoint` | Registers the default scraping endpoint middleware. Defaults to `true`. |

The endpoint is registered only when `Metrics.IsEnabled` is `true` and `Metrics.ExporterName` is `PrometheusAspNetCore`. When `PrometheusScrapingEndpointConfigure` is supplied in code, it replaces the default endpoint registration:

```json
{
  "OpenTelemetry": {
    "Resource": {
      "IsEnabled": true,
      "ServiceName": "MyApplication"
    },
    "Metrics": {
      "IsEnabled": true,
      "ExporterName": "PrometheusAspNetCore"
    }
  },
  "OpenTelemetryExporters": {
    "PrometheusAspNetCore": {
      "Name": "prometheus-aspnetcore",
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
| `ScrapeEndpointPath` | Scrape path. Defaults to `/metrics`. |
| `Host` | Listener host. Defaults to `localhost`; must be non-empty. |
| `Port` | Listener port. Defaults to `9464`; must be between `1` and `65535`. |

```json
{
  "OpenTelemetry": {
    "Resource": {
      "IsEnabled": true,
      "ServiceName": "MyApplication"
    },
    "Metrics": {
      "IsEnabled": true,
      "ExporterName": "PrometheusHttpListener"
    }
  },
  "OpenTelemetryExporters": {
    "PrometheusHttpListener": {
      "Name": "prometheus-httplistener",
      "ScrapeEndpointPath": "/metrics",
      "Host": "localhost",
      "Port": 9464
    }
  }
}
```

Use `PrometheusAspNetCore` for ASP.NET Core applications and `PrometheusHttpListener` for standalone processes. Enable only the metrics exporters your process actually needs.

## Code configuration

Configure options in `PreConfigureServices` with `PreConfigure<AbpOpenTelemetryOptions>`:

```csharp
public override void PreConfigureServices(ServiceConfigurationContext context)
{
    PreConfigure<AbpOpenTelemetryOptions>(options =>
    {
        options.Resource.ServiceName = "OrderService";
        options.Resource.ServiceVersion = "1.0.0";

        options.EnableTracing("SharpAbp.Ordering.Application", "SharpAbp.Ordering.Domain");
        options.EnableMetrics("SharpAbp.Ordering", "SharpAbp.Inventory");

        options.UseOtlpExporter();
        options.ConfigureLogging(
            includeFormattedMessage: true,
            includeScopes: true,
            parseStateValues: true);
    });
}
```

`UseOtlpExporter()` selects OTLP for tracing, metrics, and logging. Use `UseOtlpExporter(OpenTelemetrySignalKinds.Tracing)` or `UseExporter(name, signalKinds)` to select specific signals. Individual entries can be appended instead of replaced:

```csharp
public override void PreConfigureServices(ServiceConfigurationContext context)
{
    PreConfigure<AbpOpenTelemetryOptions>(options =>
    {
        options.Resource.ServiceName = "OrderService";

        options.EnableTracing();
        options.EnableMetrics();

        options.AddSource("SharpAbp.Ordering.Application");
        options.AddSource("SharpAbp.Ordering.Domain");
        options.AddMeter("SharpAbp.Ordering");
        options.AddMeter("SharpAbp.Inventory");

        options.Tracing.ExporterName = OpenTelemetryExporterNames.Otlp;
        options.Metrics.ExporterName = OpenTelemetryExporterNames.PrometheusAspNetCore;
        options.Logging.ExporterName = OpenTelemetryExporterNames.Otlp;
    });
}
```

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
