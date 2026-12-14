using System.Runtime.InteropServices;
using DeskScope.Core.Abstractions;
using DeskScope.Core.Metrics;
using DeskScope.Core.Models;

namespace DeskScope.Windows;

public sealed class SystemSnapshotProvider : ISystemSnapshotProvider
{
    public async Task<SystemSnapshot> CaptureAsync(CancellationToken cancellationToken = default)
    {
        var cpuUsage = await ReadSystemCpuUsageAsync(cancellationToken).ConfigureAwait(false);
        var graphics = await Task.Run(GraphicsAdapterReader.Read, cancellationToken).ConfigureAwait(false);
        var memory = ReadMemory();
        var volumes = DriveInfo.GetDrives()
            .Where(drive => drive.IsReady && drive.DriveType == DriveType.Fixed)
            .Select(drive => new StorageVolume(
                drive.Name,
                SafeGetLabel(drive),
                (ulong)Math.Max(0, drive.TotalSize),
                (ulong)Math.Max(0, drive.AvailableFreeSpace),
                drive.DriveType.ToString(),
                SafeGetDriveFormat(drive)))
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
            volumes,
            graphics.Adapters,
            graphics.Note);
    }

    private static async Task<double> ReadSystemCpuUsageAsync(CancellationToken cancellationToken)
    {
        if (!GetSystemTimes(out var idleBefore, out var kernelBefore, out var userBefore))
        {
            return 0;
        }

        await Task.Delay(TimeSpan.FromMilliseconds(350), cancellationToken).ConfigureAwait(false);

        if (!GetSystemTimes(out var idleAfter, out var kernelAfter, out var userAfter))
        {
            return 0;
        }

        return CpuUsageCalculator.CalculatePercent(
            GetDelta(idleBefore.ToUInt64(), idleAfter.ToUInt64()),
            GetDelta(kernelBefore.ToUInt64(), kernelAfter.ToUInt64()),
            GetDelta(userBefore.ToUInt64(), userAfter.ToUInt64()));
    }

    private static ulong GetDelta(ulong before, ulong after) =>
        after >= before ? after - before : 0;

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

    private static string SafeGetDriveFormat(DriveInfo drive)
    {
        try { return drive.DriveFormat; }
        catch (IOException) { return "Not reported"; }
        catch (UnauthorizedAccessException) { return "Not reported"; }
        catch (NotSupportedException) { return "Not reported"; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint LowDateTime;
        public uint HighDateTime;

        public readonly ulong ToUInt64() =>
            ((ulong)HighDateTime << 32) | LowDateTime;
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
    private static extern bool GetSystemTimes(
        out FileTime idleTime,
        out FileTime kernelTime,
        out FileTime userTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}
