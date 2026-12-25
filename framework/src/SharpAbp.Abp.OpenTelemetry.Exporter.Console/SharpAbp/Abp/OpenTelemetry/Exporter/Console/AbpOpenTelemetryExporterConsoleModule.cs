using global::OpenTelemetry.Logs;
using global::OpenTelemetry.Metrics;
using global::OpenTelemetry.Trace;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using System;
using System.Threading.Tasks;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace SharpAbp.Abp.OpenTelemetry.Exporter.Console
{
    [DependsOn(
        typeof(AbpOpenTelemetryModule)
        )]
    public class AbpOpenTelemetryExporterConsoleModule : AbpModule
    {
        public override void PreConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => PreConfigureServicesAsync(context));
        }

        public override Task PreConfigureServicesAsync(ServiceConfigurationContext context)
        {
            var configuration = context.Services.GetConfiguration();

            PreConfigure<AbpOpenTelemetryExporterConsoleOptions>(options =>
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
            var preConfigureActions = context.Services.GetPreConfigureActions<AbpOpenTelemetryExporterConsoleOptions>();
            Configure<AbpOpenTelemetryExporterConsoleOptions>(options =>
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

            var action = new Action<ConsoleExporterOptions>(options =>
            {
                options.Targets = exporterOptions.Targets;
            });

            if (openTelemetryOptions.Tracing.IsEnabled &&
                exporterOptions.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Tracing))
            {
                context.Services.AddOpenTelemetry().WithTracing(builder =>
                {
                    builder.AddConsoleExporter(exporterOptions.Name, action);
                });
            }

            if (openTelemetryOptions.Metrics.IsEnabled &&
                exporterOptions.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Metrics))
            {
                context.Services.AddOpenTelemetry().WithMetrics(builder =>
                {
                    builder.AddConsoleExporter(exporterOptions.Name, action);
                });
            }

            if (openTelemetryOptions.Logging.IsEnabled &&
                exporterOptions.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Logging))
            {
                context.Services.AddOpenTelemetry().WithLogging(
                    configureBuilder: null,
                    configureOptions: options =>
                    {
                        options.AddConsoleExporter(action);
                    });
            }

            return Task.CompletedTask;
        }

    }
}
