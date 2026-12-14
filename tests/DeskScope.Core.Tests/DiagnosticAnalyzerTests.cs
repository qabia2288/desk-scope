using DeskScope.Core.Diagnostics;
using DeskScope.Core.Models;
using Xunit;

namespace DeskScope.Core.Tests;

public sealed class DiagnosticAnalyzerTests
{
    [Fact]
    public void Analyze_ReportsCriticalLowMemory()
    {
        var snapshot = CreateSnapshot(totalMemory: 1000, availableMemory: 40);

        var finding = Assert.Single(DiagnosticAnalyzer.Analyze(snapshot));

        Assert.Equal(DiagnosticSeverity.Critical, finding.Severity);
        Assert.Equal("MEMORY_LOW_CRITICAL", finding.Code);
    }

    [Fact]
    public void Analyze_ReportsWarningForLowDiskSpace()
    {
        var snapshot = CreateSnapshot(
            totalMemory: 1000,
            availableMemory: 500,
            volumes: [new StorageVolume("C:", "System", 1000, 80)]);

        var finding = Assert.Single(DiagnosticAnalyzer.Analyze(snapshot));

        Assert.Equal(DiagnosticSeverity.Warning, finding.Severity);
        Assert.StartsWith("DISK_SPACE_WARNING", finding.Code);
    }

    [Fact]
    public void Analyze_SkipsUnavailableOrInvalidMeasurements()
    {
        var snapshot = CreateSnapshot(
            totalMemory: 0,
            availableMemory: 0,
            volumes: [new StorageVolume("D:", "Data", 100, 120)]);

        Assert.Empty(DiagnosticAnalyzer.Analyze(snapshot));
    }

    [Fact]
    public void Analyze_SkipsUnavailableMemoryReading()
    {
        var snapshot = CreateSnapshot(totalMemory: 1000, availableMemory: 0);

        Assert.Empty(DiagnosticAnalyzer.Analyze(snapshot));
    }

    [Fact]
    public void Analyze_ReturnsNoFindingsWhenResourcesAreHealthy()
    {
        var snapshot = CreateSnapshot(
            totalMemory: 1000,
            availableMemory: 500,
            volumes: [new StorageVolume("C:", "System", 1000, 500)]);

        Assert.Empty(DiagnosticAnalyzer.Analyze(snapshot));
    }

    private static SystemSnapshot CreateSnapshot(
        ulong totalMemory,
        ulong availableMemory,
        IReadOnlyList<StorageVolume>? volumes = null) =>
        new(
            DateTimeOffset.UtcNow,
            "Windows",
            "Test-PC",
            "Test CPU",
            8,
            20,
            totalMemory,
            availableMemory,
            volumes ?? [],
            [],
            "Not tested");
}
