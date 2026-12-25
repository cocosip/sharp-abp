using Microsoft.Extensions.Configuration;
using OpenTelemetry.Exporter;
using System;

namespace SharpAbp.Abp.OpenTelemetry.Exporter.Otlp
{
    public class AbpOpenTelemetryExporterOtlpOptions
    {
        private int _timeoutMilliseconds = 10000;
        private bool _timeoutMillisecondsConfigured;
        private OtlpExportProtocol _protocol = OtlpExportProtocol.HttpProtobuf;
        private bool _protocolConfigured;

        public string? Name { get; set; }

        public OpenTelemetrySignalKinds EnabledSignals { get; set; } = OpenTelemetrySignalKinds.All;

        public string? Endpoint { get; set; }

        public string? Headers { get; set; }

        public int TimeoutMilliseconds
        {
            get => _timeoutMilliseconds;
            set
            {
                _timeoutMilliseconds = value;
                _timeoutMillisecondsConfigured = true;
            }
        }

        public OtlpExportProtocol Protocol
        {
            get => _protocol;
            set
            {
                _protocol = value;
                _protocolConfigured = true;
            }
        }

        public Action<OtlpExporterOptions>? ConfigureExporterOptions { get; set; }

        public AbpOpenTelemetryOtlpSignalOptions Tracing { get; set; }

        public AbpOpenTelemetryOtlpSignalOptions Metrics { get; set; }

        public AbpOpenTelemetryOtlpSignalOptions Logging { get; set; }

        public AbpOpenTelemetryExporterOtlpOptions()
        {
            Tracing = new AbpOpenTelemetryOtlpSignalOptions();
            Metrics = new AbpOpenTelemetryOtlpSignalOptions();
            Logging = new AbpOpenTelemetryOtlpSignalOptions();
        }

        public AbpOpenTelemetryExporterOtlpOptions PreConfigure(IConfiguration configuration)
        {
            configuration.GetSection("OpenTelemetryExporters:Otlp").Bind(this);

            return this;
        }

        public AbpOpenTelemetryExporterOtlpOptions Configure(Action<OtlpExporterOptions> configureExporterOptions)
        {
            ConfigureExporterOptions = configureExporterOptions;
            return this;
        }

        public AbpOpenTelemetryExporterOtlpOptions ConfigureTracing(Action<AbpOpenTelemetryOtlpSignalOptions> configure)
        {
            configure(Tracing);
            return this;
        }

        public AbpOpenTelemetryExporterOtlpOptions ConfigureMetrics(Action<AbpOpenTelemetryOtlpSignalOptions> configure)
        {
            configure(Metrics);
            return this;
        }

        public AbpOpenTelemetryExporterOtlpOptions ConfigureLogging(Action<AbpOpenTelemetryOtlpSignalOptions> configure)
        {
            configure(Logging);
            return this;
        }

        internal void ApplyTo(
            OtlpExporterOptions exporterOptions,
            AbpOpenTelemetryOtlpSignalOptions? signalOptions,
            string signalPath)
        {
            Uri? sharedEndpoint = null;
            if (!string.IsNullOrWhiteSpace(Endpoint))
            {
                sharedEndpoint = new Uri(Endpoint);
                exporterOptions.Endpoint = sharedEndpoint;
            }

            if (!string.IsNullOrWhiteSpace(Headers))
            {
                exporterOptions.Headers = Headers;
            }

            if (_timeoutMillisecondsConfigured)
            {
                exporterOptions.TimeoutMilliseconds = TimeoutMilliseconds;
            }

            if (_protocolConfigured)
            {
                exporterOptions.Protocol = Protocol;
            }

            ConfigureExporterOptions?.Invoke(exporterOptions);
            signalOptions?.ApplyTo(exporterOptions);

            if (sharedEndpoint != null &&
                exporterOptions.Protocol == OtlpExportProtocol.HttpProtobuf &&
                ReferenceEquals(exporterOptions.Endpoint, sharedEndpoint))
            {
                exporterOptions.Endpoint = AppendSignalPath(sharedEndpoint, signalPath);
            }
        }

        private static Uri AppendSignalPath(Uri endpoint, string signalPath)
        {
            var path = "/" + signalPath.Trim('/');
            var existingPath = endpoint.AbsolutePath.TrimEnd('/');

            if (existingPath.EndsWith(path, StringComparison.OrdinalIgnoreCase))
            {
                return endpoint;
            }

            var builder = new UriBuilder(endpoint)
            {
                Path = existingPath + path
            };

            return builder.Uri;
        }
    }
}
