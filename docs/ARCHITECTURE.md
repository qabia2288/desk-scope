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
The first provider reports OS description, processor identifier when exposed by Windows, logical processor count, physical memory, fixed-volume capacity, and process CPU utilization over a short sampling interval. Process CPU utilization is not total machine CPU utilization and must be labelled accordingly until a system-wide counter is implemented and validated.
