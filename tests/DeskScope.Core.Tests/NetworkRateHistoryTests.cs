using DeskScope.Core.Metrics;
using Xunit;

namespace DeskScope.Core.Tests;

public sealed class NetworkRateHistoryTests
{
    [Fact]
    public void Add_KeepsOnlyConfiguredNumberOfSamples()
    {
        var history = new NetworkRateHistory(capacity: 2);
        var start = DateTimeOffset.Parse("2026-12-14T10:00:00Z");

        history.Add(start, new NetworkRate(10, 20));
        history.Add(start.AddSeconds(5), new NetworkRate(30, 40));
        history.Add(start.AddSeconds(10), new NetworkRate(50, 60));

        Assert.Equal(2, history.Samples.Count);
        Assert.Equal(30, history.Samples[0].BytesReceivedPerSecond);
        Assert.Equal(50, history.Samples[1].BytesReceivedPerSecond);
    }

    [Fact]
    public void Add_PreservesTimestampAndBothDirections()
    {
        var history = new NetworkRateHistory();
        var capturedAt = DateTimeOffset.Parse("2026-12-14T10:00:05Z");

        var sample = history.Add(capturedAt, new NetworkRate(1_024, 512));

        Assert.Equal(capturedAt, sample.CapturedAt);
        Assert.Equal(1_024, sample.BytesReceivedPerSecond);
        Assert.Equal(512, sample.BytesSentPerSecond);
    }

    [Fact]
    public void Add_NormalizesNegativeAndNonFiniteRatesToZero()
    {
        var history = new NetworkRateHistory();

        var sample = history.Add(
            DateTimeOffset.UtcNow,
            new NetworkRate(double.NaN, -1));

        Assert.Equal(0, sample.BytesReceivedPerSecond);
        Assert.Equal(0, sample.BytesSentPerSecond);
    }

    [Fact]
    public void Constructor_RejectsZeroCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NetworkRateHistory(0));
    }
}
