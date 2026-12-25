using Microsoft.Extensions.Configuration;
using OpenTelemetry.Exporter;

namespace SharpAbp.Abp.OpenTelemetry.Exporter.Console
{
    public class AbpOpenTelemetryExporterConsoleOptions
    {
        public string? Name { get; set; }

        public OpenTelemetrySignalKinds EnabledSignals { get; set; } = OpenTelemetrySignalKinds.All;

        public ConsoleExporterOutputTargets Targets { get; set; } = ConsoleExporterOutputTargets.Console;

        public AbpOpenTelemetryExporterConsoleOptions PreConfigure(IConfiguration configuration)
        {
            configuration.GetSection("OpenTelemetryExporters:Console").Bind(this);
            return this;
        }
    }
}
