# Upgrade status against the supplied 1.0 specification

This file distinguishes source changes from runtime verification. The 0.7.0 development increment builds on the completed 0.6.0 Core extraction; it is still an intermediate step toward 1.0.

| Item | Status | What is present / what remains |
|---|---|---|
| B01 | Implemented in source; Windows QA pending | Named mutex + activation event; verify two launches and tray count on Windows. |
| B02 | Partially implemented | Per-monitor foreground detection, correct QUNS values and tested Core policy; Windows fullscreen/game QA remains. |
| B03 | Improved; desktop QA pending | Per-Monitor V2, DPI/display response, selectable and persisted target monitor, and DPI lookup for monitor bounds; mixed-DPI placement still needs hands-on validation. |
| B04 | Partially implemented | Session-ending save path and cleanup; real sign-out/shutdown QA remains. |
| B05 | Partially implemented | Rotating logs and dispatcher/AppDomain/task exception handlers; review all failure paths on Windows. |
| B06 | Partially implemented | Position extrapolation and active-page progress timer; full drag/keyboard seek behavior still needs work and QA. |
| B07 | Improved | 404 handling, search fallback, duration/album, cancellation, Core parser tests, and a bounded in-memory cache (64 entries; positive/negative TTL); title cleanup, plain-lyrics fallback and optional auto-fetch remain. |
| B08 | Partially implemented | Hover-intent delays and last-page retention; animated morph, pinning and popup/focus-aware collapse are missing. |
| B09 | Partially implemented | Basic file-drop support exists; collapsed-pill drag-enter expansion and transition to Shelf are missing. |
| B10 | Partially implemented | UTC Focus deadlines persist and restore after restart; pause/resume, focus-to-break transitions and completed-session count are covered by Core tests. Detailed statistics and sounds remain. |
| B11 | Core and UI improved; Windows QA pending | Water operations remain in tested Core services. The UI now supports a saved personal-bottle amount, editable reminder window, 30/45/60/90/120-minute intervals, overnight windows, recent-intake-aware scheduling and daily-goal suppression. A graphical history chart and manual Windows notification QA remain. |
| B12 | Core services and tests added; UI CI pending | Task models and collection rules now live in Core; add/complete/delete/edit, due-time entry, All/Open/Done filtering, quick date/time tokens and daily/weekly/monthly recurrence use the same tested Core operations. |
| B13 | Improved | File and folder paths are supported; executable/script confirmation remains; path checks and shell launching run away from the WPF dispatcher to avoid UI freezes on slow UNC targets. Shell icons and cancellable UNC resolution remain. |
| B14 | Partially implemented | Basic battery/network/Caps Lock display and keyboard volume shortcuts; Core Audio endpoint volume and event-driven power/network updates are missing. |
| B15 | Partially implemented | Schema marker, normalization, atomic replacement and `.bak` recovery; settings/data separation, debounce and migrations beyond schema 1 are missing. |
| B16 | Partially implemented | LRC parser and fullscreen policy moved to Core; `MainWindow.xaml.cs` remains a large monolith and there is no full ViewModel/module architecture. |
| B17 | Partially implemented | Existing settings controls retained; full vi/en localization, themes, global hotkeys, accessibility and visual polish are missing. |
| B18 | Partially implemented | Timed pill status and tray balloon fallback; notification queue, quiet hours and Windows toast backend are missing. |
| B19 | Build/package CI verified; release validation remains | Main-branch workflow run [47518562010](https://github.com/legendarynetworksupport/NexaIsland/actions/runs/47518562010) passed Core tests, Windows publish, selected format checks, single-instance smoke test, Inno Setup compilation and artifact upload. Coverage reporting, signing and full release/tag QA remain. |
| B20 | Partially implemented | Startup checkbox re-entry guard, `--startup`, DPI/display handling and `ShowInTaskbar=False`; explicit extended styles and focus-stealing QA remain. |

## Verification performed

- Parsed all 7 project/XAML/manifest/props XML files successfully.
- Parsed the 3 GitHub YAML files successfully.
- Checked all 31 event-handler references in `MainWindow.xaml`; no missing handler names were found.
- Checked every project-reference path; all referenced project files exist.
- The 0.4.0 main-branch baseline had **43 Core test cases**. The 0.5.0 recurrence change adds nine scheduler tests, bringing the branch source to **52 test cases**; its pull-request run is the verification source for this increment.
- Verified the QUNS enum values against the Microsoft Win32 reference: `QUNS_BUSY=2`, D3D fullscreen `=3`, presentation mode `=4`, accepts notifications `=5`.
- The same GitHub Actions run passed .NET 10 Windows self-contained publish, selected `dotnet format` checks, startup/single-instance process smoke test, Inno Setup compilation, ZIP/checksum assembly and artifact upload.

## Not verified

- No interactive CPU/RAM baseline has been collected on physical Windows hardware. Use `tools/Measure-NexaIsland.ps1` for compact idle, expanded idle, playing media, Focus-visible and Focus-hidden profiles; retain the raw CSV.

- The authoring environment has no .NET SDK or interactive Windows desktop; local build/test and visual QA were not performed.
- CI process smoke test does not confirm visual WPF rendering, WinGlass material appearance, DPI behavior, media controls, shutdown/sign-out behavior or installer install/uninstall behavior.
- The previous main-branch artifact was uploaded by Actions run [#29](https://github.com/legendarynetworksupport/NexaIsland/actions/runs/47500866427); it is a CI build artifact, not a signed public release. The recurrence branch must produce its own artifact after its Windows job passes.

## Next work required before 1.0

Continue with the original prompt's phases: finish extracting StateStore DTO validation/migration into Core tests; complete the Dynamic Island pill and accessibility; implement real Core Audio endpoint volume and shell icon/UNC cancellation; complete settings, localization, hotkeys and notifications; add Focus/Water analytics; add coverage reporting; record CPU/RAM baselines; and validate actual installation/upgrade/uninstall and mixed-DPI behavior on Windows 10/11. Do not tag this package as `v1.0.0`.
