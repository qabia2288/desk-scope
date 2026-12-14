using DeskScope.Core.Metrics;
using Xunit;

namespace DeskScope.Core.Tests;

public sealed class ProcessCpuUsageCalculatorTests
{
    [Theory]
    [InlineData(1.0, 1.0, 1, 100.0)]
    [InlineData(1.0, 1.0, 2, 50.0)]
    [InlineData(0.5, 1.0, 4, 12.5)]
    [InlineData(0.0, 1.0, 4, 0.0)]
    [InlineData(-1.0, 1.0, 4, 0.0)]
    [InlineData(1.0, 0.0, 4, 0.0)]
    [InlineData(10.0, 1.0, 1, 100.0)]
    public void CalculatePercent_ReturnsNormalizedAndClampedValue(double cpuSeconds, double elapsedSeconds, int cores, double expected)
    {
        var actual = ProcessCpuUsageCalculator.CalculatePercent(
            TimeSpan.FromSeconds(cpuSeconds), TimeSpan.FromSeconds(elapsedSeconds), cores);
        Assert.Equal(expected, actual, 6);
    }
}
