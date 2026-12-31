using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using FASTER.core;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Volo.Abp.Serialization;
using Volo.Abp.Threading;
using Xunit;

namespace SharpAbp.Abp.Faster;

public class FasterLoggerGuardTests : AbpFasterTestBase
{
    [Fact]
    public async Task Unreadable_Record_Does_Not_Discard_Other_Records_In_The_Batch()
    {
        var serializer = GetRequiredService<IObjectSerializer>();
        using var logger = new BufferedLogger(serializer, GetRequiredService<ICancellationTokenProvider>());
        await logger.AddAsync(serializer.Serialize(new FasterTestEntry { Id = 1 }), 64, 80);
        await logger.AddAsync(new byte[] { 0xff }, 80, 96);
        await logger.AddAsync(serializer.Serialize(new FasterTestEntry { Id = 2 }), 96, 112);

        var batch = await logger.ReadAsync(3, TestContext.Current.CancellationToken);

        Assert.Equal(new[] { 1, 2 }, batch.Select(entry => entry.Data.Id));
        Assert.Equal(new[] { 64L, 96L }, batch.GetPositions().Select(position => position.Address));
        var unreadable = Assert.Single(batch.UnreadableEntries);
        Assert.Equal(80, unreadable.CurrentAddress);
        Assert.Equal(96, unreadable.NextAddress);
        Assert.Equal(new byte[] { 0xff }, unreadable.Data);
        Assert.Equal(2, logger.TotalReadCount);
    }

