# Architecture

DeskScope separates platform-neutral domain logic from Windows-specific system access.

## Projects
- **DeskScope.App** — WinUI 3 presentation layer.
- **DeskScope.Core** — platform-neutral models, contracts, formatting, and diagnostic rules.
- **DeskScope.Windows** — Windows APIs and OS-specific data collectors.
- **DeskScope.Core.Tests** — deterministic tests for platform-neutral logic.

## Data flow
1. UI requests a snapshot through `ISystemSnapshotProvider`.
2. Windows provider reads OS and hardware information using read-only APIs.
3. Provider returns an immutable `SystemSnapshot`.
4. UI formats values for display. Future history storage will be an independent adapter.

## Boundaries
- Core must not depend on WinUI or Windows APIs.
- Windows collectors must not change system configuration.
- UI code must not directly invoke P/Invoke or shell commands.
- Export and persistence are explicit user-facing operations.
- Missing metrics are represented as unavailable rather than guessed.

## Initial measurement scope
The first provider reports OS description, processor identifier when exposed by Windows, logical processor count, total physical memory, fixed-volume capacity, file system and drive type for ready fixed volumes, and system-wide CPU utilization. CPU utilization is sampled over a short interval with the Windows `GetSystemTimes` API. The calculation accounts for the fact that Windows kernel time includes idle time; deterministic edge cases are covered by Core unit tests.

## Storage inventory
The snapshot includes mounted fixed volumes collected with `DriveInfo`, including total/free capacity, file system, and drive type. A separate best-effort WMI reader queries `Win32_DiskDrive` for physical disk model, manufacturer, interface/media descriptors, and capacity. Physical devices are displayed separately from mounted volumes because the initial collector does not map partitions or drive letters to physical disks. The reader does not query serial numbers or report SMART/health status; WMI media descriptors are shown as reported and are not treated as proof of SSD/HDD type.

## Graphics metadata
The Windows collector queries `Win32_VideoController` through the read-only `System.Management` API for adapter name, driver version, video processor descriptor, and reported device status. The query is best-effort: if WMI is unavailable or returns no adapters, the snapshot contains an empty adapter list and a user-facing availability note. GPU temperatures and utilization are not inferred from WMI metadata.

## Diagnostics
Core evaluates the latest snapshot using simple advisory thresholds: available physical memory and free space on fixed volumes. A missing, zero, or internally inconsistent measurement is skipped. Findings contain a stable code, title, explanation, and severity. The analyzer is pure and does not execute commands, delete files, or change Windows configuration.

## Report export
The Core report writer produces JSON and standalone HTML from an immutable snapshot and diagnostic findings. Reports are previewed in a read-only dialog and saved only after the user confirms and invokes the save picker. The default schema intentionally omits the machine name and volume labels. HTML values from hardware metadata are encoded before insertion. The UI uses the Windows file save picker and writes only to the destination selected by the user.

## Resource history
The Core `SnapshotHistory` keeps a bounded queue of resource samples. The WinUI app samples on a five-second dispatcher timer and displays up to 60 CPU and memory samples. This first history implementation is session-only: no database, files, background service, or network transfer is used. Samples disappear when the app closes.

## Trend diagnostics
The Core `ResourceTrendAnalyzer` checks the latest bounded in-memory samples and reports sustained CPU or memory usage at or above 90% for three consecutive samples by default. A single spike does not trigger a finding. This is a threshold-based advisory, not a process-level attribution or root-cause analysis.

## Network monitoring
The Windows collector sums IPv4 byte counters from active Ethernet and Wi-Fi interfaces, excluding loopback and tunnel adapters. The UI calculates received/sent bytes per second from consecutive samples using monotonic elapsed time. The first sample is intentionally shown as measuring; counter resets produce a zero delta rather than a negative rate. Rates are session-only, are not exported, and no network payloads or destinations are inspected.

## Process overview
The Windows collector provides a best-effort list of the ten processes with the largest working sets. It reads process ID, process name, and working-set bytes only; access-denied or exited processes are skipped. The UI refreshes this list with the system dashboard. Process information is not included in diagnostic report exports, and DeskScope does not expose process termination or modification controls.

## Hardware inventory
The WinUI hardware inventory section runs a best-effort WMI scan off the UI thread. It reports computer model, processor descriptors and core counts, memory module capacity/speed/manufacturer/part number, baseboard manufacturer/product, and BIOS manufacturer/version/release date. Device serial numbers and unique hardware identifiers are not queried. Each WMI category is isolated so an unavailable provider does not block the rest of the inventory. These values are descriptive firmware/OS reports, not independently validated physical measurements.

## Navigation
The sidebar provides in-window navigation to Overview, Hardware, Monitoring, Storage, and Diagnostics sections. Monitoring groups the bounded session resource history and read-only top-process list into one dedicated destination. Navigation scrolls the shared dashboard surface to the selected section and updates the active navigation state; the app remains a single-window local dashboard rather than creating duplicate page instances.
