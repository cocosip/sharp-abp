using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using global::OpenTelemetry;
using global::OpenTelemetry.Logs;
using global::OpenTelemetry.Metrics;
using global::OpenTelemetry.Resources;
using global::OpenTelemetry.Trace;
using Volo.Abp.Modularity;
using Volo.Abp.Testing;
using Xunit;

namespace SharpAbp.Abp.OpenTelemetry;

public class OpenTelemetryModuleTest : AbpIntegratedTest<OpenTelemetrySignalTestModule>
{
    [Fact]
    public void Should_Export_Configured_Signals_Using_Custom_Processors()
    {
        var tracer = GetRequiredService<TracerProvider>();
        var metrics = GetRequiredService<MeterProvider>();
        var loggerProvider = GetRequiredService<LoggerProvider>();
        var signals = GetRequiredService<TestTelemetrySignals>();
        using var source = new ActivitySource("test-source");
        using (var activity = source.StartActivity("test-operation"))
        {
            Assert.NotNull(activity);
        }
        using var meter = new Meter("test-meter");
        meter.CreateCounter<long>("test-counter").Add(3);
        GetRequiredService<ILogger<OpenTelemetryModuleTest>>().LogInformation("Test log {Value}", 42);
        metrics.ForceFlush();
        tracer.ForceFlush();

        Assert.Contains("test-operation", signals.Traces);
        Assert.Contains("test-counter", signals.Metrics);
        Assert.Contains("Test log 42", signals.Logs);
        Assert.Contains(tracer.GetResource().Attributes, pair => pair.Key == "service.name" && Equals(pair.Value, "test-service"));
        Assert.Contains(metrics.GetResource().Attributes, pair => pair.Key == "test.resource" && Equals(pair.Value, "shared"));
        Assert.Contains(loggerProvider.GetResource().Attributes, pair => pair.Key == "test.resource" && Equals(pair.Value, "shared"));
        Assert.True(signals.BeforeBuilder);
        Assert.True(signals.AfterBuilder);
        Assert.True(signals.TracingInstrumentation);
        Assert.True(signals.MetricsInstrumentation);
        Assert.True(signals.MetricsView);
        Assert.True(signals.LogBuilder);
        var options = GetRequiredService<IOptions<AbpOpenTelemetryOptions>>().Value;
        Assert.True(options.IsEnabled);
        Assert.True(options.Tracing.IsEnabled);
    }
}

[DependsOn(typeof(AbpOpenTelemetryModule), typeof(Volo.Abp.AbpTestBaseModule))]
public class OpenTelemetrySignalTestModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        var signals = new TestTelemetrySignals();
        context.Services.AddSingleton(signals);
        PreConfigure<AbpOpenTelemetryOptions>(options =>
        {
            options.IsEnabled = true;
            options.Resource.ServiceName = "test-service";
            options.Resource.ServiceNamespace = "tests";
            options.Resource.ServiceVersion = "1.0";
            options.Resource.ServiceInstanceId = "test-instance";
            options.EnableTracing("test-source").EnableMetrics("test-meter").ConfigureLogging(clearProviders: true);
            options.Tracing.BuilderConfigures.Add(builder => builder.AddProcessor(
                new SimpleActivityExportProcessor(new TestExporter<Activity>(activity => signals.Traces.Add(activity.DisplayName)))));
            options.Metrics.BuilderConfigures.Add(builder => builder.AddReader(
                new PeriodicExportingMetricReader(new TestExporter<Metric>(metric => signals.Metrics.Add(metric.Name)), int.MaxValue)));
            options.Logging.BuilderConfigures.Add(loggingOptions =>
            {
                signals.LogBuilder = true;
                loggingOptions.AddProcessor(
                    new SimpleLogRecordExportProcessor(
                        new TestExporter<LogRecord>(record => signals.Logs.Add(record.FormattedMessage ?? ""))));
            });
            options.ConfigureBuilder(builder =>
            {
                signals.BeforeBuilder = true;
                builder.ConfigureResource(resource => resource.AddAttributes(
                [
                    new KeyValuePair<string, object>("test.resource", "shared")
                ]));
            });
            options.PostConfigureBuilder(_ => signals.AfterBuilder = true);
            options.AddTracingInstrumentation(_ => signals.TracingInstrumentation = true);
            options.AddMetricsInstrumentation(_ => signals.MetricsInstrumentation = true);
            options.Metrics.ViewConfigures.Add(_ => signals.MetricsView = true);
            options.Tracing.BuilderConfigures.Add(builder => builder.SetSampler(new AlwaysOnSampler()));
            options.Metrics.BuilderConfigures.Add(builder => builder.AddMeter("additional-meter"));
        });
    }
}

public class TestTelemetrySignals
{
    public List<string> Traces { get; } = [];
    public List<string> Metrics { get; } = [];
    public List<string> Logs { get; } = [];
    public bool BeforeBuilder { get; set; }
    public bool AfterBuilder { get; set; }
    public bool TracingInstrumentation { get; set; }
    public bool MetricsInstrumentation { get; set; }
    public bool MetricsView { get; set; }
    public bool LogBuilder { get; set; }
}

internal sealed class TestExporter<T>(Action<T> capture) : BaseExporter<T> where T : class
{
    public override ExportResult Export(in Batch<T> batch)
    {
        foreach (var item in batch) { capture(item); }
        return ExportResult.Success;
    }
}

