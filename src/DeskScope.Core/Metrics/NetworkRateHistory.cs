namespace DeskScope.Core.Metrics;

/// <summary>
/// Keeps a bounded, in-memory history of network throughput samples for the current app session.
/// Samples are not persisted or transmitted.
/// </summary>
public sealed class NetworkRateHistory
{
    private readonly int _capacity;
    private readonly Queue<NetworkRateHistorySample> _samples = new();

    public NetworkRateHistory(int capacity = 60)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");
        }

        _capacity = capacity;
    }

    public IReadOnlyList<NetworkRateHistorySample> Samples => _samples.ToArray();

    public NetworkRateHistorySample Add(DateTimeOffset capturedAt, NetworkRate rate)
    {
        ArgumentNullException.ThrowIfNull(rate);

        var sample = new NetworkRateHistorySample(
            capturedAt,
            Normalize(rate.BytesReceivedPerSecond),
            Normalize(rate.BytesSentPerSecond));
        _samples.Enqueue(sample);

        while (_samples.Count > _capacity)
        {
            _samples.Dequeue();
        }

        return sample;
    }

    private static double Normalize(double value) =>
        double.IsFinite(value) && value > 0 ? value : 0;
}

public sealed record NetworkRateHistorySample(
    DateTimeOffset CapturedAt,
    double BytesReceivedPerSecond,
    double BytesSentPerSecond);
