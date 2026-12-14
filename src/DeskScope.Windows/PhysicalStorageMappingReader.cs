using System.Management;

namespace DeskScope.Windows;

/// <summary>
/// Maps mounted logical volumes to physical disk indexes using Windows WMI association classes.
/// Missing or inaccessible associations are reported as unavailable; no mapping is inferred.
/// </summary>
public static class PhysicalStorageMappingReader
{
    public static PhysicalStorageMappingResult Read()
    {
        try
        {
            var partitionToDisk = new Dictionary<string, PartitionInfo>(StringComparer.OrdinalIgnoreCase);
            using (var searcher = new ManagementObjectSearcher("SELECT Antecedent, Dependent FROM Win32_DiskDriveToDiskPartition"))
            using (var associations = searcher.Get())
            {
                foreach (ManagementObject association in associations)
                {
                    using (association)
                    {
                        try
                        {
                            var diskPath = association["Antecedent"]?.ToString();
                            var partitionPath = association["Dependent"]?.ToString();
                            if (string.IsNullOrWhiteSpace(diskPath) || string.IsNullOrWhiteSpace(partitionPath)) continue;
                            using var disk = new ManagementObject(diskPath);
                            using var partition = new ManagementObject(partitionPath);
                            disk.Get();
                            partition.Get();
                            if (int.TryParse(disk["Index"]?.ToString(), out var diskIndex) &&
                                partition["DeviceID"]?.ToString() is { Length: > 0 } partitionId)
                            {
                                int? partitionIndex = int.TryParse(partition["Index"]?.ToString(), out var parsedIndex)
                                    ? parsedIndex
                                    : null;
                                ulong? partitionSize = ulong.TryParse(partition["Size"]?.ToString(), out var parsedSize)
                                    ? parsedSize
                                    : null;
                                partitionToDisk[partitionId] = new PartitionInfo(
                                    diskIndex,
                                    partitionIndex,
                                    partitionSize,
                                    partition["Type"]?.ToString() ?? "Not reported",
                                    ReadNullableBoolean(partition["BootPartition"]),
                                    ReadNullableBoolean(partition["PrimaryPartition"]));
                            }
                        }
                        catch (ManagementException) { }
                        catch (UnauthorizedAccessException) { }
                    }
                }
            }

            var mappings = new List<PhysicalStorageVolumeMapping>();
            using (var searcher = new ManagementObjectSearcher("SELECT Antecedent, Dependent FROM Win32_LogicalDiskToPartition"))
            using (var associations = searcher.Get())
            {
                foreach (ManagementObject association in associations)
                {
                    using (association)
                    {
                        try
                        {
                            var partitionPath = association["Antecedent"]?.ToString();
                            var logicalDiskPath = association["Dependent"]?.ToString();
                            if (string.IsNullOrWhiteSpace(partitionPath) || string.IsNullOrWhiteSpace(logicalDiskPath)) continue;
                            using var partition = new ManagementObject(partitionPath);
                            using var logicalDisk = new ManagementObject(logicalDiskPath);
                            partition.Get();
                            logicalDisk.Get();
                            var partitionId = partition["DeviceID"]?.ToString();
                            var driveLetter = logicalDisk["DeviceID"]?.ToString();
                            if (!string.IsNullOrWhiteSpace(partitionId) && !string.IsNullOrWhiteSpace(driveLetter) &&
                                partitionToDisk.TryGetValue(partitionId, out var partitionInfo))
                                mappings.Add(new PhysicalStorageVolumeMapping(
                                    partitionInfo.DiskIndex,
                                    driveLetter,
                                    partitionInfo.PartitionIndex,
                                    partitionInfo.SizeBytes,
                                    partitionInfo.Type,
                                    partitionInfo.IsBootPartition,
                                    partitionInfo.IsPrimaryPartition));
                        }
                        catch (ManagementException) { }
                        catch (UnauthorizedAccessException) { }
                    }
                }
            }

            var distinctMappings = mappings
                .GroupBy(item => (item.DiskIndex, item.DriveLetter), new MappingKeyComparer())
                .Select(group => group.First())
                .OrderBy(item => item.DiskIndex)
                .ThenBy(item => item.DriveLetter, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            return new PhysicalStorageMappingResult(true, distinctMappings);
        }
        catch (Exception)
        {
            return new PhysicalStorageMappingResult(false, []);
        }
    }

    private static bool? ReadNullableBoolean(object? value) =>
        bool.TryParse(value?.ToString(), out var parsed) ? parsed : null;

    private sealed record PartitionInfo(
        int DiskIndex,
        int? PartitionIndex,
        ulong? SizeBytes,
        string Type,
        bool? IsBootPartition,
        bool? IsPrimaryPartition);

    private sealed class MappingKeyComparer : IEqualityComparer<(int DiskIndex, string DriveLetter)>
    {
        public bool Equals((int DiskIndex, string DriveLetter) x, (int DiskIndex, string DriveLetter) y) =>
            x.DiskIndex == y.DiskIndex && string.Equals(x.DriveLetter, y.DriveLetter, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((int DiskIndex, string DriveLetter) value) =>
            HashCode.Combine(value.DiskIndex, StringComparer.OrdinalIgnoreCase.GetHashCode(value.DriveLetter));
    }
}

public sealed record PhysicalStorageVolumeMapping(\n    int DiskIndex,\n    string DriveLetter,\n    int? PartitionIndex,\n    ulong? PartitionSizeBytes,\n    string PartitionType,\n    bool? IsBootPartition,\n    bool? IsPrimaryPartition);
public sealed record PhysicalStorageMappingResult(bool IsAvailable, IReadOnlyList<PhysicalStorageVolumeMapping> Mappings);
