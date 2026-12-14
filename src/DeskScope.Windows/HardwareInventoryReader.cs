using System.Management;
using System.Net.NetworkInformation;

namespace DeskScope.Windows;

/// <summary>Reads descriptive hardware inventory from Windows WMI without collecting device serial numbers.</summary>
public static class HardwareInventoryReader
{
    public static IReadOnlyList<HardwareInventoryItem> Read()
    {
        var items = new List<HardwareInventoryItem>();
        ReadQuery(items, "Computer", "SELECT Manufacturer, Model, SystemType FROM Win32_ComputerSystem", item =>
        {
            Add(items, "Computer", "Manufacturer", Value(item, "Manufacturer"));
            Add(items, "Computer", "Model", Value(item, "Model"));
            Add(items, "Computer", "System type", Value(item, "SystemType"));
        });
        ReadQuery(items, "Operating system", "SELECT Caption, Version, BuildNumber, OSArchitecture, InstallDate, LastBootUpTime FROM Win32_OperatingSystem", item =>
        {
            Add(items, "Operating system", "Edition", Value(item, "Caption"));
            Add(items, "Operating system", "Version", Value(item, "Version"));
            Add(items, "Operating system", "Build", Value(item, "BuildNumber"));
            Add(items, "Operating system", "Architecture", Value(item, "OSArchitecture"));
            Add(items, "Operating system", "Install date", FormatWmiDate(Value(item, "InstallDate")));
            Add(items, "Operating system", "Last boot", FormatWmiDateTime(Value(item, "LastBootUpTime")));
        });
        ReadQuery(items, "Processor", "SELECT Name, Manufacturer, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed, SocketDesignation FROM Win32_Processor", item =>
        {
            Add(items, "Processor", "Model", Value(item, "Name"));
            Add(items, "Processor", "Manufacturer", Value(item, "Manufacturer"));
            Add(items, "Processor", "Physical cores", Value(item, "NumberOfCores"));
            Add(items, "Processor", "Logical processors", Value(item, "NumberOfLogicalProcessors"));
            var speed = Value(item, "MaxClockSpeed");
            Add(items, "Processor", "Maximum reported clock", speed == "Not reported" ? speed : $"{speed} MHz");
            Add(items, "Processor", "Socket", Value(item, "SocketDesignation"));
        });
        ReadQuery(items, "Memory", "SELECT Capacity, Speed, ConfiguredClockSpeed, Manufacturer, PartNumber, DeviceLocator FROM Win32_PhysicalMemory", item =>
        {
            var capacity = Value(item, "Capacity");
            var capacityText = ulong.TryParse(capacity, out var bytes) ? FormatBytes(bytes) : "Not reported";
            var locator = Value(item, "DeviceLocator");
            var label = locator == "Not reported" ? "Memory module" : locator;
            Add(items, "Memory module", label, capacityText);
            Add(items, "Memory module", $"{label} speed", FormatMhz(Value(item, "ConfiguredClockSpeed"), Value(item, "Speed")));
            Add(items, "Memory module", $"{label} manufacturer", Value(item, "Manufacturer"));
            Add(items, "Memory module", $"{label} part number", Value(item, "PartNumber"));
        });
        ReadQuery(items, "Motherboard", "SELECT Manufacturer, Product FROM Win32_BaseBoard", item =>
        {
            Add(items, "Motherboard", "Manufacturer", Value(item, "Manufacturer"));
            Add(items, "Motherboard", "Product", Value(item, "Product"));
        });
        ReadQuery(items, "Firmware", "SELECT Manufacturer, SMBIOSBIOSVersion, ReleaseDate FROM Win32_BIOS", item =>
        {
            Add(items, "Firmware", "BIOS manufacturer", Value(item, "Manufacturer"));
            Add(items, "Firmware", "BIOS version", Value(item, "SMBIOSBIOSVersion"));
            Add(items, "Firmware", "BIOS release date", FormatWmiDate(Value(item, "ReleaseDate")));
        });
        ReadNetworkAdapters(items);
        return items;
    }

    private static void ReadNetworkAdapters(List<HardwareInventoryItem> items)
    {
        try
        {
            foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                    continue;

                try
                {
                    var speed = adapter.Speed > 0 ? FormatLinkSpeed(adapter.Speed) : "Speed not reported";
                    var value = $"{adapter.NetworkInterfaceType} · {adapter.OperationalStatus} · {speed}";
                    Add(items, "Network adapter", adapter.Name, value);
                }
                catch (NetworkInformationException)
                {
                    Add(items, "Network adapter", adapter.Name, "Some adapter details are unavailable");
                }
            }
        }
        catch (NetworkInformationException)
        {
            Add(items, "Network adapter", "Status", "Windows did not provide network adapter information");
        }
    }

    private static string FormatLinkSpeed(long bitsPerSecond)
    {
        const double megabit = 1_000_000d;
        const double gigabit = 1_000_000_000d;
        return bitsPerSecond >= gigabit
            ? $"{bitsPerSecond / gigabit:0.##} Gbps"
            : $"{bitsPerSecond / megabit:0.##} Mbps";
    }

    private static void ReadQuery(List<HardwareInventoryItem> items, string category, string query, Action<ManagementBaseObject> read)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(query);
            using var results = searcher.Get();
            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    try { read(item); }
                    catch (ManagementException) { Add(items, category, "Status", "Some details are unavailable"); }
                }
            }
        }
        catch (Exception) { Add(items, category, "Status", "Windows did not provide this information"); }
    }

    private static string Value(ManagementBaseObject item, string property)
    {
        var value = item[property]?.ToString()?.Trim();
        return string.IsNullOrWhiteSpace(value) ? "Not reported" : value;
    }

    private static void Add(List<HardwareInventoryItem> items, string category, string name, string value)
    {
        if (!string.IsNullOrWhiteSpace(value)) items.Add(new HardwareInventoryItem(category, name, value));
    }

    private static string FormatMhz(string configured, string fallback)
    {
        var value = configured != "Not reported" ? configured : fallback;
        return value == "Not reported" ? value : $"{value} MHz";
    }

    private static string FormatBytes(ulong bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1) { size /= 1024; unit++; }
        return $"{size:0.##} {units[unit]}";
    }

    private static string FormatWmiDate(string value)
    {
        if (value == "Not reported") return value;
        try { return ManagementDateTimeConverter.ToDateTime(value).ToString("yyyy-MM-dd"); }
        catch (Exception) { return "Not reported"; }
    }

    private static string FormatWmiDateTime(string value)
    {
        if (value == "Not reported") return value;
        try { return ManagementDateTimeConverter.ToDateTime(value).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"); }
        catch (Exception) { return "Not reported"; }
    }
}

public sealed record HardwareInventoryItem(string Category, string Name, string Value);
