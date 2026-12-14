using DeskScope.Core.Models;

namespace DeskScope.Core.Metrics;

/// <summary>
/// Keeps a bounded, in-memory history of resource samples for the current app session.
/// Samples are not persisted or transmitted.
/// </summary>
public sealed class SnapshotHistory
{
    private readonly int _capacity;
    private readonly Queue<ResourceHistorySample> _samples = new();

    public SnapshotHistory(int capacity = 60)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");
        }

        _capacity = capacity;
    }

    public IReadOnlyList<ResourceHistorySample> Samples => _samples.ToArray();

    public ResourceHistorySample Add(SystemSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var cpu = double.IsFinite(snapshot.SystemCpuUsagePercent)
            ? Math.Clamp(snapshot.SystemCpuUsagePercent, 0, 100)
            : 0;

        double? memoryUsed = null;
        if (snapshot.TotalMemoryBytes > 0 &&
            snapshot.AvailableMemoryBytes <= snapshot.TotalMemoryBytes)
        {
            memoryUsed = 100d -
                (double)snapshot.AvailableMemoryBytes / snapshot.TotalMemoryBytes * 100d;
            memoryUsed = Math.Clamp(memoryUsed.Value, 0, 100);
        }

        var sample = new ResourceHistorySample(snapshot.CapturedAt, cpu, memoryUsed);
        _samples.Enqueue(sample);

        while (_samples.Count > _capacity)
        {
            _samples.Dequeue();
        }

        return sample;
    }
}

public sealed record ResourceHistorySample(
    DateTimeOffset CapturedAt,
    double CpuUsagePercent,
    double? MemoryUsedPercent);
