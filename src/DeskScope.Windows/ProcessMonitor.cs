using System.ComponentModel;
using System.Diagnostics;

namespace DeskScope.Windows;

/// <summary>
/// Reads a small, best-effort view of processes using the most working-set memory.
/// No process is suspended, terminated, or modified.
/// </summary>
public static class ProcessMonitor
{
    public static IReadOnlyList<ProcessMemorySummary> ReadTopByMemory(int limit = 10)
    {
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        var summaries = new List<ProcessMemorySummary>();
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                summaries.Add(new ProcessMemorySummary(
                    process.Id,
                    process.ProcessName,
                    Math.Max(0, process.WorkingSet64)));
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

        return summaries
            .OrderByDescending(process => process.WorkingSetBytes)
            .ThenBy(process => process.Name, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .ToArray();
    }
}

public sealed record ProcessMemorySummary(
    int ProcessId,
    string Name,
    long WorkingSetBytes);
