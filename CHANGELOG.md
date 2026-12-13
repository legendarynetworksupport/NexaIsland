## 0.11.0 — 2026-12-13

### Added
- Safe startup mode that continues when optional startup features fail, and shows a Vietnamese recovery message with the log location.
- A system-tray fallback icon and Show / Hide / Settings / Open log folder / Quit commands.
- Adaptive compact and expanded sizing based on monitor work area and effective DPI.
- Small / Medium / Large interface size settings, persisted with a schema-safe migration.
- Core unit tests for display sizing, work-area clamping, HEX parsing, WCAG palette contrast and theme preference JSON migration.
- Six switchable semantic themes with live brush replacement, Windows accent fallback, validated custom accent color and surface opacity settings.
- Windows High Contrast override using system window/text/control/highlight colors; the user's saved Nexa appearance is restored when High Contrast is disabled.
- WCAG color-contrast/hex parsing helpers and tests; subtle accent gradients on progress and primary actions.
- Fluid compact/expanded morph, page/card/status transitions and transform-only button interactions; motion stops under reduced-motion policy or while hidden.
- Persisted Pin open and Reduce motion settings; popup/modal-aware hover collapse and collapsed-pill drag expansion directly to File Shelf.
- Theme preference JSON defaults/migration/round-trip tests and guarded Media Session UI handlers.

### Fixed
- Deferred LocalAppData directory creation until persistence is used so storage access issues do not prevent WPF window construction.
- Corrected secondary-monitor placement to use physical virtual-desktop coordinates rather than scaling global monitor origins by DPI.

### Verification
- Automated build and tests are pending the GitHub Actions run for these commits.
- Manual Windows verification is still required for visible rendering, mixed-DPI monitor placement, and tray interactions.

# Changelog

All notable changes to this project are documented here.

## [0.10.2] - Unreleased

### Security
- Added NuGet auditing across dependency scopes and fails restores/builds for advisories NU1901–NU1904.
- Added CodeQL C# analysis, NuGet vulnerability reporting and weekly Dependabot updates for NuGet and GitHub Actions. GitHub pull-request Dependency Review remains pending until the repository owner enables the Dependency Graph setting.
- Pinned GitHub Actions to immutable commit SHAs, scoped job permissions and require release tags to reference commits reachable from `main`.
- Added GitHub build-provenance attestations for release assets and documented SHA-256, Authenticode and attestation verification.
- Added optional Authenticode SHA-256/RFC 3161 signing for trusted release builds; a trusted publisher certificate must be supplied through protected Actions secrets.
- Bounded settings writes/reads and lyrics response size, JSON depth, metadata length and candidate count; hardened File Shelf confirmation for Windows executable/script/shortcut types.
- Fixed normal-launch visibility: the island is explicitly re-shown after WPF renders, startup exceptions show the exact crash-log path, and fullscreen auto-hide defaults off.
- Migrated existing schema-1 settings to disable the old implicit fullscreen auto-hide default so existing installations do not remain invisible after upgrade.
- Replaced the hidden startup-only CI probe with a Windows interactive-launch smoke test that asserts a visible window appears within 15 seconds and remains visible after a second launch.

## [0.10.1] - Unreleased

### Added
- Introduced the Nexa Island identity: floating-island mark, horizontal wordmark, valid multi-resolution Windows ICO (16/32/48 px), and matching vector navigation icon family.
- Reworked the WPF palette as monochrome black-and-white smoked glass with translucent white borders and a consistent vector icon family.
- Added clear selected-navigation, hover, pressed, disabled and keyboard-focus states; standardized Segoe UI typography, control sizing and rounded surfaces.

### Compatibility and performance
- Branding assets and WPF resource tokens add no runtime package and do not change persisted settings or feature behavior.
- The Windows app icon, tray icon and installer use the same ICO file. SVG sources are retained for the editable logo and mark.

## [0.10.0] - Unreleased

### Added
- Added direct Core Audio control of the default Windows output endpoint, including a volume slider, five-percent step buttons and mute toggle.
- Added a short interaction-only debounce for slider changes; endpoint state is refreshed only while the System page is visible.

### Compatibility and performance
- Uses the Windows Core Audio COM API already present on supported Windows versions; no NuGet runtime dependency or settings-schema change was added.
- Replaced synthetic volume-key injection with direct endpoint calls. Missing/default-device failures disable the controls with a readable status instead of pretending the volume changed.

## [0.9.1] - Unreleased

### Distribution and size
- Split GitHub Actions downloads into separate portable and per-user installer artifacts, each with its own SHA256 manifest.
- Removed the standalone EXE from the Actions downloads because the same payload was already present in both ZIP and installer; the standalone EXE remains a GitHub Release asset and is reconstructed from the validated portable ZIP.
- The 0.9.0 Windows build measured 78.12 MB for the EXE, while the combined Actions artifact was 227,937,323 bytes because it carried three overlapping deliverables.
- Kept the Windows build self-contained and untrimmed. No app runtime dependency, feature or settings schema changed; final per-artifact sizes are recorded by Actions.

