using DeskScope.Core.Diagnostics;
using DeskScope.Core.Metrics;
using Xunit;

namespace DeskScope.Core.Tests;

public sealed class ResourceTrendAnalyzerTests
{
    [Fact]
    public void Analyze_ReportsSustainedHighCpu()
    {
        var samples = new[]
        {
            Sample(92, 40),
            Sample(95, 45),
            Sample(91, 48)
        };

        var findings = ResourceTrendAnalyzer.Analyze(samples);

        Assert.Contains(findings, finding => finding.Code == "CPU_USAGE_SUSTAINED_HIGH");
        Assert.DoesNotContain(findings, finding => finding.Code == "MEMORY_USAGE_SUSTAINED_HIGH");
    }

    [Fact]
    public void Analyze_ReportsSustainedHighMemory()
    {
        var samples = new[]
        {
            Sample(20, 92),
            Sample(35, 94),
            Sample(25, 91)
        };

        var findings = ResourceTrendAnalyzer.Analyze(samples);

        Assert.Contains(findings, finding => finding.Code == "MEMORY_USAGE_SUSTAINED_HIGH");
    }

    [Fact]
    public void Analyze_DoesNotReportSingleSpikeAsSustained()
    {
        var samples = new[]
        {
            Sample(99, 99),
            Sample(35, 40),
            Sample(25, 45)
        };

        Assert.Empty(ResourceTrendAnalyzer.Analyze(samples));
    }

    [Fact]
    public void Analyze_WaitsUntilEnoughSamplesExist()
    {
        var samples = new[] { Sample(99, 99), Sample(99, 99) };

        Assert.Empty(ResourceTrendAnalyzer.Analyze(samples));
    }

    [Fact]
    public void Analyze_RejectsInvalidSampleCount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ResourceTrendAnalyzer.Analyze([Sample(1, 1)], 0));
    }

    private static ResourceHistorySample Sample(double cpu, double? memory) =>
        new(DateTimeOffset.UtcNow, cpu, memory);
}
