using System.Management;

namespace DeskScope.Windows;

/// <summary>
/// Reads non-unique physical disk descriptors from WMI. No serial numbers or health status are queried.
/// </summary>
public static class PhysicalStorageDeviceReader
{
    public static IReadOnlyList<PhysicalStorageDevice> Read()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Index, Model, Manufacturer, InterfaceType, MediaType, Size FROM Win32_DiskDrive");
            using var results = searcher.Get();

            var devices = new List<PhysicalStorageDevice>();
            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    try
                    {
                        var indexText = ReadString(item, "Index");
                        var index = int.TryParse(indexText, out var parsedIndex) ? parsedIndex : devices.Count;
                        var sizeText = ReadString(item, "Size");
                        ulong? capacity = ulong.TryParse(sizeText, out var parsedCapacity)
                            ? parsedCapacity
                            : null;

                        devices.Add(new PhysicalStorageDevice(
                            index,
                            ReadString(item, "Model"),
                            ReadString(item, "Manufacturer"),
                            ReadString(item, "InterfaceType"),
                            ReadString(item, "MediaType"),
                            capacity));
                    }
                    catch (ManagementException)
                    {
                        // One inaccessible WMI row must not hide other physical disks.
                    }
                }
            }

            return devices.OrderBy(device => device.Index).ToArray();
        }
        catch (Exception)
        {
            // Physical device metadata is optional; mounted volume information remains available.
            return [];
        }
    }

    private static string ReadString(ManagementBaseObject source, string propertyName)
    {
        var value = source[propertyName]?.ToString()?.Trim();
        return string.IsNullOrWhiteSpace(value) ? "Not reported" : value;
    }
}

public sealed record PhysicalStorageDevice(
    int Index,
    string Model,
    string Manufacturer,
    string InterfaceType,
    string MediaType,
    ulong? CapacityBytes);
