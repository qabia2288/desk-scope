# DeskScope

**A privacy-first Windows system diagnostics and hardware overview app.**

DeskScope is an open-source desktop application for understanding a Windows PC. It aims to turn system information and diagnostic signals into clear, actionable explanations without sending device data to a cloud service.

> **Project status:** Early development. The first milestone is a reliable local system overview. Features are added only when they can be measured accurately and tested.

## Current capabilities

- Windows and device summary, including processor information and logical core count.
- Physical memory totals and currently available memory.
- Fixed storage volume capacity, free space, usage percentage, file system, and drive type.
- Physical disk model, manufacturer, interface/media descriptors, capacity, and best-effort volume/partition mapping through Windows WMI; no serial numbers or SMART-health claims.
- System-wide CPU utilization sampled through the Windows API.
- Hardware inventory from Windows WMI: processor model/core counts/clock descriptor, RAM module capacity and speed, motherboard model, BIOS version, computer model, and Windows edition/build/architecture/install/boot details (no serial numbers collected).
- Graphics adapter names, driver versions, video processor descriptors, and device status when Windows WMI reports them.
- Advisory low-memory and low-storage-space checks with warning and critical levels.
- User-reviewed JSON and HTML report preview before saving; machine name and volume labels are excluded by default.
- Dedicated Monitoring section with rolling in-session CPU, memory, and network-throughput history, five-second sampling, and aggregate Ethernet/Wi-Fi download/upload rates.
- Advisory detection of sustained high CPU or memory usage (not one-off spikes).
- On-demand summaries of recent Warning, Error, and Critical events from the Windows System and Application logs; event messages and payloads are not read.
- Read-only top-process overview with best-effort CPU usage between refreshes and sorting by CPU or memory; no process termination or modification.
- Network adapter inventory with interface type, operational status, and reported link speed; MAC and IP addresses are not collected.
- Local refresh with no telemetry or network dependency.

## Goals

- Local-first: system information stays on the device unless the user explicitly exports a report.
- Read-only by default: no registry edits, service changes, driver installation, or automatic cleanup.
- Honest measurements: unavailable metrics are shown as unavailable, never fabricated.
- Useful explanations: make technical information understandable to everyday PC users.
- Maintainable open source: documented architecture, automated tests, and welcoming contributions.

## Planned features

| Area | Next scope |
|---|---|
| Hardware | Validated sensor telemetry and stronger validation across Windows storage layouts |
| Diagnostics | Advisory memory and storage space thresholds; no automatic cleanup or system changes |
| Reports | User-initiated JSON and HTML export with basic privacy minimization |
| History | Bounded in-session CPU, memory, and network throughput samples; no persistence |

GPU temperature/utilization telemetry, SMART health, driver management, startup management, and automated repair are not part of the current milestone. Physical-disk-to-volume mapping is best-effort WMI association data and may be unavailable on some storage configurations. Standard WMI metadata is not a reliable source for GPU sensor readings; sensor support needs a separate hardware-specific design and validation.

## Versioning

The app version is defined in `src/DeskScope.App/DeskScope.App.csproj` and displayed in the sidebar. Preview builds use semantic-versioning prerelease labels (for example, `0.1.0-preview.1`). Bug reports should include this displayed version or the exact commit when running from source.

## Technology

- C# / .NET 10
- WinUI 3 (Windows App SDK)
- Windows Management Instrumentation (WMI) through System.Management for basic GPU metadata
- MVVM-oriented separation between UI and system services
- xUnit for tests
- GitHub Actions for continuous integration and preview packaging

## Requirements

- Windows 10 version 2004 (build 19041) or later; Windows 11 recommended
- .NET 10 SDK for development
- Visual Studio 2026 with the Windows App SDK / WinUI workload for IDE development

## Build

Open `DeskScope.sln` in Visual Studio on Windows, restore NuGet packages, then build the `DeskScope.App` project for x64.

## Experimental preview package

A manually triggered GitHub Actions workflow can create an unsigned, self-contained Windows x64 ZIP artifact:

1. Open the repository's **Actions** tab.
2. Select **Preview package** and choose **Run workflow**.
3. When the run completes, open it and download the `DeskScope-Preview-win-x64-...` artifact.
4. Extract the ZIP and launch `DeskScope.App.exe`.

The workflow verifies that the executable exists and publishes a SHA-256 checksum alongside the ZIP. The artifact is an early-development preview, not a signed installer: it has no code-signing certificate, MSI/MSIX installer, or automatic updater. The build completing successfully does not replace a runtime smoke test on a separate Windows PC. Review the project status and known limitations before using it.

See [Metrics and data sources](docs/METRICS.md) for collection methods, thresholds, and known limitations.

## Privacy and security

- No analytics or telemetry by default.
- No account, login, or cloud dependency.
- Reports are generated only after an explicit user action; machine name and volume labels are excluded by default.
- Review an exported report before sharing it.
- Sensitive identifiers should be excluded or redacted from exported reports.
- See [SECURITY.md](SECURITY.md) for reporting vulnerabilities.

## Contributing

Contributions are welcome once the public development roadmap is in place. Please read [CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request.

## License

DeskScope is licensed under the MIT License. See [LICENSE](LICENSE).

## Disclaimer

DeskScope is an informational utility, not a hardware warranty or professional repair service. Sensor availability and system data vary by device, firmware, drivers, and Windows configuration.
