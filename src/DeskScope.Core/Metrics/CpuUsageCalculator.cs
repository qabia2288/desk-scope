namespace DeskScope.Core.Metrics;

public static class CpuUsageCalculator
{
    /// <summary>
    /// Calculates total CPU busy time as a percentage.
    /// Windows kernel time includes idle time, so total time is kernel + user.
    /// </summary>
    public static double CalculatePercent(ulong idleDelta, ulong kernelDelta, ulong userDelta)
    {
        var total = (double)kernelDelta + userDelta;
        if (total <= 0 || idleDelta > total)
        {
            return 0;
        }

        var busy = total - idleDelta;
        return Math.Clamp(busy / total * 100, 0, 100);
    }
}
