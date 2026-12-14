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
    IReadOnlyList<StorageVolume> Volumes,
    IReadOnlyList<GraphicsAdapter> GraphicsAdapters,
    string GraphicsAdapterNote);

public sealed record StorageVolume(
    string Name,
    string Label,
    ulong TotalBytes,
    ulong AvailableBytes,
    string DriveType = "Unknown",
    string FileSystem = "Not reported")
{
    public double UsedPercent =>
        TotalBytes == 0 || AvailableBytes > TotalBytes
            ? 0
            : (double)(TotalBytes - AvailableBytes) / TotalBytes * 100;
}

public sealed record GraphicsAdapter(
    string Name,
    string DriverVersion,
    string VideoProcessor,
    string Status);
