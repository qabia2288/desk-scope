# Metrics and data sources

This document describes what DeskScope currently measures, where the values come from, and where they can be incomplete. The application prefers an unavailable value over a fabricated estimate.

## System resources

| Displayed value | Source and method | Limitations |
|---|---|---|
| System CPU usage | Windows GetSystemTimes; compares idle, kernel, and user time across a short sampling interval. | It is a system-wide percentage, not a per-core chart. A failed API read currently yields a safe zero value. |
| Physical memory total and available | Windows GlobalMemoryStatusEx. | Values depend on Windows reporting and may be unavailable if the API call fails. |
| Storage volume capacity and free space | .NET DriveInfo for ready fixed volumes. | Removable, network, and unavailable volumes are not included in the initial overview. |
| Volume usage percentage | Calculated from total and available bytes. | Invalid or inconsistent capacity values are not treated as valid measurements. |

## CPU and memory history

- The Monitoring page samples the current resource snapshot every five seconds.
- Up to 60 samples are held in memory for the current app session.
- The history is not persisted to disk and is not transmitted.
- Sustained-high-resource diagnostics require three consecutive samples at or above 90%; a single spike is not enough.
- These signals indicate sustained load only. They do not identify which application or component caused it.

## Network throughput

- DeskScope reads cumulative IPv4 byte counters from active Ethernet and Wi-Fi interfaces using .NET NetworkInterface.
- Loopback and tunnel interfaces are excluded.
- Download and upload rates are calculated from counter deltas and elapsed time between refreshes.
- The first sample establishes a baseline, so a rate is shown only after a subsequent sample.
- A counter reset produces a zero delta rather than a negative speed.
- The displayed value is aggregate throughput across eligible active interfaces. It is not a per-application measurement.
- DeskScope does not inspect packets, destinations, DNS queries, or payloads.
- Network throughput history is bounded to 60 in-memory samples and is cleared when the application closes.

## Process overview

- Process names, process IDs, and working-set memory are read through System.Diagnostics.Process.
- CPU usage is calculated from consecutive process CPU-time samples and normalized against the machine's logical processor count.
- The first CPU sample for a process is unavailable because there is no previous sample to compare.
- Some protected or short-lived processes may not expose all values.
- Process information remains local and is excluded from report exports.
- DeskScope does not suspend, terminate, or modify processes.

## Hardware and storage inventory

- CPU, memory module, motherboard, BIOS, computer, and operating-system descriptors are queried from Windows WMI.
- Graphics adapter name, driver version, video processor descriptor, and WMI-reported device status are descriptive metadata, not sensor readings.
- Physical disk model, manufacturer, interface/media descriptors, and capacity are queried separately from mounted volumes.
- Physical disk-to-partition and partition-to-logical-volume relationships use Win32_DiskDriveToDiskPartition and Win32_LogicalDiskToPartition.
- Partition index, size, type, primary flag, and boot flag are displayed only when Windows reports them.
- WMI association data can be absent or incomplete for some storage configurations. DeskScope does not guess a mapping.
- Serial numbers, MAC addresses, and IP addresses are not collected by the hardware inventory.
- WMI metadata is not used to claim GPU temperature/utilization or SMART disk health.

## Windows event summaries

- Event summaries are queried only after the user presses **Read events**.
- DeskScope reads recent Warning, Error, and Critical metadata from the Windows System and Application event logs.
- The displayed fields are timestamp, severity, provider, log name, and event ID.
- Event message text and event payload data are intentionally not read or exported.
- At most 10 recent matching events per log are read by default; the reader clamps configurable limits to 1–25 per log and presents results newest-first.
- Event-log access can be restricted by Windows policy or permissions; unavailable logs are reported without blocking other diagnostics.

## Advisory diagnostics

- Available physical memory: Warning at 10% or less; Critical at 5% or less.
- Free space on a mounted fixed volume: Warning at 10% or less; Critical at 5% or less.
- Sustained CPU usage: Warning after three consecutive samples at or above 90%.
- Sustained memory usage: Warning after three consecutive samples at or above 90%.
- Findings are advisory. DeskScope does not delete files, change services, edit the registry, install drivers, or apply repairs.

## Privacy and exports

- System readings are collected locally.
- No telemetry or background upload is performed.
- Resource histories are session-only.
- JSON and HTML reports are generated only after an explicit user action and can be previewed before saving.
- Machine name and volume labels are excluded from reports by default; automated tests verify their absence in JSON and HTML exports.
- Hardware and diagnostic text is HTML-encoded before it is written into HTML reports.
- Windows event summaries are not included in diagnostic report exports.
- Review exported reports before sharing them; local device information can still be sensitive.
