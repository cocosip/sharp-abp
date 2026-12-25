using Microsoft.Extensions.Configuration;
using OpenTelemetry.Exporter;
using System;
using System.Collections.Generic;
using Xunit;

namespace SharpAbp.Abp.OpenTelemetry.Exporter.Otlp
{
    public class AbpOpenTelemetryExporterOtlpOptionsTests
    {
        [Fact]
        public void PreConfigure_ShouldBind_SharedAndSignalSpecific_OtlpSettings()
        {
            var configuration = BuildConfiguration(new Dictionary<string, string?>
            {
                ["OpenTelemetryExporters:Otlp:Name"] = "otlp",
                ["OpenTelemetryExporters:Otlp:EnabledSignals"] = "Tracing, Logging",
                ["OpenTelemetryExporters:Otlp:Endpoint"] = "http://localhost:4318",
                ["OpenTelemetryExporters:Otlp:Headers"] = "api-key=test",
                ["OpenTelemetryExporters:Otlp:TimeoutMilliseconds"] = "10000",
                ["OpenTelemetryExporters:Otlp:Protocol"] = "HttpProtobuf",
                ["OpenTelemetryExporters:Otlp:Tracing:Endpoint"] = "http://localhost:4318/v1/traces",
                ["OpenTelemetryExporters:Otlp:Logging:TimeoutMilliseconds"] = "5000"
            });

            var options = new AbpOpenTelemetryExporterOtlpOptions().PreConfigure(configuration);

            Assert.Equal("otlp", options.Name);
            Assert.True(options.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Tracing));
            Assert.True(options.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Logging));
            Assert.False(options.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Metrics));
            Assert.Equal("http://localhost:4318", options.Endpoint);
            Assert.Equal("api-key=test", options.Headers);
            Assert.Equal(10000, options.TimeoutMilliseconds);
            Assert.Equal(global::OpenTelemetry.Exporter.OtlpExportProtocol.HttpProtobuf, options.Protocol);
            Assert.Equal("http://localhost:4318/v1/traces", options.Tracing.Endpoint);
            Assert.Equal(5000, options.Logging.TimeoutMilliseconds);
            Assert.Null(options.Metrics.Endpoint);

            var exporterOptions = new OtlpExporterOptions
            {
                Protocol = OtlpExportProtocol.Grpc,
                TimeoutMilliseconds = 1
            };
            options.ApplyTo(exporterOptions, options.Tracing, "/v1/traces");

            Assert.Equal(OtlpExportProtocol.HttpProtobuf, exporterOptions.Protocol);
            Assert.Equal(10000, exporterOptions.TimeoutMilliseconds);
        }

        [Fact]
        public void ApplyTo_Should_Preserve_Native_Defaults_When_Transport_Options_Are_Not_Configured()
        {
            var exporterOptions = new OtlpExporterOptions
            {
                Protocol = OtlpExportProtocol.Grpc,
                TimeoutMilliseconds = 2500
            };
            var options = new AbpOpenTelemetryExporterOtlpOptions();

            options.ApplyTo(exporterOptions, options.Tracing, "/v1/traces");

            Assert.Equal(OtlpExportProtocol.Grpc, exporterOptions.Protocol);
            Assert.Equal(2500, exporterOptions.TimeoutMilliseconds);
        }

        [Theory]
        [InlineData("/v1/traces")]
        [InlineData("/v1/metrics")]
        [InlineData("/v1/logs")]
        public void ApplyTo_Should_Append_Signal_Path_When_Using_Shared_Http_Endpoint(string signalPath)
        {
            var exporterOptions = new OtlpExporterOptions();
            var options = new AbpOpenTelemetryExporterOtlpOptions
            {
                Endpoint = "http://localhost:4318/collector",
                Protocol = OtlpExportProtocol.HttpProtobuf
            };

            options.ApplyTo(exporterOptions, options.Tracing, signalPath);

            Assert.Equal("http://localhost:4318/collector" + signalPath, exporterOptions.Endpoint.ToString());
        }

        [Fact]
        public void ApplyTo_Should_Keep_Signal_Specific_Or_Delegate_Endpoint_Unchanged()
        {
            var signalOptions = new AbpOpenTelemetryExporterOtlpOptions();
            signalOptions.Tracing.Endpoint = "http://localhost:4318/custom/traces";
            var exporterOptions = new OtlpExporterOptions();

            signalOptions.ApplyTo(exporterOptions, signalOptions.Tracing, "/v1/traces");

            Assert.Equal("http://localhost:4318/custom/traces", exporterOptions.Endpoint.ToString());

            var delegateOptions = new AbpOpenTelemetryExporterOtlpOptions
            {
                Endpoint = "http://localhost:4318",
                Protocol = OtlpExportProtocol.HttpProtobuf,
                ConfigureExporterOptions = options => options.Endpoint = new Uri("http://localhost:4318/custom")
            };
            var delegateExporterOptions = new OtlpExporterOptions();

            delegateOptions.ApplyTo(delegateExporterOptions, delegateOptions.Tracing, "/v1/traces");

            Assert.Equal("http://localhost:4318/custom", delegateExporterOptions.Endpoint.ToString());
        }

        [Fact]
        public void ApplyTo_Should_Keep_Signal_Specific_Endpoint_Unchanged_When_It_Equals_Shared_Endpoint()
        {
            var options = new AbpOpenTelemetryExporterOtlpOptions
            {
                Endpoint = "http://localhost:4318",
                Protocol = OtlpExportProtocol.HttpProtobuf
            };
            options.Tracing.Endpoint = "http://localhost:4318";
            var exporterOptions = new OtlpExporterOptions();

            options.ApplyTo(exporterOptions, options.Tracing, "/v1/traces");

            Assert.Equal("http://localhost:4318/", exporterOptions.Endpoint.ToString());
        }

        [Fact]
        public void ApplyTo_Should_Keep_Delegate_Endpoint_Unchanged_When_It_Equals_Shared_Endpoint()
        {
            var options = new AbpOpenTelemetryExporterOtlpOptions
            {
                Endpoint = "http://localhost:4318",
                Protocol = OtlpExportProtocol.HttpProtobuf,
                ConfigureExporterOptions = exporterOptions =>
                {
                    exporterOptions.Endpoint = new Uri("http://localhost:4318");
                }
            };
            var exporterOptions = new OtlpExporterOptions();

            options.ApplyTo(exporterOptions, options.Tracing, "/v1/traces");

            Assert.Equal("http://localhost:4318/", exporterOptions.Endpoint.ToString());
        }

        [Fact]
        public void ApplyTo_Should_Apply_Explicit_Transport_Overrides()
        {
            var exporterOptions = new OtlpExporterOptions
            {
                Protocol = OtlpExportProtocol.Grpc,
                TimeoutMilliseconds = 2500
            };
            var options = new AbpOpenTelemetryExporterOtlpOptions
            {
                Protocol = OtlpExportProtocol.HttpProtobuf,
                TimeoutMilliseconds = 5000
            };

            options.ApplyTo(exporterOptions, options.Metrics, "/v1/metrics");

            Assert.Equal(OtlpExportProtocol.HttpProtobuf, exporterOptions.Protocol);
            Assert.Equal(5000, exporterOptions.TimeoutMilliseconds);
        }

        private static IConfiguration BuildConfiguration(Dictionary<string, string?> values)
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(values)
                .Build();
        }
    }
}
