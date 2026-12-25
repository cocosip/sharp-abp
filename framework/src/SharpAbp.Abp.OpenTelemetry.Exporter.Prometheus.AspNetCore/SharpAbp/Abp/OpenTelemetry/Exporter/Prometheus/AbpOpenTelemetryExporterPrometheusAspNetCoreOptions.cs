using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using System;

namespace SharpAbp.Abp.OpenTelemetry.Exporter.Prometheus
{
    public class AbpOpenTelemetryExporterPrometheusAspNetCoreOptions
    {
        public string? Name { get; set; }

        public OpenTelemetrySignalKinds EnabledSignals { get; set; } = OpenTelemetrySignalKinds.Metrics;

        public string ScrapeEndpointPath { get; set; } = "/metrics";

        public int ScrapeResponseCacheDurationMilliseconds { get; set; }

        public bool UsePrometheusScrapingEndpoint { get; set; } = true;

        public Action<IApplicationBuilder>? PrometheusScrapingEndpointConfigure { get; set; }

        public AbpOpenTelemetryExporterPrometheusAspNetCoreOptions PreConfigure(IConfiguration configuration)
        {
            configuration.GetSection("OpenTelemetryExporters:PrometheusAspNetCore").Bind(this);

            return this;
        }
    }
}
