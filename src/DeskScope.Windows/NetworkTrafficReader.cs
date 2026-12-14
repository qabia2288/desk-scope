using System.Net.NetworkInformation;

namespace DeskScope.Windows;

/// <summary>
/// Reads aggregate byte counters from active Ethernet and Wi-Fi interfaces.
/// It does not inspect packets, destinations, or network payloads.
/// </summary>
public static class NetworkTrafficReader
{
    public static NetworkTrafficSnapshot Read()
    {
        ulong received = 0;
        ulong sent = 0;
        var activeAdapters = 0;

        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (adapter.OperationalStatus != OperationalStatus.Up ||
                adapter.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel ||
                adapter.NetworkInterfaceType is not (NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211))
            {
                continue;
            }

            try
            {
                var statistics = adapter.GetIPv4Statistics();
                received = SaturatingAdd(received, (ulong)Math.Max(0, statistics.BytesReceived));
                sent = SaturatingAdd(sent, (ulong)Math.Max(0, statistics.BytesSent));
                activeAdapters++;
            }
            catch (NetworkInformationException)
            {
                // A single unavailable interface must not hide counters from other adapters.
            }
            catch (InvalidOperationException)
            {
                // The interface may change state while being sampled.
            }
        }

        return new NetworkTrafficSnapshot(received, sent, activeAdapters);
    }

    private static ulong SaturatingAdd(ulong left, ulong right) =>
        ulong.MaxValue - left < right ? ulong.MaxValue : left + right;
}

public sealed record NetworkTrafficSnapshot(
    ulong BytesReceived,
    ulong BytesSent,
    int ActiveAdapterCount);
