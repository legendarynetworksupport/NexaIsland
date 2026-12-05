# Upgrade status against the supplied 1.0 specification

This file distinguishes source changes from runtime verification. The current package is an intermediate **0.4.0 platform upgrade**, not the completed 1.0 product.

| Item | Status | What is present / what remains |
|---|---|---|
| B01 | Implemented in source; Windows QA pending | Named mutex + activation event; verify two launches and tray count on Windows. |
| B02 | Partially implemented | Per-monitor foreground detection, correct QUNS values and tested Core policy; Windows fullscreen/game QA remains. |
| B03 | Partially implemented | Per-Monitor V2 manifest, DPI query, `WM_DPICHANGED` and display-change response; monitor selector and saved per-monitor placement are missing. |
| B04 | Partially implemented | Session-ending save path and cleanup; real sign-out/shutdown QA remains. |
| B05 | Partially implemented | Rotating logs and dispatcher/AppDomain/task exception handlers; review all failure paths on Windows. |
| B06 | Partially implemented | Position extrapolation and active-page progress timer; full drag/keyboard seek behavior still needs work and QA. |
| B07 | Partially implemented | 404 handling, search fallback, duration/album parameters, cancellation and Core parser tests; cache, title cleaner, plain-lyrics fallback and optional auto-fetch are missing. |
| B08 | Partially implemented | Hover-intent delays and last-page retention; animated morph, pinning and popup/focus-aware collapse are missing. |
| B09 | Partially implemented | Basic file-drop support exists; collapsed-pill drag-enter expansion and transition to Shelf are missing. |
| B10 | Not implemented to specification | Basic Pomodoro only; restart recovery, session counts, break policy, statistics and sounds are missing. |
| B11 | Partially implemented | Local water totals and goal-aware reminder scheduling; bottle presets/settings UI, undo, history chart and retention aggregation are missing. |
| B12 | Partially implemented | Basic add/complete/delete and due reminders; configurable due time, edit, recurrence, quick-add parser and filters are missing. |
| B13 | Partially implemented | Path-only shelf and confirmation for executable/script types; async existence checks, shell icons, folder support and UNC timeout are missing. |
| B14 | Partially implemented | Basic battery/network/Caps Lock display and keyboard volume shortcuts; Core Audio endpoint volume and event-driven power/network updates are missing. |
| B15 | Partially implemented | Schema marker, normalization, atomic replacement and `.bak` recovery; settings/data separation, debounce and migrations beyond schema 1 are missing. |
| B16 | Partially implemented | LRC parser and fullscreen policy moved to Core; `MainWindow.xaml.cs` remains a large monolith and there is no full ViewModel/module architecture. |
| B17 | Partially implemented | Existing settings controls retained; full vi/en localization, themes, global hotkeys, accessibility and visual polish are missing. |
| B18 | Partially implemented | Timed pill status and tray balloon fallback; notification queue, quiet hours and Windows toast backend are missing. |
| B19 | Partially implemented; CI verified | GitHub Actions run #8 passed Core tests, Windows publish, selected format checks, process smoke test, Inno Setup compilation and artifact upload; coverage reporting, signing and full release/tag QA remain. |
| B20 | Partially implemented | Startup checkbox re-entry guard, `--startup`, DPI/display handling and `ShowInTaskbar=False`; explicit extended styles and focus-stealing QA remain. |

## Verification performed

- Parsed all 7 project/XAML/manifest/props XML files successfully.
- Parsed the 3 GitHub YAML files successfully.
- Checked all 31 event-handler references in `MainWindow.xaml`; no missing handler names were found.
- Checked every project-reference path; all referenced project files exist.
- Added 17 LRC parser tests and 11 fullscreen-policy test cases. GitHub Actions run [#8](https://github.com/legendarynetworksupport/NexaIsland/actions/runs/47497304374) executed them successfully: **28/28 passed**.
- Verified the QUNS enum values against the Microsoft Win32 reference: `QUNS_BUSY=2`, D3D fullscreen `=3`, presentation mode `=4`, accepts notifications `=5`.
- The same GitHub Actions run passed Windows self-contained publish, selected `dotnet format` checks, startup/single-instance process smoke test, Inno Setup compilation, ZIP/checksum assembly and artifact upload.

## Not verified

- The authoring environment has no .NET SDK or interactive Windows desktop; local build/test and visual QA were not performed.
- CI process smoke test does not confirm visual WPF rendering, WinGlass material appearance, DPI behavior, media controls, shutdown/sign-out behavior or installer install/uninstall behavior.
- The artifact was uploaded to Actions run #8 and is available for 14 days; it is a CI build artifact, not a signed public release.

## Next work required before 1.0

Continue with the original prompt's phases: extract Focus/Water/Tasks and persistence into Core with tests; complete the Dynamic Island pill and accessibility; finish lyrics cache/title cleanup and media artwork/session selection; implement real Core Audio volume and event-driven system services; complete settings, localization, hotkeys and notifications; finish File Shelf async/shell behavior; add performance/coverage reporting; then validate the full workflow and installer on Windows 10/11. Do not tag this package as `v1.0.0`.
