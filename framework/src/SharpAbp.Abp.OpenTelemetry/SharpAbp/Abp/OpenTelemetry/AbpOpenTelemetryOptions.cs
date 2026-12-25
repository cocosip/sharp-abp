using Microsoft.Extensions.Configuration;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SharpAbp.Abp.OpenTelemetry
{
    public class AbpOpenTelemetryOptions
    {
        public bool IsEnabled { get; set; }

        public AbpOpenTelemetryResourceOptions Resource { get; set; }

        public AbpOpenTelemetryTracingOptions Tracing { get; set; }

        public AbpOpenTelemetryMetricsOptions Metrics { get; set; }

        public AbpOpenTelemetryLoggingOptions Logging { get; set; }

        public List<Action<IOpenTelemetryBuilder>> OpenTelemetryBuilderPreConfigures { get; set; }

        public List<Action<IOpenTelemetryBuilder>> OpenTelemetryBuilderPostConfigures { get; set; }

        public AbpOpenTelemetryOptions()
        {
            Resource = new AbpOpenTelemetryResourceOptions();
            Tracing = new AbpOpenTelemetryTracingOptions();
            Metrics = new AbpOpenTelemetryMetricsOptions();
            Logging = new AbpOpenTelemetryLoggingOptions();

            OpenTelemetryBuilderPreConfigures = [];
            OpenTelemetryBuilderPostConfigures = [];

        }

        public AbpOpenTelemetryOptions PreConfigure(IConfiguration configuration)
        {
            ApplyNewConfiguration(configuration);
            return this;
        }

        private void ApplyNewConfiguration(IConfiguration configuration)
        {
            var section = configuration.GetSection("OpenTelemetry");

            var isEnabled = section.GetValue<bool?>("IsEnabled");
            if (isEnabled.HasValue)
            {
                IsEnabled = isEnabled.Value;
            }

            section.GetSection("Resource").Bind(Resource);
            section.GetSection("Tracing").Bind(Tracing);
            section.GetSection("Metrics").Bind(Metrics);
            section.GetSection("Logging").Bind(Logging);
        }

        public AbpOpenTelemetryOptions EnableTracing(params string[] sourceNames)
        {
            Tracing.IsEnabled = true;
            foreach (var sourceName in sourceNames.Where(x => !string.IsNullOrWhiteSpace(x)))
            {
                AddSource(sourceName);
            }

            return this;
        }

        public AbpOpenTelemetryOptions EnableMetrics(params string[] meterNames)
        {
            Metrics.IsEnabled = true;
            foreach (var meterName in meterNames.Where(x => !string.IsNullOrWhiteSpace(x)))
            {
                AddMeter(meterName);
            }

            return this;
        }

        public AbpOpenTelemetryOptions EnableLogging(bool clearProviders = false)
        {
            Logging.IsEnabled = true;
            Logging.ClearProviders = clearProviders;
            return this;
        }

        public AbpOpenTelemetryOptions AddSource(string sourceName)
        {
            if (Tracing.SourceNames.All(x => !string.Equals(x, sourceName, StringComparison.OrdinalIgnoreCase)))
            {
                Tracing.SourceNames.Add(sourceName);
            }

            return this;
        }

        public AbpOpenTelemetryOptions AddMeter(string meterName)
        {
            if (Metrics.MeterNames.All(x => !string.Equals(x, meterName, StringComparison.OrdinalIgnoreCase)))
            {
                Metrics.MeterNames.Add(meterName);
            }

            return this;
        }

        public AbpOpenTelemetryOptions AddTracingInstrumentation(Action<TracerProviderBuilder> configure)
        {
            Tracing.InstrumentationConfigures.Add(configure);
            return this;
        }

        public AbpOpenTelemetryOptions AddMetricsInstrumentation(Action<MeterProviderBuilder> configure)
        {
            Metrics.InstrumentationConfigures.Add(configure);
            return this;
        }

        public AbpOpenTelemetryOptions ConfigureBuilder(Action<IOpenTelemetryBuilder> configure)
        {
            OpenTelemetryBuilderPreConfigures.Add(configure);
            return this;
        }

        public AbpOpenTelemetryOptions PostConfigureBuilder(Action<IOpenTelemetryBuilder> configure)
        {
            OpenTelemetryBuilderPostConfigures.Add(configure);
            return this;
        }
    }
}
