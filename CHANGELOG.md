# Changelog

All notable changes to this project are documented here.

## [0.2.0] - 2026-12-05

### Added
- Added `NexaIsland.Core` with a platform-independent LRC parser, fullscreen policy and xUnit tests.
- Added solution-wide build configuration, editor settings, architecture notes and Windows QA checklist.
- Added Inno Setup per-user installer script.
- Added a single-instance mutex and activation event, including a hidden `--startup` launch mode.
- Added rotating crash logs and unhandled exception handlers.
- Added Per-Monitor V2 DPI awareness to the application manifest.
- Added display/DPI change notifications, dynamic assembly version display and versioned LRCLIB User-Agent.
- Added album metadata to LRCLIB lookups and cancellation when the playing track changes during a request.

### Changed
- Settings writes now use a flushed temporary file, atomic replacement and `.bak` recovery.
- Fullscreen detection ignores desktop/shell windows and consults the documented Windows notification-state values; the policy is covered by unit tests.
- Media progress is estimated from timeline update time and playback rate while the Music page is visible.
- Lyrics now treat LRCLIB 404 as a normal no-match result and use the search endpoint as a fallback.
- Lyrics highlighting reuses frozen brushes and binary-searches the active line.
- Reminder scheduling is based on the next due time rather than a fixed 30-second tick.
- File Shelf asks for confirmation before launching executable/script file types.
- GitHub Actions now has separate Linux Core tests, Windows formatting verification, publish/smoke test and least-privilege release permissions.
- Inno Setup uninstallation now removes the app-managed per-user startup entry.
- Startup activation begins listening after the first WPF window is loaded; tray failure no longer leaves the user with an uncloseable hidden process.
- Media progress updates no longer overwrite the slider while its thumb owns mouse capture.

### Not yet implemented
- Full 1.0 feature set described in the supplied upgrade specification; see `docs/DECISIONS.md`.
