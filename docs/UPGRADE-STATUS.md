# Upgrade status against the supplied 1.0 specification

This file distinguishes source changes from runtime verification. The 0.11.0 development increment adds runtime themes, motion/lifecycle handling and further startup resilience on top of the 0.10.2 security hardening; it is still an intermediate step toward 1.0.

| Item | Status | What is present / what remains |
|---|---|---|
| B01 | Improved in source; Windows QA pending | Named mutex + activation event; tray is created before optional initialization and exposes Show/Hide, Settings, log folder and Quit. Verify tray rendering and two launches on Windows. |
| B02 | Improved in source; Windows QA pending | Per-monitor foreground detection, documented QUNS values and a tested Core policy are wired into fullscreen checking. Verify fullscreen games/video, taskbar/Explorer exclusions and sleep/resume behavior on Windows. |
| B03 | Improved in source; desktop QA pending | Per-Monitor V2 and target-monitor DPI lookup feed IslandSizingPolicy; responsive compact/expanded sizes are calculated from work-area DIPs, UiSize Small/Medium/Large applies one root scale, and the rendered window is clamped to 90% of the work area. Mixed-DPI/unplug/replug and visual clipping still need hands-on validation. |
| B04 | Improved in source; Windows QA pending | Session-ending save/cleanup and suspend/resume recovery are wired. Real sign-out, shutdown, fast-user-switch and sleep/resume QA remain. |
| B05 | Improved in source; Windows QA pending | Startup and optional Media Session failures are logged and isolated; the tray is initialized early and CrashLogger falls back to %TEMP% if LocalAppData is unavailable. Review failure dialogs and log recovery on Windows. |
| B06 | Improved; manual Windows QA pending | Position extrapolation, active-page progress, mouse seek and Music-page Space/Media Play-Pause, Media Previous/Next and Ctrl+Left/Right five-second seek shortcuts are implemented in source. Verify player support and keyboard-focus behavior on Windows. |
| B07 | Improved; manual Windows QA pending | Direct lookup and 404 search fallback accept synced LRC or plain lyrics; Core normalizes common video-platform title/artist suffixes and parses plain text; UI only runs timed highlighting for synced lyrics. Optional auto-fetch and manual source/track-switch QA remain. |
| B08 | Implemented in source; Windows QA pending | Window bounds and corner radius morph with 280 ms expand / 220 ms collapse easing; expanded content reveal follows the morph, page/card choreography, sliding navigation indicator, Reduced Motion and Windows animation preference are wired. Modal, popup, input-capture and drag states defer collapse. GPU smoothness and hit testing still require visual QA. |
| B09 | Improved in source; Windows QA pending | Drag-over expands the compact island and successful drop pins paths and selects File Shelf. Native picker, confirmation and tray log-folder error dialogs are protected by a modal-depth collapse guard. Verify file/folder drop, drag cancellation and actual modal behavior on Windows. |
| B10 | Improved; manual Windows QA pending | UTC Focus deadlines, pause/resume and restart recovery remain; completed sessions now enter a local history with 365-day/1,000-record bounds and today/seven-local-day summaries. Existing lifetime counts remain; daily history starts with completions after 0.9.0. More detailed trends and sounds remain. |
| B11 | Core and UI improved; Windows QA pending | Water operations remain in tested Core services. The UI supports a saved personal-bottle amount, editable reminder window, 30/45/60/90/120-minute intervals, overnight windows and goal-aware scheduling. Quick add, user's bottle and Undo stay visible while goal/bottle/reminder settings are grouped in a collapsed expander. A graphical history chart and manual Windows notification QA remain. |
| B12 | Core tested; Windows interaction QA pending | Add/complete/delete/edit, due-time entry, All/Open/Done filtering, quick date/time tokens and daily/weekly/monthly recurrence use tested Core operations. Windows build compiles the UI; visual focus, editing and reminders still need manual interaction QA. |
| B13 | Improved | File and folder paths are supported; executable/script confirmation remains; path checks and shell launching run away from the WPF dispatcher to avoid UI freezes on slow UNC targets. Shell icons and cancellable UNC resolution remain. |
| B14 | Improved in source; Windows QA pending | Battery/network/Caps Lock status and default render endpoint volume/mute controls are implemented. Endpoint state refreshes while System is visible; PowerModeChanged refreshes the system snapshot on resume. Device changes and no-endpoint behavior still need hardware QA. |
| B15 | Implemented in source; migration QA pending | Schema 3 adds UiSize Small/Medium/Large, theme, custom accent, opacity, Reduced Motion and Pin Open with allow-list/range normalization. Pure Core ThemePreferences tests cover legacy missing fields, top-level JSON round-trip, invalid theme/HEX and opacity clamping; StateStore applies the same normalization while preserving the current settings shape. Other DTO migrations, settings/data separation and debounce remain. |
| B16 | Partially implemented | LRC parser and fullscreen policy moved to Core; `MainWindow.xaml.cs` remains a large monolith and there is no full ViewModel/module architecture. |
| B17 | Implemented in source; accessibility QA pending | Midnight/Aurora/Sunset/Mono/Light/WindowsAccent palettes, six-digit HEX accent, contrast-aware text/gradient companion, 60–100% opacity and dynamic resources are implemented. Main navigation/page names and File Shelf/Focus headings use Vietnamese; complete page-by-page terminology verification, high-contrast/screen-reader checks and manual visual review on each theme remain. |
| B18a | Improved in source; CI and publisher setup pending | Added NuGet audit warnings-as-errors, CodeQL C# analysis, Dependabot, immutable Actions refs, tag provenance checks, SHA-256 manifests and optional Authenticode signing. Dependency Review still awaits repository Dependency Graph; signing needs a trusted publisher certificate and external reputation/file scans remain. |
| B18b | Partially implemented | Timed status pill and tray balloon fallback are present; notification queue, quiet hours and native Windows toast backend remain. |
| B19 | Build/package CI verified; release validation remains | 0.9.1 separates portable ZIP and installer into independent Actions artifacts, each with its own SHA256 file. The release job reconstructs the standalone EXE from the verified ZIP and regenerates a combined manifest. Coverage reporting, signing and full tag-release QA remain. |
| B20 | Improved in source; Windows QA pending | Startup checkbox synchronization, --startup, DPI/display handling and ShowInTaskbar=False are implemented. Explicit extended styles, tray/taskbar visibility and focus-stealing behavior need Windows QA. |

