using DeskScope.Core.Models;

namespace DeskScope.Core.Diagnostics;

/// <summary>
/// Evaluates simple, read-only resource thresholds. These checks are advisory and never
/// modify the device. Missing or invalid measurements are skipped rather than guessed.
/// </summary>
public static class DiagnosticAnalyzer
{
    private const double CriticalFreePercent = 5;
    private const double WarningFreePercent = 10;

    public static IReadOnlyList<DiagnosticFinding> Analyze(SystemSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var findings = new List<DiagnosticFinding>();

        // A zero reading is treated as unavailable: GlobalMemoryStatusEx can fail
        // and the collector deliberately returns zero rather than inventing a value.
        if (snapshot.TotalMemoryBytes > 0 &&
            snapshot.AvailableMemoryBytes > 0 &&
            snapshot.AvailableMemoryBytes <= snapshot.TotalMemoryBytes)
        {
            var availablePercent = (double)snapshot.AvailableMemoryBytes /
                                  snapshot.TotalMemoryBytes * 100;

            if (availablePercent <= CriticalFreePercent)
            {
                findings.Add(new DiagnosticFinding(
                    "MEMORY_LOW_CRITICAL",
                    "Very little memory is available",
                    $"Only {availablePercent:0.#}% of physical memory is currently available. Closing unused applications may help.",
                    DiagnosticSeverity.Critical));
            }
            else if (availablePercent <= WarningFreePercent)
            {
                findings.Add(new DiagnosticFinding(
                    "MEMORY_LOW_WARNING",
                    "Available memory is getting low",
                    $"About {availablePercent:0.#}% of physical memory is currently available.",
                    DiagnosticSeverity.Warning));
            }
        }

        foreach (var volume in snapshot.Volumes)
        {
            if (volume.TotalBytes == 0 || volume.AvailableBytes > volume.TotalBytes)
            {
                continue;
            }

            var freePercent = (double)volume.AvailableBytes / volume.TotalBytes * 100;
            if (freePercent <= CriticalFreePercent)
            {
                findings.Add(new DiagnosticFinding(
                    $"DISK_SPACE_CRITICAL_{volume.Name}",
                    $"Very little free space on {volume.Name}",
                    $"Only {freePercent:0.#}% of this volume is free. Review files before removing anything.",
                    DiagnosticSeverity.Critical));
            }
            else if (freePercent <= WarningFreePercent)
            {
                findings.Add(new DiagnosticFinding(
                    $"DISK_SPACE_WARNING_{volume.Name}",
                    $"Free space is getting low on {volume.Name}",
                    $"About {freePercent:0.#}% of this volume is free.",
                    DiagnosticSeverity.Warning));
            }
        }

        return findings
            .OrderByDescending(finding => finding.Severity)
            .ThenBy(finding => finding.Title, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
