namespace DeskScope.Core.Metrics;

/// <summary>Calculates a process CPU percentage normalized to total machine capacity.</summary>
public static class ProcessCpuUsageCalculator
{
    public static double CalculatePercent(TimeSpan cpuTimeDelta, TimeSpan elapsed, int logicalProcessorCount)
    {
        if (cpuTimeDelta <= TimeSpan.Zero || elapsed <= TimeSpan.Zero || logicalProcessorCount <= 0)
        {
            return 0;
        }

        var percent = cpuTimeDelta.TotalSeconds / (elapsed.TotalSeconds * logicalProcessorCount) * 100;
        return Math.Clamp(percent, 0, 100);
    }
}
