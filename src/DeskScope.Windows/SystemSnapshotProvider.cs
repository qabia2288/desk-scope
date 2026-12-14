using System.Diagnostics;
using System.Runtime.InteropServices;
using DeskScope.Core.Abstractions;
using DeskScope.Core.Models;

namespace DeskScope.Windows;

public sealed class SystemSnapshotProvider : ISystemSnapshotProvider
{
    public async Task<SystemSnapshot> CaptureAsync(CancellationToken cancellationToken = default)
    {
        var cpuUsage = await ReadProcessCpuUsageAsync(cancellationToken).ConfigureAwait(false);
        var memory = ReadMemory();
        var volumes = DriveInfo.GetDrives()
            .Where(drive => drive.IsReady && drive.DriveType == DriveType.Fixed)
            .Select(drive => new StorageVolume(
                drive.Name,
                SafeGetLabel(drive),
                (ulong)Math.Max(0, drive.TotalSize),
                (ulong)Math.Max(0, drive.AvailableFreeSpace)))
            .ToArray();

        return new SystemSnapshot(
            DateTimeOffset.UtcNow,
            RuntimeInformation.OSDescription,
            Environment.MachineName,
            Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "Not reported by Windows",
            Environment.ProcessorCount,
            cpuUsage,
            memory.Total,
            memory.Available,
            volumes);
    }

    private static async Task<double> ReadProcessCpuUsageAsync(CancellationToken cancellationToken)
    {
        using var process = Process.GetCurrentProcess();
        var startCpu = process.TotalProcessorTime;
        var timer = Stopwatch.StartNew();

        await Task.Delay(TimeSpan.FromMilliseconds(350), cancellationToken).ConfigureAwait(false);
        process.Refresh();

        var used = (process.TotalProcessorTime - startCpu).TotalMilliseconds;
        var capacity = timer.Elapsed.TotalMilliseconds * Environment.ProcessorCount;
        return capacity <= 0 ? 0 : Math.Clamp(used / capacity * 100, 0, 100);
    }

    private static (ulong Total, ulong Available) ReadMemory()
    {
        var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        return GlobalMemoryStatusEx(ref status)
            ? (status.TotalPhysical, status.AvailablePhysical)
            : (0, 0);
    }

    private static string SafeGetLabel(DriveInfo drive)
    {
        try { return string.IsNullOrWhiteSpace(drive.VolumeLabel) ? "Local volume" : drive.VolumeLabel; }
        catch (IOException) { return "Local volume"; }
        catch (UnauthorizedAccessException) { return "Local volume"; }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}
