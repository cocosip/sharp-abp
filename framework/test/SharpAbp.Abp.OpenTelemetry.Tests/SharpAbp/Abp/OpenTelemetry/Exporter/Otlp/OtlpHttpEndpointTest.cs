using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using global::OpenTelemetry.Exporter;
using global::OpenTelemetry.Logs;
using global::OpenTelemetry.Trace;
using Volo.Abp;
using Volo.Abp.Modularity;
using Volo.Abp.Testing;
using Xunit;

namespace SharpAbp.Abp.OpenTelemetry.Exporter.Otlp;

public class OtlpHttpEndpointTest
{
    [Fact]
    public async Task Should_Post_Traces_To_Signal_Path_When_Shared_Endpoint_Is_Configured()
    {
        using var collector = new TestOtlpHttpCollector();
        using var application = AbpApplicationFactory.Create<OtlpHttpTestModule>(creation =>
        {
            creation.Services.PreConfigure<AbpOpenTelemetryExporterOtlpOptions>(options =>
            {
                options.Endpoint = $"http://127.0.0.1:{collector.Port}";
                options.Protocol = OtlpExportProtocol.HttpProtobuf;
                options.TimeoutMilliseconds = 5000;
            });
        });
        application.Initialize();

        var tracer = application.ServiceProvider.GetRequiredService<TracerProvider>();
        using var source = new ActivitySource("otlp-http-test");
        using (var activity = source.StartActivity("test-operation"))
        {
            Assert.NotNull(activity);
        }

        tracer.ForceFlush(5000);

        var requestLine = await collector.RequestLineTask.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Equal("POST /v1/traces HTTP/1.1", requestLine);
    }

    [Fact]
    public async Task Should_Post_Logs_To_Signal_Path_When_Shared_Endpoint_Is_Configured()
    {
        using var collector = new TestOtlpHttpCollector();
        using var application = AbpApplicationFactory.Create<OtlpHttpLoggingTestModule>(creation =>
        {
            creation.Services.PreConfigure<AbpOpenTelemetryExporterOtlpOptions>(options =>
            {
                options.Endpoint = $"http://127.0.0.1:{collector.Port}";
                options.Protocol = OtlpExportProtocol.HttpProtobuf;
                options.TimeoutMilliseconds = 5000;
                options.EnabledSignals = OpenTelemetrySignalKinds.Logging;
            });
        });
        application.Initialize();

        var loggerProvider = application.ServiceProvider.GetRequiredService<LoggerProvider>();
        application.ServiceProvider.GetRequiredService<ILogger<OtlpHttpEndpointTest>>()
            .LogInformation("OTLP log export test");
        loggerProvider.ForceFlush(5000);

        var requestLine = await collector.RequestLineTask.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Equal("POST /v1/logs HTTP/1.1", requestLine);
    }

    [Fact]
    public async Task Should_Apply_Named_Options_When_Logging_Exporter_Name_Is_Configured()
    {
        using var collector = new TestOtlpHttpCollector();
        var namedOptionsApplied = false;
        using var application = AbpApplicationFactory.Create<OtlpHttpLoggingTestModule>(creation =>
        {
            creation.Services.Configure<OtlpExporterOptions>("logs-exporter", options =>
            {
                namedOptionsApplied = true;
            });
            creation.Services.PreConfigure<AbpOpenTelemetryExporterOtlpOptions>(options =>
            {
                options.Name = "logs-exporter";
                options.Endpoint = $"http://127.0.0.1:{collector.Port}";
                options.Protocol = OtlpExportProtocol.HttpProtobuf;
                options.TimeoutMilliseconds = 5000;
                options.EnabledSignals = OpenTelemetrySignalKinds.Logging;
            });
        });
        application.Initialize();

        var loggerProvider = application.ServiceProvider.GetRequiredService<LoggerProvider>();
        application.ServiceProvider.GetRequiredService<ILogger<OtlpHttpEndpointTest>>()
            .LogInformation("OTLP named log export test");
        loggerProvider.ForceFlush(5000);
        await collector.RequestLineTask.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.True(namedOptionsApplied);
    }
}

[DependsOn(typeof(AbpOpenTelemetryExporterOtlpModule), typeof(AbpTestBaseModule))]
public class OtlpHttpTestModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpOpenTelemetryOptions>(options =>
        {
            options.IsEnabled = true;
            options.Resource.ServiceName = "otlp-http-test";
            options.EnableTracing("otlp-http-test");
        });
    }
}

[DependsOn(typeof(AbpOpenTelemetryExporterOtlpModule), typeof(AbpTestBaseModule))]
public class OtlpHttpLoggingTestModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpOpenTelemetryOptions>(options =>
        {
            options.IsEnabled = true;
            options.Resource.ServiceName = "otlp-logging-test";
            options.ConfigureLogging(includeFormattedMessage: true, clearProviders: true);
        });
    }
}
