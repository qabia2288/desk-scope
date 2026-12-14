using DeskScope.Core.Diagnostics;
using DeskScope.Core.Models;
using DeskScope.Core.Reports;
using Xunit;

namespace DeskScope.Core.Tests;

public sealed class DiagnosticReportWriterTests
{
    [Fact]
    public void CreateJson_ExcludesMachineNameAndVolumeLabel()
    {
        var snapshot = CreateSnapshot();
        var json = DiagnosticReportWriter.CreateJson(snapshot, []);

        Assert.DoesNotContain("Private-Workstation", json);
        Assert.DoesNotContain("Personal Files", json);
        Assert.Contains("\"schemaVersion\": 2", json);
        Assert.Contains("\"fileSystem\": \"NTFS\"", json);
        Assert.Contains("\"driveType\": \"Fixed\"", json);
        Assert.Contains("\"volume\"", json);
    }

    [Fact]
    public void CreateHtml_ExcludesMachineNameAndVolumeLabel()
    {
        var snapshot = CreateSnapshot();
        var html = DiagnosticReportWriter.CreateHtml(snapshot, []);

        Assert.DoesNotContain("Private-Workstation", html);
        Assert.DoesNotContain("Personal Files", html);
        Assert.Contains("C:\\\\", html);
    }

    [Fact]
    public void CreateHtml_EncodesUntrustedDiagnosticText()
    {
        var snapshot = CreateSnapshot();
        var finding = new DiagnosticFinding(
            "TEST",
            "<img src=x onerror=alert(1)>",
            "<script>alert(1)</script>",
            DiagnosticSeverity.Warning);

        var html = DiagnosticReportWriter.CreateHtml(snapshot, [finding]);

        Assert.DoesNotContain("<img src=x onerror=alert(1)>", html);
        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.Contains("&lt;img", html);
        Assert.Contains("&lt;script&gt;", html);
    }

    [Fact]
    public void CreateHtml_EncodesUntrustedHardwareText()
    {
        var snapshot = CreateSnapshot(processor: "<script>alert(1)</script>");
        var html = DiagnosticReportWriter.CreateHtml(snapshot, []);

        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.Contains("&lt;script&gt;", html);
    }

    [Fact]
    public void CreateHtml_IncludesDiagnosticFinding()
    {
        var snapshot = CreateSnapshot();
        var finding = new DiagnosticFinding(
            "DISK_SPACE_WARNING_C:",
            "Low free space",
            "Review files before removing anything.",
            DiagnosticSeverity.Warning);

        var html = DiagnosticReportWriter.CreateHtml(snapshot, [finding]);

        Assert.Contains("Low free space", html);
        Assert.Contains("Warning", html);
    }

    private static SystemSnapshot CreateSnapshot(string processor = "Test CPU") =>
        new(
            DateTimeOffset.Parse("2026-12-14T10:00:00Z"),
            "Windows 11",
            "Private-Workstation",
            processor,
            8,
            12.5,
            16_000,
            8_000,
            [new StorageVolume("C:\\", "Personal Files", 1000, 500, "Fixed", "NTFS")],
            [],
            "Test");
}
