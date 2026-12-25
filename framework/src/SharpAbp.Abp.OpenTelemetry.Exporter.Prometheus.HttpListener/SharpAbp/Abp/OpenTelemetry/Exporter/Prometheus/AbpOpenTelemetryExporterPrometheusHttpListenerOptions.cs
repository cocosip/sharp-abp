using Microsoft.Extensions.Configuration;

namespace SharpAbp.Abp.OpenTelemetry.Exporter.Prometheus
{
    public class AbpOpenTelemetryExporterPrometheusHttpListenerOptions
    {
        public string? Name { get; set; }

        public OpenTelemetrySignalKinds EnabledSignals { get; set; } = OpenTelemetrySignalKinds.Metrics;

        public string? ScrapeEndpointPath { get; set; } = "/metrics";

        public string Host { get; set; } = "localhost";

        public int Port { get; set; } = 9464;

        public AbpOpenTelemetryExporterPrometheusHttpListenerOptions PreConfigure(IConfiguration configuration)
        {
            configuration.GetSection("OpenTelemetryExporters:PrometheusHttpListener").Bind(this);

            return this;
        }
    }
}
