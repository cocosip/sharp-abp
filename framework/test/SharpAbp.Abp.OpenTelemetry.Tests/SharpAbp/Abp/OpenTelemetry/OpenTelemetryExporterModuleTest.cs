using System;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading.Tasks;
using global::OpenTelemetry;
using global::OpenTelemetry.Metrics;
using global::OpenTelemetry.Trace;
using Microsoft.Extensions.DependencyInjection;
using SharpAbp.Abp.OpenTelemetry.Exporter.Console;
using SharpAbp.Abp.OpenTelemetry.Exporter.Otlp;
using SharpAbp.Abp.OpenTelemetry.Exporter.Prometheus;
using Volo.Abp;
using Volo.Abp.Modularity;
using Xunit;

namespace SharpAbp.Abp.OpenTelemetry;

public class OpenTelemetryExporterModuleTest
{
    [Fact]
    public void Should_Not_Start_Providers_When_Core_Is_Disabled()
    {
        using var application = AbpApplicationFactory.Create<OpenTelemetryExporterTestModule>();
        application.Initialize();

        Assert.Null(application.ServiceProvider.GetService<TracerProvider>());
        Assert.Null(application.ServiceProvider.GetService<MeterProvider>());
    }

    [Fact]
    public void Should_Not_Attach_Otlp_When_Core_Is_Disabled()
    {
        using var application = AbpApplicationFactory.Create<OtlpDisabledExporterTestModule>(creation =>
        {
            creation.Services.PreConfigure<AbpOpenTelemetryExporterOtlpOptions>(options =>
            {
                options.Endpoint = "::invalid";
            });
        });

        application.Initialize();

        Assert.Null(application.ServiceProvider.GetService<TracerProvider>());
    }

    [Fact]
    public void Should_Not_Attach_Otlp_When_Exporter_Does_Not_Include_Signal()
    {
        using var application = AbpApplicationFactory.Create<OtlpSignalFilterTestModule>(creation =>
        {
            creation.Services.PreConfigure<AbpOpenTelemetryExporterOtlpOptions>(options =>
            {
                options.Endpoint = "::invalid";
                options.EnabledSignals = OpenTelemetrySignalKinds.Metrics;
            });
        });

        application.Initialize();

        var tracer = application.ServiceProvider.GetRequiredService<TracerProvider>();
        using var source = new ActivitySource("otlp-filter-test");
        using var activity = source.StartActivity("filtered-operation");
        Assert.NotNull(tracer);
        Assert.NotNull(activity);
    }

    [Theory]
    [InlineData("", 9464)]
    [InlineData("localhost", 0)]
    [InlineData("localhost", 65536)]
    public void Should_Reject_Invalid_Prometheus_Listener_Address_Before_Starting(string host, int port)
    {
        var exception = Assert.Throws<AbpInitializationException>(() =>
        {
            using var application = AbpApplicationFactory.Create<OpenTelemetryExporterTestModule>(creation =>
            {
                creation.Services.PreConfigure<AbpOpenTelemetryOptions>(options =>
                {
                    options.IsEnabled = true;
                    options.EnableMetrics();
                });
                creation.Services.PreConfigure<AbpOpenTelemetryExporterPrometheusHttpListenerOptions>(options =>
                {
                    options.Host = host;
                    options.Port = port;
                });
            });
            application.Initialize();
        });

        Assert.Contains("OpenTelemetryExporters:PrometheusHttpListener", exception.InnerException?.Message);
    }

    [Fact]
    public async Task Should_Export_Metrics_To_Otlp_And_Prometheus_HttpListener_Simultaneously()
    {
        using var collector = new TestOtlpHttpCollector();
        var prometheusPort = GetFreeTcpPort();
        using var application = AbpApplicationFactory.Create<OpenTelemetryMultiExporterTestModule>(creation =>
        {
            creation.Services.PreConfigure<AbpOpenTelemetryOptions>(options =>
            {
                options.IsEnabled = true;
                options.Resource.ServiceName = "multi-exporter-test";
                options.EnableMetrics("multi-exporter-meter");
            });
            creation.Services.PreConfigure<AbpOpenTelemetryExporterOtlpOptions>(options =>
            {
                options.Endpoint = $"http://127.0.0.1:{collector.Port}";
                options.Protocol = global::OpenTelemetry.Exporter.OtlpExportProtocol.HttpProtobuf;
                options.TimeoutMilliseconds = 5000;
                options.EnabledSignals = OpenTelemetrySignalKinds.Metrics;
            });
            creation.Services.PreConfigure<AbpOpenTelemetryExporterPrometheusHttpListenerOptions>(options =>
            {
                options.Host = "127.0.0.1";
                options.Port = prometheusPort;
                options.ScrapeEndpointPath = "/metrics";
                options.EnabledSignals = OpenTelemetrySignalKinds.Metrics;
            });
        });
        application.Initialize();

        var meterProvider = application.ServiceProvider.GetRequiredService<MeterProvider>();
        using var meter = new Meter("multi-exporter-meter");
        meter.CreateCounter<long>("multi_exporter_requests").Add(1);
        meterProvider.ForceFlush(5000);

        var requestLine = await collector.RequestLineTask.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Equal("POST /v1/metrics HTTP/1.1", requestLine);

        using var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
        var metrics = await client.GetStringAsync($"http://127.0.0.1:{prometheusPort}/metrics", TestContext.Current.CancellationToken);
        Assert.Contains("multi_exporter_requests", metrics);
    }

    private static int GetFreeTcpPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}

[DependsOn(
    typeof(AbpOpenTelemetryExporterConsoleModule),
    typeof(AbpOpenTelemetryExporterOtlpModule),
    typeof(AbpOpenTelemetryExporterPrometheusHttpListenerModule),
    typeof(Volo.Abp.AbpTestBaseModule))]
public class OpenTelemetryExporterTestModule : AbpModule
{
}

[DependsOn(
    typeof(AbpOpenTelemetryExporterOtlpModule),
    typeof(AbpOpenTelemetryExporterPrometheusHttpListenerModule),
    typeof(Volo.Abp.AbpTestBaseModule))]
public class OpenTelemetryMultiExporterTestModule : AbpModule
{
}

[DependsOn(typeof(AbpOpenTelemetryExporterOtlpModule), typeof(Volo.Abp.AbpTestBaseModule))]
public class OtlpDisabledExporterTestModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpOpenTelemetryOptions>(options =>
        {
            options.IsEnabled = false;
            options.EnableTracing("disabled-source");
        });
    }
}

[DependsOn(typeof(AbpOpenTelemetryExporterOtlpModule), typeof(Volo.Abp.AbpTestBaseModule))]
public class OtlpSignalFilterTestModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpOpenTelemetryOptions>(options =>
        {
            options.IsEnabled = true;
            options.EnableTracing("otlp-filter-test");
        });
    }
}
