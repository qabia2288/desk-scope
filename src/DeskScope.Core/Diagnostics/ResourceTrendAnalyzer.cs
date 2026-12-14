using DeskScope.Core.Metrics;

namespace DeskScope.Core.Diagnostics;

/// <summary>
/// Detects sustained high CPU or memory use from recent in-session samples.
/// This is advisory and does not infer a cause or make system changes.
/// </summary>
public static class ResourceTrendAnalyzer
{
    private const double HighUsagePercent = 90;

    public static IReadOnlyList<DiagnosticFinding> Analyze(
        IReadOnlyList<ResourceHistorySample> samples,
        int consecutiveSamples = 3)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (consecutiveSamples <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(consecutiveSamples));
        }

        if (samples.Count < consecutiveSamples)
        {
            return [];
        }

        var recent = samples.Skip(samples.Count - consecutiveSamples).ToArray();
        var findings = new List<DiagnosticFinding>();

        if (recent.All(sample =>
                double.IsFinite(sample.CpuUsagePercent) &&
                sample.CpuUsagePercent >= HighUsagePercent))
        {
            findings.Add(new DiagnosticFinding(
                "CPU_USAGE_SUSTAINED_HIGH",
                "CPU usage has remained high",
                $"System CPU usage has been at or above {HighUsagePercent:0}% for the last {consecutiveSamples} samples. Check which applications are active.",
                DiagnosticSeverity.Warning));
        }

        if (recent.All(sample =>
                sample.MemoryUsedPercent is double memory &&
                double.IsFinite(memory) &&
                memory >= HighUsagePercent))
        {
            findings.Add(new DiagnosticFinding(
                "MEMORY_USAGE_SUSTAINED_HIGH",
                "Memory usage has remained high",
                $"Physical memory usage has been at or above {HighUsagePercent:0}% for the last {consecutiveSamples} samples.",
                DiagnosticSeverity.Warning));
        }

        return findings;
    }
}
