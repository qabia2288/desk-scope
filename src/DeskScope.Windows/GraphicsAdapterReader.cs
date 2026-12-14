using System.Management;
using DeskScope.Core.Models;

namespace DeskScope.Windows;

/// <summary>
/// Reads basic graphics adapter metadata through the read-only Windows WMI provider.
/// Temperature and utilization are intentionally not inferred from these properties.
/// </summary>
internal static class GraphicsAdapterReader
{
    private const string UnavailableNote =
        "GPU information is unavailable because Windows Management Instrumentation did not provide a response.";

    public static GraphicsAdapterReadResult Read()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, DriverVersion, VideoProcessor, Status FROM Win32_VideoController");
            using var results = searcher.Get();

            var adapters = new List<GraphicsAdapter>();
            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    adapters.Add(new GraphicsAdapter(
                        ReadString(item, "Name"),
                        ReadString(item, "DriverVersion"),
                        ReadString(item, "VideoProcessor"),
                        ReadString(item, "Status")));
                }
            }

            var orderedAdapters = adapters
                .Where(adapter => !string.Equals(adapter.Name, "Not reported", StringComparison.OrdinalIgnoreCase))
                .OrderBy(adapter => adapter.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return orderedAdapters.Length == 0
                ? new GraphicsAdapterReadResult(
                    orderedAdapters,
                    "Windows did not report any graphics adapters through WMI.")
                : new GraphicsAdapterReadResult(
                    orderedAdapters,
                    "GPU details are read locally from Windows Management Instrumentation.");
        }
        catch (Exception)
        {
            // GPU information is optional: a missing or unavailable WMI provider must not
            // prevent the rest of the system snapshot from being displayed.
            return new GraphicsAdapterReadResult([], UnavailableNote);
        }
    }

    private static string ReadString(ManagementBaseObject source, string propertyName)
    {
        var value = source[propertyName]?.ToString()?.Trim();
        return string.IsNullOrWhiteSpace(value) ? "Not reported" : value;
    }
}

internal sealed record GraphicsAdapterReadResult(
    IReadOnlyList<GraphicsAdapter> Adapters,
    string Note);
