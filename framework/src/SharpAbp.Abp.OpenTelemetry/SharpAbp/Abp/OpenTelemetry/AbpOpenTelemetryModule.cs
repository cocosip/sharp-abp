using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace SharpAbp.Abp.OpenTelemetry
{
    public class AbpOpenTelemetryModule : AbpModule
    {
        public override void PreConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => PreConfigureServicesAsync(context));
        }

        public override Task PreConfigureServicesAsync(ServiceConfigurationContext context)
        {
            var configuration = context.Services.GetConfiguration();

            PreConfigure<AbpOpenTelemetryOptions>(options =>
            {
                options.PreConfigure(configuration);

                options.Tracing.SamplerConfigure = builder =>
                {
                    builder.SetSampler(new AlwaysOnSampler());
                };
            });

            return Task.CompletedTask;
        }

        public override void ConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => ConfigureServicesAsync(context));
        }

        public override Task ConfigureServicesAsync(ServiceConfigurationContext context)
        {
            var preConfigureActions = context.Services.GetPreConfigureActions<AbpOpenTelemetryOptions>();
            Configure<AbpOpenTelemetryOptions>(options =>
            {
                foreach (var preConfigureAction in preConfigureActions)
                {
                    preConfigureAction(options);
                }
            });

            var openTelemetryOptions = preConfigureActions.Configure();
            if (!openTelemetryOptions.IsEnabled ||
                (!openTelemetryOptions.Tracing.IsEnabled &&
                !openTelemetryOptions.Metrics.IsEnabled &&
                !openTelemetryOptions.Logging.IsEnabled))
            {
                return Task.CompletedTask;
            }

            var resourceOptions = openTelemetryOptions.Resource;
            var serviceName = string.IsNullOrWhiteSpace(resourceOptions.ServiceName)
                ? (AppDomain.CurrentDomain.FriendlyName ?? "SharpAbp")
                : resourceOptions.ServiceName!;
            var serviceInstanceId = string.IsNullOrWhiteSpace(resourceOptions.ServiceInstanceId)
                ? null
                : resourceOptions.ServiceInstanceId;

            void ConfigureResource(ResourceBuilder resourceBuilder) => resourceBuilder.AddService(
                serviceName,
                resourceOptions.ServiceNamespace,
                resourceOptions.ServiceVersion,
                resourceOptions.AutoGenerateServiceInstanceId,
                serviceInstanceId);

            var openTelemetryBuilder = context.Services
                .AddOpenTelemetry()
                .ConfigureResource(ConfigureResource);

            foreach (var preConfigure in openTelemetryOptions.OpenTelemetryBuilderPreConfigures)
            {
                preConfigure?.Invoke(openTelemetryBuilder);
            }

            if (openTelemetryOptions.Tracing.IsEnabled)
            {
                openTelemetryBuilder.WithTracing(builder =>
                {
                    var sourceNames = openTelemetryOptions.Tracing.SourceNames.ToArray();
                    if (sourceNames.Length == 0)
                    {
                        sourceNames = [serviceName];
                    }

                    builder.AddSource(sourceNames);

                    openTelemetryOptions.Tracing.SamplerConfigure?.Invoke(builder);

                    foreach (var instrumentationConfigure in openTelemetryOptions.Tracing.InstrumentationConfigures)
                    {
                        instrumentationConfigure?.Invoke(builder);
                    }

                    foreach (var configure in openTelemetryOptions.Tracing.BuilderConfigures)
                    {
                        configure?.Invoke(builder);
                    }
                });
            }

            if (openTelemetryOptions.Metrics.IsEnabled)
            {
                openTelemetryBuilder.WithMetrics(builder =>
                {
                    var meterNames = openTelemetryOptions.Metrics.MeterNames.ToArray();
                    if (meterNames.Length == 0)
                    {
                        meterNames = [serviceName];
                    }

                    builder.AddMeter(meterNames);

                    openTelemetryOptions.Metrics.ExemplarFilterConfigure?.Invoke(builder);

                    foreach (var instrumentationConfigure in openTelemetryOptions.Metrics.InstrumentationConfigures)
                    {
                        instrumentationConfigure?.Invoke(builder);
                    }

                    foreach (var viewConfigure in openTelemetryOptions.Metrics.ViewConfigures)
                    {
                        viewConfigure?.Invoke(builder);
                    }

                    foreach (var configure in openTelemetryOptions.Metrics.BuilderConfigures)
                    {
                        configure?.Invoke(builder);
                    }
                });
            }

            if (openTelemetryOptions.Logging.IsEnabled)
            {
                if (openTelemetryOptions.Logging.ClearProviders)
                {
                    context.Services.AddLogging(builder => builder.ClearProviders());
                }

                openTelemetryBuilder.WithLogging(
                    configureBuilder: null,
                    configureOptions: options =>
                    {
                        options.IncludeFormattedMessage = openTelemetryOptions.Logging.IncludeFormattedMessage;
                        options.IncludeScopes = openTelemetryOptions.Logging.IncludeScopes;
                        options.ParseStateValues = openTelemetryOptions.Logging.ParseStateValues;

                        foreach (var configure in openTelemetryOptions.Logging.BuilderConfigures)
                        {
                            configure?.Invoke(options);
                        }
                    });
            }

            foreach (var postConfigure in openTelemetryOptions.OpenTelemetryBuilderPostConfigures)
            {
                postConfigure?.Invoke(openTelemetryBuilder);
            }

            return Task.CompletedTask;
        }
    }
}
