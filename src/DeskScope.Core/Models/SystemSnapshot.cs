namespace DeskScope.Core.Models;

public sealed record SystemSnapshot(
    DateTimeOffset CapturedAt,
    string OperatingSystem,
    string MachineName,
    string ProcessorName,
    int LogicalProcessorCount,
    double SystemCpuUsagePercent,
    ulong TotalMemoryBytes,
    ulong AvailableMemoryBytes,
    IReadOnlyList<StorageVolume> Volumes);

public sealed record StorageVolume(string Name, string Label, ulong TotalBytes, ulong AvailableBytes)
{
    public double UsedPercent =>
        TotalBytes == 0 ? 0 : (double)(TotalBytes - AvailableBytes) / TotalBytes * 100;
}