    [Fact]
    public async Task Uninitialized_Logger_Should_Reject_Writes_Export_And_Forced_Completion()
    {
        using var logger = CreateLogger(Path.GetTempPath());
        await Assert.ThrowsAsync<InvalidOperationException>(() => logger.WriteAsync(new FasterTestEntry(), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidOperationException>(() => logger.BatchWriteAsync([new FasterTestEntry()], TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidOperationException>(() => logger.ExportAsync(Path.GetTempPath(), 0, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidOperationException>(() => logger.ForceCommitGap(0, 1, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Writes_And_Commits_Should_Reject_Null_Payloads()
    {
        using var logger = CreateLogger(Path.GetTempPath());
        await Assert.ThrowsAsync<ArgumentNullException>(() => logger.WriteAsync(null, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>(() => logger.BatchWriteAsync(null, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>(() => logger.CommitAsync(null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Missing_Root_Path_Should_Fail_Initialization_And_Leave_Logger_Uninitialized()
    {
        using var logger = CreateLogger(" ");
        Assert.Throws<InvalidOperationException>(() => logger.Initialize());
        Assert.False(logger.Initialized);
    }

    [Fact]
    public async Task Write_And_Read_Counters_Should_Track_Real_Entries_Without_Reinitializing_Log()
    {
        var directory = Directory.CreateTempSubdirectory("sharp-abp-faster-guards-");
        try
        {
            using var logger = CreateLogger(directory.FullName);
            logger.Initialize();
            await logger.WriteAsync(new FasterTestEntry { Id = 1, Value = "single" }, TestContext.Current.CancellationToken);
            logger.Initialize();
            await logger.BatchWriteAsync([new FasterTestEntry { Id = 2, Value = "batch-one" }, new FasterTestEntry { Id = 3, Value = "batch-two" }], TestContext.Current.CancellationToken);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var first = Assert.Single(await logger.ReadAsync(cancellationToken: timeout.Token));
            var second = Assert.Single(await logger.ReadAsync(cancellationToken: timeout.Token));
            var third = Assert.Single(await logger.ReadAsync(cancellationToken: timeout.Token));

            Assert.Equal(new[] { 1, 2, 3 }, new[] { first.Data.Id, second.Data.Id, third.Data.Id });
            Assert.Equal(3, logger.TotalWriteCount);
            Assert.Equal(3, logger.TotalReadCount);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 2)]
    public async Task Forced_Gap_Completion_Should_Reject_Invalid_Ranges(long start, long end)
    {
        var directory = Directory.CreateTempSubdirectory("sharp-abp-faster-guards-");
        try
        {
            using var logger = CreateLogger(directory.FullName);
            logger.Initialize();
            await Assert.ThrowsAsync<ArgumentException>(() => logger.ForceCommitGap(start, end, TestContext.Current.CancellationToken));
            Assert.Equal(0, logger.CompletedRangeCount);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public async Task Commit_Should_Ignore_Stale_Overlapping_And_Duplicate_Ranges()
    {
        var directory = Directory.CreateTempSubdirectory("sharp-abp-faster-guards-");
        try
        {
            using var logger = CreateLogger(directory.FullName);
            logger.Initialize();
            var boundary = logger.TruncateBeforeAddress;
            Assert.True(boundary > 0);
            var valid = new Position(boundary + 5, boundary + 10);

            await logger.CommitAsync(new[] { new Position(0, boundary), new Position(boundary - 1, boundary + 1), valid, valid }.Select(position => position), TestContext.Current.CancellationToken);

            Assert.Equal(1, logger.TotalCommittedRanges);
            Assert.Equal(1, logger.CompletedRangeCount);
            await logger.ForceCommitGap(boundary + 20, boundary + 30, TestContext.Current.CancellationToken);
            await logger.ForceCommitGap(boundary + 20, boundary + 30, TestContext.Current.CancellationToken);
            Assert.Equal(2, logger.CompletedRangeCount);
            Assert.Equal(1, logger.TotalCommittedRanges);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public async Task Export_Before_Begin_Should_Adjust_To_Existing_Log_Without_Creating_Empty_File()
    {
        var directory = Directory.CreateTempSubdirectory("sharp-abp-faster-guards-");
        try
        {
            using var logger = CreateLogger(directory.FullName);
            logger.Initialize();
            var target = Path.Combine(directory.FullName, "export");

            var result = await logger.ExportAsync(target, -1, logger.BeginAddress, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(logger.BeginAddress, result.FromAddress);
            Assert.Equal(logger.BeginAddress, result.ToAddress);
            Assert.Equal(0, result.Count);
            Assert.Empty(result.FilePaths);
            Assert.False(Directory.Exists(target));
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public async Task Disposing_Should_Release_Blocked_Reader_And_Allow_Repeated_Dispose()
    {
        using var logger = CreateLogger(Path.GetTempPath());
        var pending = logger.ReadAsync(cancellationToken: TestContext.Current.CancellationToken);

        logger.Dispose();
        logger.Dispose();

        await Assert.ThrowsAsync<ChannelClosedException>(() => pending);
    }

    [Fact]
    public async Task Disposing_Initialized_Logger_Should_Release_Owned_Log_Device()
    {
        var directory = Directory.CreateTempSubdirectory("sharp-abp-faster-dispose-");
        IDevice device = null;
        var released = false;
        try
        {
            using var logger = CreateLogger(directory.FullName, settings => device = settings.LogDevice);
            logger.Initialize();
            await logger.WriteAsync(new FasterTestEntry { Id = 1, Value = "dispose" }, TestContext.Current.CancellationToken);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            Assert.Single(await logger.ReadAsync(cancellationToken: timeout.Token));

            logger.Dispose();

            var file = Assert.Single(directory.GetFiles("guards.log.0", SearchOption.AllDirectories));
            using var exclusive = File.Open(file.FullName, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            released = true;
        }
        finally
        {
            if (!released)
            {
                device?.Dispose();
            }
            directory.Delete(true);
        }
    }

    private sealed class BufferedLogger(IObjectSerializer serializer, ICancellationTokenProvider tokens)
        : FasterLogger<FasterTestEntry>(NullLogger<FasterLogger<FasterTestEntry>>.Instance,
            Microsoft.Extensions.Options.Options.Create(new AbpFasterOptions()), "buffered", new AbpFasterConfiguration(), serializer, tokens)
    {
        public ValueTask AddAsync(byte[] data, long address, long nextAddress) =>
            _pendingChannel.Writer.WriteAsync(new BufferedLogEntry { Data = data, CurrentAddress = address, NextAddress = nextAddress });
    }

    private FasterLogger<FasterTestEntry> CreateLogger(string rootPath, Action<FasterLogSettings> configure = null) => new(
        GetRequiredService<ILogger<FasterLogger<FasterTestEntry>>>(),
        Options.Create(new AbpFasterOptions { RootPath = rootPath }),
        "guards",
        new AbpFasterConfiguration
        {
            FileName = "guards.log",
            PreallocateFile = false,
            PageSizeBits = 12,
            MemorySizeBits = 14,
            SegmentSizeBits = 20,
            Configure = configure,
            CommitIntervalMillis = 20,
            CompleteIntervalMillis = 600000,
            TruncateIntervalMillis = 600000
        },
        GetRequiredService<IObjectSerializer>(),
        GetRequiredService<ICancellationTokenProvider>());
}
