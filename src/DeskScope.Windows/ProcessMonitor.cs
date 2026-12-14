using System.ComponentModel;
using System.Diagnostics;
using DeskScope.Core.Metrics;

namespace DeskScope.Windows;

/// <summary>
/// Reads a best-effort process snapshot. CPU percentages are calculated from
/// consecutive samples and normalized to total logical-processor capacity.
/// No process is suspended, terminated, or modified.
/// </summary>
public sealed class ProcessMonitor
{
    private readonly Dictionary<int, PreviousProcessSample> _previousSamples = [];

    public IReadOnlyList<ProcessMemorySummary> ReadTop(int limit = 10, bool sortByCpu = false)
    {
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        var now = Stopwatch.GetTimestamp();
        var logicalProcessors = Math.Max(1, Environment.ProcessorCount);
        var seenProcessIds = new HashSet<int>();
        var summaries = new List<ProcessMemorySummary>();

        foreach (var process in Process.GetProcesses())
        {
            try
            {
                var processId = process.Id;
                var startTimeTicks = process.StartTime.ToUniversalTime().Ticks;
                var cpuTime = process.TotalProcessorTime;
                var workingSet = Math.Max(0, process.WorkingSet64);
                var cpuPercent = (double?)null;

                if (_previousSamples.TryGetValue(processId, out var previous) &&
                    previous.StartTimeTicks == startTimeTicks)
                {
                    var elapsed = Stopwatch.GetElapsedTime(previous.Timestamp, now);
                    cpuPercent = ProcessCpuUsageCalculator.CalculatePercent(
                        cpuTime - previous.CpuTime,
                        elapsed,
                        logicalProcessors);
                }

                _previousSamples[processId] = new PreviousProcessSample(startTimeTicks, cpuTime, now);
                seenProcessIds.Add(processId);
                summaries.Add(new ProcessMemorySummary(processId, process.ProcessName, workingSet, cpuPercent));
            }
            catch (InvalidOperationException)
            {
                // The process may exit while being inspected.
            }
            catch (Win32Exception)
            {
                // Windows may deny access to some process metadata.
            }
            catch (NotSupportedException)
            {
                // Some process metadata is unavailable on specific process types.
            }
            finally
            {
                process.Dispose();
            }
        }

        foreach (var staleId in _previousSamples.Keys.Where(id => !seenProcessIds.Contains(id)).ToArray())
        {
            _previousSamples.Remove(staleId);
        }

        var ordered = sortByCpu
            ? summaries.OrderByDescending(process => process.CpuUsagePercent ?? -1)
                .ThenByDescending(process => process.WorkingSetBytes)
            : summaries.OrderByDescending(process => process.WorkingSetBytes)
                .ThenByDescending(process => process.CpuUsagePercent ?? -1);

        return ordered
            .ThenBy(process => process.Name, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .ToArray();
    }

    private sealed record PreviousProcessSample(long StartTimeTicks, TimeSpan CpuTime, long Timestamp);
}

public sealed record ProcessMemorySummary(
    int ProcessId,
    string Name,
    long WorkingSetBytes,
    double? CpuUsagePercent);
