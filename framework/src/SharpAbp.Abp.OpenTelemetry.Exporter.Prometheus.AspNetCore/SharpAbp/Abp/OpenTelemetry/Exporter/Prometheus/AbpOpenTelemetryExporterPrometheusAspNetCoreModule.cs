using global::OpenTelemetry.Exporter;
using global::OpenTelemetry.Metrics;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.AspNetCore;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace SharpAbp.Abp.OpenTelemetry.Exporter.Prometheus
{
    [DependsOn(typeof(AbpOpenTelemetryModule), typeof(AbpAspNetCoreModule))]
    public class AbpOpenTelemetryExporterPrometheusAspNetCoreModule : AbpModule
    {
        private AbpOpenTelemetryExporterPrometheusAspNetCoreOptions? _exporterOptions;

        public override void PreConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => PreConfigureServicesAsync(context));
        }

        public override Task PreConfigureServicesAsync(ServiceConfigurationContext context)
        {
            var configuration = context.Services.GetConfiguration();

            PreConfigure<AbpOpenTelemetryExporterPrometheusAspNetCoreOptions>(options =>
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
            var preConfigureActions = context.Services.GetPreConfigureActions<AbpOpenTelemetryExporterPrometheusAspNetCoreOptions>();
            Configure<AbpOpenTelemetryExporterPrometheusAspNetCoreOptions>(options =>
            {
                foreach (var preConfigureAction in preConfigureActions)
                {
                    preConfigureAction(options);
                }
            });

            var exporterOptions = preConfigureActions.Configure();
            var openTelemetryOptions = context.Services.ExecutePreConfiguredActions<AbpOpenTelemetryOptions>();
            if (!openTelemetryOptions.IsEnabled ||
                !openTelemetryOptions.Metrics.IsEnabled ||
                !exporterOptions.EnabledSignals.HasFlag(OpenTelemetrySignalKinds.Metrics))
            {
                return Task.CompletedTask;
            }

            context.Services.AddOpenTelemetry().WithMetrics(builder =>
            {
                builder.AddPrometheusExporter(exporterOptions.Name, prometheusOptions =>
                {
                    prometheusOptions.ScrapeEndpointPath = exporterOptions.ScrapeEndpointPath;
                    prometheusOptions.ScrapeResponseCacheDurationMilliseconds = exporterOptions.ScrapeResponseCacheDurationMilliseconds;
                });
            });
            _exporterOptions = exporterOptions;

            return Task.CompletedTask;
        }

        public override void OnApplicationInitialization(ApplicationInitializationContext context)
        {
            AsyncHelper.RunSync(() => OnApplicationInitializationAsync(context));
        }

        public override Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
        {
            var applicationBuilder = context.GetApplicationBuilder();

            if (_exporterOptions != null)
            {
                if (_exporterOptions.PrometheusScrapingEndpointConfigure != null)
                {
                    _exporterOptions.PrometheusScrapingEndpointConfigure(applicationBuilder);
                }
                else if (_exporterOptions.UsePrometheusScrapingEndpoint)
                {
                    applicationBuilder.UseOpenTelemetryPrometheusScrapingEndpoint();
                }
            }

            return Task.CompletedTask;
        }
    }
}
