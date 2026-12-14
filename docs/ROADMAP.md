# Roadmap

## Milestone 0 — Foundation
- [x] Define local-first and read-only product principles
- [x] Establish Core and Windows collector boundaries
- [x] Add byte formatting and unit tests
- [x] First WinUI dashboard
- [x] Windows CI build

## Milestone 1 — System overview
- [x] System and OS summary
- [x] Physical memory details
- [x] Fixed storage volume overview with file system and drive type
- [x] Separate physical disk inventory from Windows WMI metadata (without serial numbers or SMART claims)
- [x] Accurate system-wide CPU utilization
- [x] GPU names, driver versions, processor descriptors, and graceful WMI fallback
- [x] Hardware inventory for CPU, RAM modules, motherboard, BIOS, and computer model
- [x] Sidebar navigation to Overview, Hardware, Monitoring, Storage, and Diagnostics
- [x] Dedicated Monitoring section for session history and top processes
- [x] Live aggregate Ethernet/Wi-Fi throughput from Windows interface counters
- [x] Read-only top process list with CPU and working-set memory sorting
- [ ] GPU temperatures and utilization through a validated sensor integration

## Milestone 2 — Diagnostics
- [x] Explain basic memory and storage warnings with severity levels
- [x] Detect sustained high CPU and memory usage from recent samples
- [x] On-demand read-only Windows event summaries (metadata only; no event messages or payloads)
- [x] User-reviewed HTML/JSON preview and export with identifier minimization
- [x] Initial privacy and HTML-encoding tests
- [ ] User-facing preview and selective field controls
- [x] Privacy redaction tests for machine names, volume labels, and untrusted HTML content

## Milestone 3 — History
- [x] In-memory rolling CPU and memory history (last 60 samples)
- [ ] Opt-in local snapshots
- [ ] SQLite storage adapter
- [ ] Retention and deletion controls

## Release readiness
- [ ] Accessibility and keyboard navigation review
- [ ] Supported Windows versions tested on physical devices
- [ ] Installer and signing plan
- [ ] Threat model and privacy review
- [ ] External contributor feedback
