using DeskScope.Core.Metrics;
using Xunit;

namespace DeskScope.Core.Tests;

public sealed class NetworkRateCalculatorTests
{
    [Fact]
    public void Calculate_ReturnsBytesPerSecondFromCounterDeltas()
    {
        var rate = NetworkRateCalculator.Calculate(
            1_000, 2_000, 5_000, 6_000, TimeSpan.FromSeconds(2));

        Assert.Equal(2_000, rate.BytesReceivedPerSecond);
        Assert.Equal(2_000, rate.BytesSentPerSecond);
    }

    [Fact]
    public void Calculate_ReturnsZeroWhenCountersReset()
    {
        var rate = NetworkRateCalculator.Calculate(
            5_000, 8_000, 100, 200, TimeSpan.FromSeconds(1));

        Assert.Equal(0, rate.BytesReceivedPerSecond);
        Assert.Equal(0, rate.BytesSentPerSecond);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Calculate_ReturnsZeroForInvalidElapsedTime(double seconds)
    {
        var rate = NetworkRateCalculator.Calculate(
            0, 0, 10_000, 20_000, TimeSpan.FromSeconds(seconds));

        Assert.Equal(0, rate.BytesReceivedPerSecond);
        Assert.Equal(0, rate.BytesSentPerSecond);
    }
}
