using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Modularity;
using Xunit;

namespace SharpAbp.Abp.OpenTelemetry.Exporter.Prometheus;

public class AbpOpenTelemetryExporterPrometheusAspNetCoreModuleTests
{
    [Fact]
    public async Task Should_Not_Add_Middleware_When_Metrics_Exporter_Was_Not_Registered()
    {
        var applicationBuilder = new RecordingApplicationBuilder();
        var services = new ServiceCollection();
        services.AddOptions();
        services.AddObjectAccessor<IApplicationBuilder>(applicationBuilder);
        services.Configure<AbpOpenTelemetryOptions>(options =>
        {
            options.Metrics.IsEnabled = true;
        });
        services.Configure<AbpOpenTelemetryExporterPrometheusAspNetCoreOptions>(_ => { });

        using var serviceProvider = services.BuildServiceProvider();
        var context = new Volo.Abp.ApplicationInitializationContext(serviceProvider);
        var module = new AbpOpenTelemetryExporterPrometheusAspNetCoreModule();

        await module.OnApplicationInitializationAsync(context);

        Assert.Empty(applicationBuilder.Middlewares);
    }

    [Fact]
    public void Should_Add_Middleware_When_Metrics_Exporter_Is_Registered()
    {
        var applicationBuilder = new RecordingApplicationBuilder();
        using var application = AbpApplicationFactory.Create<PrometheusAspNetCoreRegistrationTestModule>(creation =>
        {
            creation.Services.PreConfigure<AbpOpenTelemetryOptions>(options =>
            {
                options.IsEnabled = true;
                options.EnableMetrics("prometheus-aspnetcore-test");
            });
        });
        application.Services
            .GetSingletonInstance<ObjectAccessor<IApplicationBuilder>>()
            .Value = applicationBuilder;
        applicationBuilder.ApplicationServices = application.CreateServiceProvider();

        application.Initialize();

        Assert.NotEmpty(applicationBuilder.Middlewares);
    }

    [Fact]
    public void Should_Use_PreConfigure_Snapshot_For_Middleware_Decision()
    {
        var applicationBuilder = new RecordingApplicationBuilder();
        using var application = AbpApplicationFactory.Create<PrometheusAspNetCoreConfigureStageOptionsTestModule>(creation =>
        {
            creation.Services.PreConfigure<AbpOpenTelemetryOptions>(options =>
            {
                options.IsEnabled = true;
                options.EnableMetrics("prometheus-aspnetcore-test");
            });
        });
        application.Services
            .GetSingletonInstance<ObjectAccessor<IApplicationBuilder>>()
            .Value = applicationBuilder;
        applicationBuilder.ApplicationServices = application.CreateServiceProvider();

        application.Initialize();

        Assert.NotEmpty(applicationBuilder.Middlewares);
    }

    private sealed class RecordingApplicationBuilder : IApplicationBuilder
    {
        public IServiceProvider ApplicationServices { get; set; } = default!;

        public IFeatureCollection ServerFeatures { get; } = new FeatureCollection();

        public IDictionary<string, object?> Properties { get; } = new Dictionary<string, object?>();

        public List<Func<RequestDelegate, RequestDelegate>> Middlewares { get; } = [];

        public IApplicationBuilder Use(Func<RequestDelegate, RequestDelegate> middleware)
        {
            Middlewares.Add(middleware);
            return this;
        }

        public IApplicationBuilder New()
        {
            return this;
        }

        public RequestDelegate Build()
        {
            return _ => Task.CompletedTask;
        }
    }
}

[DependsOn(typeof(AbpOpenTelemetryExporterPrometheusAspNetCoreModule), typeof(Volo.Abp.AbpTestBaseModule))]
public class PrometheusAspNetCoreRegistrationTestModule : AbpModule
{
}

[DependsOn(typeof(AbpOpenTelemetryExporterPrometheusAspNetCoreModule), typeof(Volo.Abp.AbpTestBaseModule))]
public class PrometheusAspNetCoreConfigureStageOptionsTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpOpenTelemetryExporterPrometheusAspNetCoreOptions>(options =>
        {
            options.UsePrometheusScrapingEndpoint = false;
        });
    }
}