## [0.9.0] - Unreleased

### Added
- Added bounded local Focus completion history with a 365-day retention window and a 1,000-record cap.
- Added Core summaries for today and the last seven local-calendar days, including empty days and per-day focus duration.
- Added a seven-day Focus summary view with daily duration bars and completed-session counts.
- Added Music-page keyboard shortcuts: Space/Media Play-Pause, media previous/next keys, and Ctrl+Left/Right five-second seek.
- Clarified WinGlass fallback status and the readable dark surface used when the native DWM backdrop is unavailable.

### Compatibility and performance
- Focus history and planned-duration fields are additive to the existing settings JSON; the schema version and settings path remain unchanged.
- Existing lifetime Focus completion counts are retained. Historical daily statistics begin with sessions completed after this update.
- Focus statistics are refreshed on restore and session completion; no additional recurring timer or runtime dependency was added.

## [0.8.0] - Unreleased

### Added
- Added LRCLIB plain-lyrics fallback when synchronized LRC is unavailable, both for direct track lookup and search fallback.
- Added a Core plain-text lyrics parser that normalizes line endings, removes a UTF-8 BOM, and preserves stanza spacing.
- Added conservative track-title and artist normalization for common video-platform suffixes before lyric lookup.
- Updated the Lyrics page to distinguish synchronized lyrics from plain text; only synchronized lyrics run the timed highlight loop.

### Compatibility and performance
- Existing synchronized LRC parsing, timestamp offset behavior, 64-entry cache bounds and positive/negative cache TTLs are retained.
- No new runtime dependency or recurring background poll was introduced.
- Existing cancellation and active-track validation still prevent late results from replacing the current song.

## [0.7.0] - 2026-12-06

### Added
- Added a configurable personal-bottle quick-add amount (50–2,000 ml) while retaining the existing 150/250/500 ml presets.
- Added configurable water-reminder windows and 30/45/60/90/120-minute intervals, including windows that cross midnight.
- Added a pure-Core reminder policy that defers reminders until the next allowed window, pauses reminders after the daily goal is reached, and re-evaluates at the next local day.
- Added Core tests for reminder intervals, daily goals, daytime and overnight windows, all-day windows, and invalid interval bounds.

### Compatibility
- Water reminder settings are additive to the existing settings JSON. Existing users keep the default 60-minute interval and their current reminder start/end values.
- No runtime dependencies were added.

## [0.6.0] - 2026-12-06

### Added
- Moved persisted IslandTask and WaterEntry models into the platform-independent Core assembly without changing their JSON property names.
- Added Core task collection operations for save/edit, filtering, completion, recurring occurrence creation, reminder scheduling, removal and data normalization.
- Added Core water-intake operations for add/prune, undo latest, daily totals, bounded progress, seven-day history and data normalization.
- Added Core tests for Task/Water behavior and legacy JSON compatibility, including old task records without recurrence fields.

### Compatibility
- The application continues to use the existing LocalAppData NexaIsland settings.json file; schema version, atomic replacement and .bak recovery behavior are unchanged.
- Existing task and water JSON fields retain their names and types. Missing recurrence values continue to default to None.

## [0.5.0] - 2026-12-05

### Added
- Added daily, weekly and monthly task recurrence. Completing a recurring task keeps the completed occurrence in the Done filter and creates its next future occurrence.
- Added a platform-independent Core recurrence scheduler that skips missed periods and retains the original monthly day anchor across shorter months.
- Added nine scheduler unit tests covering daily, weekly and monthly behavior, missed occurrences, month-end anchoring and disabled/undated tasks.

### Compatibility
- Recurrence fields are additive; existing task records default to no recurrence and retain their current task data.

## [0.4.0] - 2026-12-05

### Platform
- Retargeted the application, Core library and tests to .NET 10 LTS.
- Pinned SDK resolution to .NET 10 and updated CI to build/test with the supported LTS toolchain.

### Added
- Added a pure-Core Focus session clock with UTC deadlines, pause/resume, completion transitions and restart-safe state.
- Added a quick task-entry parser for `#today`, `#tomorrow`, ISO dates and `@HH:mm` due-time tokens, with unit tests.
- Added Focus session persistence and idle deadline scheduling: the one-second countdown only runs while the Focus page is visible.
- Added task editing, All/Open/Done filters, quick due-time tokens and configurable due-date time.
- Added Water undo for the latest entry and a rolling seven-day summary.
- Added selectable/persisted target monitor with target-monitor DPI lookup.
- Added File Shelf folder support; path checks and ShellExecute run off the WPF dispatcher.
- Coalesced media refresh bursts and suppressed position-only UI events.
- Added a bounded 64-entry LRCLIB cache (15-minute positive TTL, 2-minute empty-result TTL).
- Added a repeatable PowerShell CPU/memory sampler and performance QA guide.

### Notes
- The app, Core library and tests target .NET 10 LTS. .NET 8 reached end of support on 2026-11-10; .NET 10 is supported through 2028-11-14.
- Full interactive Windows QA and measured CPU/RAM baselines are still required before v1.0.0.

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
