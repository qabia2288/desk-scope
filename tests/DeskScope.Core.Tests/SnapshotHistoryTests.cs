using DeskScope.Core.Metrics;
using DeskScope.Core.Models;
using Xunit;

namespace DeskScope.Core.Tests;

public sealed class SnapshotHistoryTests
{
    [Fact]
    public void Add_KeepsOnlyConfiguredNumberOfSamples()
    {
        var history = new SnapshotHistory(capacity: 2);

        history.Add(CreateSnapshot("2026-12-14T10:00:00Z", 10));
        history.Add(CreateSnapshot("2026-12-14T10:00:05Z", 20));
        history.Add(CreateSnapshot("2026-12-14T10:00:10Z", 30));

        Assert.Equal(2, history.Samples.Count);
        Assert.Equal(20, history.Samples[0].CpuUsagePercent);
        Assert.Equal(30, history.Samples[1].CpuUsagePercent);
    }

    [Fact]
    public void Add_ClampsCpuAndCalculatesMemoryUsage()
    {
        var history = new SnapshotHistory();
        var sample = history.Add(CreateSnapshot(
            "2026-12-14T10:00:00Z",
            120,
            totalMemory: 1000,
            availableMemory: 250));

        Assert.Equal(100, sample.CpuUsagePercent);
        Assert.Equal(75, sample.MemoryUsedPercent);
    }

    [Fact]
    public void Add_LeavesMemoryUnavailableWhenMeasurementIsInvalid()
    {
        var history = new SnapshotHistory();
        var sample = history.Add(CreateSnapshot(
            "2026-12-14T10:00:00Z",
            25,
            totalMemory: 0,
            availableMemory: 0));

        Assert.Null(sample.MemoryUsedPercent);
    }

    [Fact]
    public void Constructor_RejectsZeroCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SnapshotHistory(0));
    }

    private static SystemSnapshot CreateSnapshot(
        string capturedAt,
        double cpu,
        ulong totalMemory = 1000,
        ulong availableMemory = 500) =>
        new(
            DateTimeOffset.Parse(capturedAt),
            "Windows",
            "Test-PC",
            "Test CPU",
            8,
            cpu,
            totalMemory,
            availableMemory,
            [],
            [],
            "Test");
}
