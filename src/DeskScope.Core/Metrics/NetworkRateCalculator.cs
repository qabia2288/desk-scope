namespace DeskScope.Core.Metrics;

/// <summary>Calculates aggregate network throughput from cumulative interface byte counters.</summary>
public static class NetworkRateCalculator
{
    public static NetworkRate Calculate(
        ulong previousReceived,
        ulong previousSent,
        ulong currentReceived,
        ulong currentSent,
        TimeSpan elapsed)
    {
        if (elapsed <= TimeSpan.Zero || !double.IsFinite(elapsed.TotalSeconds))
        {
            return new NetworkRate(0, 0);
        }

        var receivedDelta = currentReceived >= previousReceived
            ? currentReceived - previousReceived
            : 0;
        var sentDelta = currentSent >= previousSent
            ? currentSent - previousSent
            : 0;

        return new NetworkRate(
            receivedDelta / elapsed.TotalSeconds,
            sentDelta / elapsed.TotalSeconds);
    }
}

public sealed record NetworkRate(double BytesReceivedPerSecond, double BytesSentPerSecond);
