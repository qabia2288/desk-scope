# Windows Preview validation checklist

This checklist is for the first unsigned, self-contained Windows x64 ZIP. A successful CI build verifies compilation and packaging steps; it does not prove that the app behaves correctly on every Windows device.

## Package integrity

- [ ] Run the **Preview package** workflow manually from the Actions tab.
- [ ] Confirm the publish step succeeds and verifies `DeskScope.App.exe`.
- [ ] Download the ZIP and `SHA256SUMS.txt` from the same workflow artifact.
- [ ] Recalculate SHA-256 locally and compare it with the supplied checksum.
- [ ] Confirm the archive contains the application executable and its published dependencies.
- [ ] Confirm the artifact is from the expected commit.

## First launch on a clean Windows x64 machine

- [ ] Extract the ZIP to a normal user-writable folder.
- [ ] Launch `DeskScope.App.exe` without administrator elevation.
- [ ] Record Windows edition, version, and build for the test report (do not include a device name).
- [ ] Confirm the app opens without requiring a developer SDK or Visual Studio.
- [ ] Confirm the version shown in the sidebar matches the expected preview version and artifact commit.
- [ ] Confirm the Overview page populates or clearly reports unavailable data.
- [ ] Navigate through Overview, Hardware, Monitoring, Storage, and Diagnostics.
- [ ] Confirm refresh and the five-second monitoring updates do not freeze the UI.
- [ ] Confirm unavailable WMI or permission-restricted data does not crash the app.
- [ ] Confirm the process list handles processes that exit during refresh.
- [ ] Confirm report preview opens, cancellation does not create a file, and explicit save writes the selected format.
- [ ] Open saved JSON and HTML reports and verify the content is readable and HTML is encoded.
- [ ] Verify machine name and volume labels are excluded by default.
- [ ] Close and relaunch the app; confirm session-only history starts fresh.

## Privacy and behavior

- [ ] Confirm normal use does not require a network connection.
- [ ] Confirm the app does not request administrator elevation for the basic overview.
- [ ] Confirm no process, service, driver, registry, or storage changes are initiated.
- [ ] Confirm no telemetry or background upload is performed.
- [ ] Review any screenshot or issue report and redact personal identifiers before sharing.

## Record the result

Record only:
- DeskScope commit or preview artifact run number
- Windows edition/version/build
- Pass/fail for each section
- Sanitized error text, if needed

Do not publish full diagnostic exports, device serial numbers, MAC/IP addresses, account names, machine names, or unredacted screenshots.

## Release gate

Do not describe the Preview as generally supported or release-ready until this checklist has been completed on at least one clean Windows x64 machine and the results have been reviewed. Additional physical-device coverage is still required for broader compatibility claims.