## Verification performed

- Parsed all 7 project/XAML/manifest/props XML files successfully.
- Parsed the 3 GitHub YAML files successfully.
- Checked all 67 event-handler references in MainWindow.xaml; no missing handler names were found.
- Startup source audit documented the schema-1 fullscreen default migration and the post-ContentRendered visibility recovery path; see docs/DECISIONS.md.
- Checked every project-reference path; all referenced project files exist.
- Checked 84 StaticResource references in App.xaml/MainWindow.xaml; all referenced keys exist. All 19 dynamic theme brush keys used by the UI exist in each of the five shipped palette dictionaries (31 keys per dictionary).
- Core test coverage has expanded since the 0.4.0 baseline; the current theme preference tests verify legacy defaults, JSON round-trip and value normalization.
- Verified the QUNS enum values against the Microsoft Win32 reference: `QUNS_BUSY=2`, D3D fullscreen `=3`, presentation mode `=4`, accepts notifications `=5`.
- The same GitHub Actions run passed .NET 10 Windows self-contained publish, selected `dotnet format` checks, startup/single-instance process smoke test, Inno Setup compilation, ZIP/checksum assembly and artifact upload.
- 0.10.0 adds Core Audio endpoint controls; their behavior against installed output devices remains a manual Windows QA item.

## Not verified

- No interactive CPU/RAM baseline has been collected on physical Windows hardware. Use `tools/Measure-NexaIsland.ps1` for compact idle, expanded idle, playing media, Focus-visible and Focus-hidden profiles; retain the raw CSV.

