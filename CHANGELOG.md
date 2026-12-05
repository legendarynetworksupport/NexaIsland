# Changelog

All notable changes to this project are documented here.

## [0.4.0] - 2026-12-05

### Platform
- Retargeted the application, Core library and tests to .NET 10 LTS.
- Pinned SDK resolution to .NET 10 and updated CI to build/test with the supported LTS toolchain.

### Added
- Added a pure-Core Focus session clock with UTC deadlines, pause/resume, completion transitions and restart-safe state.
- Added a quick task-entry parser for `#today`, `#tomorrow`, ISO dates and `@HH:mm` due-time tokens, with unit tests.

### In progress
- The first-release foundation continues in the next development milestone. Full interactive Windows QA and performance baselines are still required before v1.0.0.

## [0.3.0] - 2026-12-05

### Fixed
- Corrected the LRC parser range expression that caused the first Core test run to fail with CS0019.
- Pinned SDK selection to .NET 8 so hosted runners with newer SDKs do not trip the build script's SDK guard.
- Completed the Windows workflow: the previous workflow stopped after installing Inno Setup and did not create/upload an installer artifact.

### Added
- Added WinGlass appearance modes: Acrylic, Mica, and Off.
- Added a dependency-free DWM backdrop integration for supported Windows 11 builds, with a translucent WPF fallback for older or unsupported configurations.
- Added a per-user installer build, portable ZIP, EXE, and SHA256 checksum artifact.
- Added a release job that receives `contents: write` only when publishing a version tag.

### Notes
- Native DWM Acrylic/Mica backdrops require Windows 11 build 22621 or later. Windows 10 and unsupported configurations use the built-in translucent fallback.
- The application remains a .NET 8 WPF app to preserve the supplied specification.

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
- Startup activation begins listening after the first WPF window has loaded; tray failure no longer leaves the user with an uncloseable hidden process.
- Media progress updates no longer overwrite the slider while its thumb owns mouse capture.

### Not yet implemented
- Full 1.0 feature set described in the supplied upgrade specification; see `docs/DECISIONS.md`.
