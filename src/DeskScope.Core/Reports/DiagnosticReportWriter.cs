using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using DeskScope.Core.Diagnostics;
using DeskScope.Core.Models;

namespace DeskScope.Core.Reports;

/// <summary>
/// Builds user-requested reports. Hostname and volume labels are intentionally excluded
/// to reduce accidental disclosure of personal device identifiers.
/// </summary>
public static class DiagnosticReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string CreateJson(
        SystemSnapshot snapshot,
        IReadOnlyList<DiagnosticFinding> findings)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(findings);

        var report = new
        {
            schemaVersion = 2,
            generatedAtUtc = snapshot.CapturedAt,
            privacy = new
            {
                machineNameIncluded = false,
                volumeLabelsIncluded = false,
                reportCreatedOnlyOnUserRequest = true
            },
            system = new
            {
                operatingSystem = snapshot.OperatingSystem,
                processor = snapshot.ProcessorName,
                logicalProcessorCount = snapshot.LogicalProcessorCount,
                systemCpuUsagePercent = snapshot.SystemCpuUsagePercent,
                totalMemoryBytes = snapshot.TotalMemoryBytes,
                availableMemoryBytes = snapshot.AvailableMemoryBytes
            },
            storage = snapshot.Volumes.Select(volume => new
            {
                volume = volume.Name,
                totalBytes = volume.TotalBytes,
                availableBytes = volume.AvailableBytes,
                usedPercent = volume.UsedPercent,
                driveType = volume.DriveType,
                fileSystem = volume.FileSystem
            }),
            graphics = snapshot.GraphicsAdapters.Select(adapter => new
            {
                name = adapter.Name,
                driverVersion = adapter.DriverVersion,
                videoProcessor = adapter.VideoProcessor,
                status = adapter.Status
            }),
            diagnostics = findings.Select(finding => new
            {
                code = finding.Code,
                title = finding.Title,
                description = finding.Description,
                severity = finding.Severity.ToString()
            })
        };

        return JsonSerializer.Serialize(report, JsonOptions);
    }

    public static string CreateHtml(
        SystemSnapshot snapshot,
        IReadOnlyList<DiagnosticFinding> findings)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(findings);

        static string E(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
        static string Bytes(ulong value) => $"{value / 1_073_741_824d:0.##} GB";

        var diagnostics = findings.Count == 0
            ? "<p>No resource warnings were detected by the basic checks.</p>"
            : "<ul>" + string.Join("", findings.Select(finding =>
                $"<li><strong>{E(finding.Severity.ToString())}: {E(finding.Title)}</strong><br>{E(finding.Description)}</li>")) + "</ul>";

        var volumes = string.Join("", snapshot.Volumes.Select(volume =>
            $"<tr><td>{E(volume.Name)}</td><td>{E(Bytes(volume.TotalBytes))}</td><td>{E(Bytes(volume.AvailableBytes))}</td><td>{volume.UsedPercent:0.#}%</td><td>{E(volume.FileSystem)}</td><td>{E(volume.DriveType)}</td></tr>"));

        var graphics = snapshot.GraphicsAdapters.Count == 0
            ? "<p>Windows did not report graphics adapter details.</p>"
            : "<ul>" + string.Join("", snapshot.GraphicsAdapters.Select(adapter =>
                $"<li><strong>{E(adapter.Name)}</strong> — driver {E(adapter.DriverVersion)}; {E(adapter.VideoProcessor)}; status {E(adapter.Status)}</li>")) + "</ul>";

        return $$"""
        <!doctype html>
        <html lang="en">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <title>DeskScope diagnostic report</title>
          <style>
            body{font:15px/1.6 system-ui,sans-serif;max-width:900px;margin:40px auto;padding:0 20px;color:#202633}
            h1{font-size:28px}h2{margin-top:30px}table{border-collapse:collapse;width:100%}
            th,td{text-align:left;padding:9px;border-bottom:1px solid #ddd}
            .muted{color:#667085}.notice{padding:12px;background:#f2f5fa;border-radius:8px}
          </style>
        </head>
        <body>
          <h1>DeskScope diagnostic report</h1>
          <p class="muted">Generated {{E(snapshot.CapturedAt.ToUniversalTime().ToString("u"))}} · Schema version 2</p>
          <p class="notice">This report was created locally after a user action. Machine name and volume labels are not included. Review the report before sharing it.</p>
          <h2>System</h2>
          <ul>
            <li>Operating system: {{E(snapshot.OperatingSystem)}}</li>
            <li>Processor: {{E(snapshot.ProcessorName)}}</li>
            <li>Logical processors: {{snapshot.LogicalProcessorCount}}</li>
            <li>System CPU: {{snapshot.SystemCpuUsagePercent:0.#}}%</li>
            <li>Physical memory: {{E(Bytes(snapshot.TotalMemoryBytes))}} total; {{E(Bytes(snapshot.AvailableMemoryBytes))}} available</li>
          </ul>
          <h2>Storage</h2>
          <table><thead><tr><th>Volume</th><th>Total</th><th>Available</th><th>Used</th><th>File system</th><th>Drive type</th></tr></thead><tbody>{{volumes}}</tbody></table>
          <h2>Graphics adapters</h2>
          {{graphics}}
          <h2>Diagnostics</h2>
          {{diagnostics}}
          <p class="muted">DeskScope checks are advisory. This report does not certify hardware health or recommend automatic repair.</p>
        </body>
        </html>
        """;
    }
}
