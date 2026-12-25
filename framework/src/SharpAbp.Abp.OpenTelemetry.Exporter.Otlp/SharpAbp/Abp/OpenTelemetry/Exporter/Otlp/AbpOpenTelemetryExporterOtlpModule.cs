using global::OpenTelemetry.Logs;
using global::OpenTelemetry.Metrics;
using global::OpenTelemetry.Trace;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.Tasks;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace SharpAbp.Abp.OpenTelemetry.Exporter.Otlp
{
    [DependsOn(typeof(AbpOpenTelemetryModule))]
    public class AbpOpenTelemetryExporterOtlpModule : AbpModule
    {
        public override void PreConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => PreConfigureServicesAsync(context));
        }

        public override Task PreConfigureServicesAsync(ServiceConfigurationContext context)
        {
            var configuration = context.Services.GetConfiguration();

            PreConfigure<AbpOpenTelemetryExporterOtlpOptions>(options =>
            {
                options.PreConfigure(configuration);
            });

            return Task.CompletedTask;
        }

        public override void ConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => ConfigureServicesAsync(context));
        }

        public override Task ConfigureServicesAsync(ServiceConfigurationContext context)
        {
            var preConfigureActions = context.Services.GetPreConfigureActions<AbpOpenTelemetryExporterOtlpOptions>();
            Configure<AbpOpenTelemetryExporterOtlpOptions>(options =>
            {
                foreach (var preConfigureAction in preConfigureActions)
                {
                    preConfigureAction(options);
                }
            });

            var exporterOptions = preConfigureActions.Configure();
            var openTelemetryOptions = context.Services.ExecutePreConfiguredActions<AbpOpenTelemetryOptions>();
            if (!openTelemetryOptions.IsEnabled)
            {
                return Task.CompletedTask;
            }

            if (openTelemetryOptions.Tracing.IsEnabled &&
                exporterOptions.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Tracing))
            {
                context.Services.AddOpenTelemetry().WithTracing(builder =>
                {
                    builder.AddOtlpExporter(exporterOptions.Name, otlpOptions =>
                    {
                        exporterOptions.ApplyTo(otlpOptions, exporterOptions.Tracing, "/v1/traces");
                    });
                });
            }

            if (openTelemetryOptions.Metrics.IsEnabled &&
                exporterOptions.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Metrics))
            {
                context.Services.AddOpenTelemetry().WithMetrics(builder =>
                {
                    builder.AddOtlpExporter(exporterOptions.Name, otlpOptions =>
                    {
                        exporterOptions.ApplyTo(otlpOptions, exporterOptions.Metrics, "/v1/metrics");
                    });
                });
            }

            if (openTelemetryOptions.Logging.IsEnabled &&
                exporterOptions.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Logging))
            {
                context.Services.AddOpenTelemetry().WithLogging(
                    configureBuilder: null,
                    configureOptions: options =>
                    {
                        options.AddOtlpExporter(exporterOptions.Name, (otlpOptions, _) =>
                        {
                            exporterOptions.ApplyTo(otlpOptions, exporterOptions.Logging, "/v1/logs");
                        });
                    });
            }

            return Task.CompletedTask;
        }
    }
}
