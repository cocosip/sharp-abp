using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using Xunit;

namespace SharpAbp.Abp.OpenTelemetry.Exporter.Console
{
    public class AbpOpenTelemetryExporterConsoleOptionsTests
    {
        [Fact]
        public void Defaults_Should_Match_Console_Exporter_Defaults()
        {
            var options = new AbpOpenTelemetryExporterConsoleOptions();

            Assert.Equal(OpenTelemetrySignalKinds.All, options.EnabledSignals);
            Assert.Equal(global::OpenTelemetry.Exporter.ConsoleExporterOutputTargets.Console, options.Targets);
        }

        [Fact]
        public void PreConfigure_ShouldBind_EnabledSignals()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["OpenTelemetryExporters:Console:EnabledSignals"] = "Tracing, Logging",
                    ["OpenTelemetryExporters:Console:Targets"] = "Debug"
                })
                .Build();

            var options = new AbpOpenTelemetryExporterConsoleOptions().PreConfigure(configuration);

            Assert.True(options.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Tracing));
            Assert.True(options.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Logging));
            Assert.False(options.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Metrics));
            Assert.Equal(global::OpenTelemetry.Exporter.ConsoleExporterOutputTargets.Debug, options.Targets);
        }
    }
}