- The authoring environment has no .NET SDK or interactive Windows desktop; local build/test and visual QA were not performed.
- CI process smoke test does not confirm visual WPF rendering, WinGlass material appearance, DPI behavior, media controls, shutdown/sign-out behavior or installer install/uninstall behavior.
- The previous main-branch artifact was uploaded by Actions run [#29](https://github.com/legendarynetworksupport/NexaIsland/actions/runs/47500866427); it is a CI build artifact, not a signed public release. The recurrence branch must produce its own artifact after its Windows job passes.

## 0.9.1 distribution verification

- The 0.9.0 Windows build log measured the self-contained EXE at 78.12 MB. The combined Actions artifact was 227,937,323 bytes because it contained the EXE, ZIP containing that EXE, and installer containing that EXE.
- 0.9.1 uploads two independent downloads: portable ZIP + portable SHA256, and installer + installer SHA256. Users choose one; the two packages are no longer nested in a single 228 MB download.
- The tag release job validates both package manifests, extracts the EXE byte-for-byte from the portable ZIP, and validates the original combined `SHA256SUMS.txt` carried alongside the installer artifact before publishing. The release-job path is exercised only by a version tag.
- This optimizes delivery size, not the self-contained binary payload. Keep WPF trimming/AOT disabled unless a separate compatibility investigation proves it safe.

## 0.9.0 additions and manual verification

- Focus history is stored locally in the existing settings JSON. The statistics are grouped by the Windows local time zone and show the latest seven calendar days, including zero-intake days; history is pruned to one year and capped at 1,000 records.
- Because 0.8.0 stored only a lifetime completed-session count, no per-day history can be inferred for older Focus sessions. New records begin when sessions complete after 0.9.0 is installed.
- Media shortcuts are handled only while the expanded Music page is active. Editable text controls are excluded so Space and Ctrl+Arrow remain usable while entering text.
- WinGlass changes in this increment clarify fallback/status behavior; actual DWM material rendering still requires interactive Windows QA.

## Next work required before 1.0

Continue with the remaining 1.0 work: extract StateStore DTO validation/migration cases into Core tests; complete File Shelf shell icons and cancellable UNC resolution; finish the Vietnamese terminology/accessibility sweep, global hotkeys and Windows toast notifications; expand Focus trends and add graphical Water analytics; add coverage reporting; record CPU/RAM baselines; and validate install/upgrade/uninstall, screen-reader use, sleep/resume and mixed-DPI behavior on Windows 10/11. The theme system and motion service exist in source but still need hands-on visual QA. Do not tag this package as v1.0.0.


## 0.10.2 security hardening

- NuGet restore/build fails on known package advisories NU1901–NU1904. CodeQL C# analysis, NuGet auditing and scheduled Dependabot are configured. Pull-request Dependency Review awaits the repository Dependency Graph setting.
- GitHub Actions references are pinned to immutable SHAs, job permissions are scoped, and only tags reachable from `main` can reach the release/provenance path.
- The application bounds local settings and third-party lyrics response size/depth, limits lyrics candidates, and asks before opening a broader set of executable/script/shortcut extensions.
- SHA-256 verification instructions and GitHub artifact-attestation verification are documented for tagged GitHub Releases.
- Authenticode signing is optional and only becomes active when a trusted code-signing certificate is supplied through protected GitHub Actions secrets. There is no private key in source control. Until then, files remain unsigned.


## 0.11.0 theme, motion and lifecycle work

- Runtime palettes and custom accent/opacity preferences use dynamic WPF resources and settings schema 3. Core tests cover HEX parsing, relative luminance, accent contrast and gradient companion behavior.
- IslandMotionService owns event-triggered morph, page/card, navigation, status, logo and progress animations. Collapse stops content clocks while allowing the window morph to reach its compact target; Reduced Motion and Windows animation preference bypass movement.
- Native file/folder/confirmation dialogs use a modal-depth guard so hover collapse cannot hide the surface behind a modal window. Fullscreen polling is stopped when the user closes the island to tray.
- SystemEvents.PowerModeChanged stops transient animation on suspend and refreshes placement, reminder scheduling, Focus and media state on resume.
- CI verifies Core tests, Windows self-contained publish, format check, launch/single-instance smoke test, installer build, portable ZIP/checksum and artifact upload for the validated branch revision. It does not prove interactive visual rendering, GPU morph smoothness, sleep/resume delivery, real audio devices or install/uninstall on a physical Windows device.
