using DeskScope.Core.Metrics;
using Xunit;

namespace DeskScope.Core.Tests;

public sealed class CpuUsageCalculatorTests
{
    [Theory]
    [InlineData(50UL, 80UL, 20UL, 50.0)]
    [InlineData(100UL, 100UL, 0UL, 0.0)]
    [InlineData(0UL, 60UL, 40UL, 100.0)]
    [InlineData(0UL, 0UL, 0UL, 0.0)]
    [InlineData(101UL, 100UL, 0UL, 0.0)]
    public void CalculatePercent_ReturnsExpectedValue(
        ulong idleDelta,
        ulong kernelDelta,
        ulong userDelta,
        double expected)
    {
        var actual = CpuUsageCalculator.CalculatePercent(idleDelta, kernelDelta, userDelta);

        Assert.Equal(expected, actual, 6);
    }
}