public class OpenTelemetryDefaultSourceTest : AbpIntegratedTest<OpenTelemetryDefaultSourceTestModule>
{
    [Fact]
    public void Should_Use_Service_Name_As_Default_Source_And_Meter()
    {
        var tracer = GetRequiredService<TracerProvider>();
        var metrics = GetRequiredService<MeterProvider>();
        var signals = GetRequiredService<TestTelemetrySignals>();
        using var source = new ActivitySource("default-source-service");
        using (var activity = source.StartActivity("default-source-operation"))
        {
            Assert.NotNull(activity);
        }
        using var meter = new Meter("default-source-service");
        meter.CreateCounter<long>("default-counter").Add(1);
        metrics.ForceFlush();
        tracer.ForceFlush();

        Assert.Contains("default-source-operation", signals.Traces);
        Assert.Contains("default-counter", signals.Metrics);
        Assert.Contains(tracer.GetResource().Attributes, pair => pair.Key == "service.name" && Equals(pair.Value, "default-source-service"));
    }
}

[DependsOn(typeof(AbpOpenTelemetryModule), typeof(Volo.Abp.AbpTestBaseModule))]
public class OpenTelemetryDefaultSourceTestModule : OpenTelemetrySignalTestModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        base.PreConfigureServices(context);
        PreConfigure<AbpOpenTelemetryOptions>(options =>
        {
            options.Tracing.SourceNames.Clear();
            options.Metrics.MeterNames.Clear();
            options.Resource.ServiceName = "default-source-service";
        });
    }
}

public class OpenTelemetryDisabledTest : AbpIntegratedTest<OpenTelemetryDisabledTestModule>
{
    [Fact]
    public void Should_Not_Start_Providers_When_Module_Is_Disabled()
    {
        Assert.Null(ServiceProvider.GetService<TracerProvider>());
        Assert.Null(ServiceProvider.GetService<MeterProvider>());
        Assert.Null(ServiceProvider.GetService<LoggerProvider>());
        Assert.False(GetRequiredService<TestTelemetrySignals>().BeforeBuilder);
        Assert.False(GetRequiredService<TestTelemetrySignals>().AfterBuilder);
    }
}

[DependsOn(typeof(AbpOpenTelemetryModule), typeof(Volo.Abp.AbpTestBaseModule))]
public class OpenTelemetryDisabledTestModule : OpenTelemetrySignalTestModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        base.PreConfigureServices(context);
        PreConfigure<AbpOpenTelemetryOptions>(options => options.IsEnabled = false);
    }
}

public class OpenTelemetryNoSignalsTest : AbpIntegratedTest<OpenTelemetryNoSignalsTestModule>
{
    [Fact]
    public void Should_Not_Start_Providers_When_No_Signal_Is_Enabled()
    {
        Assert.Null(ServiceProvider.GetService<TracerProvider>());
        Assert.Null(ServiceProvider.GetService<MeterProvider>());
        Assert.Null(ServiceProvider.GetService<LoggerProvider>());
    }
}

[DependsOn(typeof(AbpOpenTelemetryModule), typeof(Volo.Abp.AbpTestBaseModule))]
public class OpenTelemetryNoSignalsTestModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpOpenTelemetryOptions>(options => options.IsEnabled = true);
    }
}

public class OpenTelemetryLoggingOnlyTest : AbpIntegratedTest<OpenTelemetryLoggingOnlyTestModule>
{
    [Fact]
    public void Should_Register_Logging_Provider_Without_Exporter()
    {
        GetRequiredService<ILogger<OpenTelemetryLoggingOnlyTest>>().LogInformation("Logging only {Value}", 7);

        var signals = GetRequiredService<TestTelemetrySignals>();
        Assert.Contains("Logging only 7", signals.Logs);
        Assert.NotNull(GetRequiredService<LoggerProvider>());
    }
}

public class OpenTelemetryAutoServiceInstanceIdTest : AbpIntegratedTest<OpenTelemetryAutoServiceInstanceIdTestModule>
{
    [Fact]
    public void Should_AutoGenerate_ServiceInstanceId_When_Configured_Id_Is_Empty()
    {
        var tracer = GetRequiredService<TracerProvider>();

        Assert.Contains(
            tracer.GetResource().Attributes,
            pair => pair.Key == "service.instance.id" &&
                pair.Value is string instanceId &&
                !string.IsNullOrWhiteSpace(instanceId));
    }
}

[DependsOn(typeof(AbpOpenTelemetryModule), typeof(Volo.Abp.AbpTestBaseModule))]
public class OpenTelemetryAutoServiceInstanceIdTestModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpOpenTelemetryOptions>(options =>
        {
            options.IsEnabled = true;
            options.Resource.ServiceName = "instance-id-test-service";
            options.Resource.AutoGenerateServiceInstanceId = true;
            options.Resource.ServiceInstanceId = "";
            options.EnableTracing("instance-id-test");
        });
    }
}

[DependsOn(typeof(AbpOpenTelemetryModule), typeof(Volo.Abp.AbpTestBaseModule))]
public class OpenTelemetryLoggingOnlyTestModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        var signals = new TestTelemetrySignals();
        context.Services.AddSingleton(signals);

        PreConfigure<AbpOpenTelemetryOptions>(options =>
        {
            options.IsEnabled = true;
            options.Resource.ServiceName = "logging-only";
            options.EnableLogging(clearProviders: true);
            options.Logging.IncludeFormattedMessage = true;
            options.Logging.BuilderConfigures.Add(loggingOptions =>
            {
                loggingOptions.AddProcessor(
                    new SimpleLogRecordExportProcessor(
                        new TestExporter<LogRecord>(record => signals.Logs.Add(record.FormattedMessage ?? ""))));
            });
        });
    }
}
