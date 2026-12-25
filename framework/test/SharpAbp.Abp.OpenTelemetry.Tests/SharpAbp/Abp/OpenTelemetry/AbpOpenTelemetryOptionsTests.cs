using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using Xunit;

namespace SharpAbp.Abp.OpenTelemetry
{
    public class AbpOpenTelemetryOptionsTests
    {
        [Fact]
        public void PreConfigure_ShouldBind_NewSignalConfiguration()
        {
            var configuration = BuildConfiguration(new Dictionary<string, string?>
            {
                ["OpenTelemetry:IsEnabled"] = "true",
                ["OpenTelemetry:Resource:ServiceName"] = "orders-service",
                ["OpenTelemetry:Tracing:IsEnabled"] = "true",
                ["OpenTelemetry:Tracing:SourceNames:0"] = "orders-service",
                ["OpenTelemetry:Metrics:IsEnabled"] = "true",
                ["OpenTelemetry:Metrics:MeterNames:0"] = "orders-meter",
                ["OpenTelemetry:Logging:IsEnabled"] = "true",
                ["OpenTelemetry:Logging:IncludeFormattedMessage"] = "true",
                ["OpenTelemetry:Logging:IncludeScopes"] = "true",
                ["OpenTelemetry:Logging:ParseStateValues"] = "true"
            });

            var options = new AbpOpenTelemetryOptions().PreConfigure(configuration);

            Assert.True(options.IsEnabled);
            Assert.Equal("orders-service", options.Resource.ServiceName);
            Assert.True(options.Tracing.IsEnabled);
            Assert.Equal(["orders-service"], options.Tracing.SourceNames);
            Assert.True(options.Metrics.IsEnabled);
            Assert.Equal(["orders-meter"], options.Metrics.MeterNames);
            Assert.True(options.Logging.IsEnabled);
            Assert.True(options.Logging.IncludeFormattedMessage);
            Assert.True(options.Logging.IncludeScopes);
            Assert.True(options.Logging.ParseStateValues);
        }

        [Fact]
        public void PreConfigure_ShouldAllow_Omitting_SourceNames_And_MeterNames()
        {
            var configuration = BuildConfiguration(new Dictionary<string, string?>
            {
                ["OpenTelemetry:Resource:ServiceName"] = "orders-service",
                ["OpenTelemetry:Tracing:IsEnabled"] = "true",
                ["OpenTelemetry:Metrics:IsEnabled"] = "true",
            });

            var options = new AbpOpenTelemetryOptions().PreConfigure(configuration);

            Assert.True(options.Tracing.IsEnabled);
            Assert.Empty(options.Tracing.SourceNames);
            Assert.True(options.Metrics.IsEnabled);
            Assert.Empty(options.Metrics.MeterNames);
        }

        [Fact]
        public void ConfigureLogging_ShouldUpdate_LoggingOptions()
        {
            var options = new AbpOpenTelemetryOptions();

            options.ConfigureLogging(
                includeFormattedMessage: false,
                includeScopes: false,
                parseStateValues: false,
                clearProviders: true);

            Assert.True(options.Logging.IsEnabled);
            Assert.False(options.Logging.IncludeFormattedMessage);
            Assert.False(options.Logging.IncludeScopes);
            Assert.False(options.Logging.ParseStateValues);
            Assert.True(options.Logging.ClearProviders);
        }

        [Fact]
        public void CodeConfiguration_ShouldOverride_BoundConfiguration()
        {
            var configuration = BuildConfiguration(new Dictionary<string, string?>
            {
                ["OpenTelemetry:IsEnabled"] = "false",
                ["OpenTelemetry:Resource:ServiceName"] = "config-service",
                ["OpenTelemetry:Tracing:IsEnabled"] = "false"
            });

            var options = new AbpOpenTelemetryOptions().PreConfigure(configuration);
            options.IsEnabled = true;
            options.Resource.ServiceName = "code-service";
            options.Tracing.IsEnabled = true;

            Assert.True(options.IsEnabled);
            Assert.Equal("code-service", options.Resource.ServiceName);
            Assert.True(options.Tracing.IsEnabled);
        }

        private static IConfiguration BuildConfiguration(Dictionary<string, string?> values)
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(values)
                .Build();
        }
    }
}
