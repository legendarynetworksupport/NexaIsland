# Upgrade status against the supplied 1.0 specification

This file distinguishes source changes from runtime verification. The 0.10.2 increment adds security hardening and release provenance on top of the 0.10.1 monochrome identity/UI and 0.10.0 Core Audio controls; it is still an intermediate step toward 1.0.

| Item | Status | What is present / what remains |
|---|---|---|
| B01 | Implemented in source; Windows QA pending | Named mutex + activation event; verify two launches and tray count on Windows. |
| B02 | Partially implemented | Per-monitor foreground detection, correct QUNS values and tested Core policy; Windows fullscreen/game QA remains. |
| B03 | Improved; desktop QA pending | Per-Monitor V2, DPI/display response, selectable and persisted target monitor, Core sizing policy, 90% work-area clamp, and physical-pixel placement on the selected monitor; mixed-DPI and unplugged-display behavior still need hands-on validation. |
| B04 | Partially implemented | Session-ending save path and cleanup; real sign-out/shutdown QA remains. |
| B05 | Partially implemented | Rotating logs and dispatcher/AppDomain/task exception handlers; review all failure paths on Windows. |
| B06 | Improved; manual Windows QA pending | Position extrapolation, active-page progress, mouse seek and Music-page Space/Media Play-Pause, Media Previous/Next and Ctrl+Left/Right five-second seek shortcuts are implemented in source. Verify player support and keyboard-focus behavior on Windows. |
| B07 | Improved; manual Windows QA pending | Direct lookup and 404 search fallback accept synced LRC or plain lyrics; Core normalizes common video-platform title/artist suffixes and parses plain text; UI only runs timed highlighting for synced lyrics. Optional auto-fetch and manual source/track-switch QA remain. |
| B08 | Improved in source; Windows QA pending | Compact/expanded morph uses a 280 ms expand / 200 ms collapse storyboard, rounded-corner interpolation and delayed expanded-area fade; page transitions and reduced-motion support are wired. Pin-open and combo/modal-aware hover collapse are persisted. Verify native HWND resizing and popup behavior on Windows. |
| B09 | Improved in source; Windows QA pending | Drag-enter on the compact pill expands the island, switches to File Shelf and prevents hover-collapse until drop/leave. Verify OLE drag routing across nested WPF controls on Windows. |
| B10 | Improved; manual Windows QA pending | UTC Focus deadlines, pause/resume and restart recovery remain; completed sessions now enter a local history with 365-day/1,000-record bounds and today/seven-local-day summaries. Existing lifetime counts remain; daily history starts with completions after 0.9.0. More detailed trends and sounds remain. |
| B11 | Core and UI improved; Windows QA pending | Water operations remain in tested Core services. The UI now supports a saved personal-bottle amount, editable reminder window, 30/45/60/90/120-minute intervals, overnight windows and goal-aware scheduling. A graphical history chart and manual Windows notification QA remain. |
| B12 | Core services and tests added; UI CI pending | Task models and collection rules now live in Core; add/complete/delete/edit, due-time entry, All/Open/Done filtering, quick date/time tokens and daily/weekly/monthly recurrence use the same tested Core operations. |
| B13 | Improved | File and folder paths are supported; executable/script confirmation remains; path checks and shell launching run away from the WPF dispatcher to avoid UI freezes on slow UNC targets. Shell icons and cancellable UNC resolution remain. |
| B14 | Improved in source; Windows QA pending | Battery/network/Caps Lock status remains; the default render endpoint now supports direct Core Audio volume read/write and mute through a slider and 5% step buttons. Endpoint state refreshes only while the System page is visible; event-driven power/network updates and hands-on audio-device QA remain. |
| B15 | Improved; persistence refactor remains partial | Schema 5 with additive defaults/normalization for theme, sizing, pin and motion preferences; atomic replacement and `.bak` recovery remain. Settings/data separation, save debounce and a comprehensive versioned migration pipeline are still missing. |
| B16 | Partially implemented | LRC parser and fullscreen policy moved to Core; `MainWindow.xaml.cs` remains a large monolith and there is no full ViewModel/module architecture. |
| B17 | Improved in source; Windows QA pending | Added the island/sun brand mark and six switchable semantic themes (Midnight, Aurora, Sunset, Mono, Light, Windows accent), live DynamicResource brushes, custom HEX accent, 60–100% surface opacity, accent gradients, 13 px body controls and 19 px page titles. Windows High Contrast now overrides app palettes with system colors and restores the saved theme when disabled; system-color readability and live theme contrast still need real-device QA. |
| B18 | Improved in source; CI and publisher setup pending | Added NuGet audit warnings-as-errors, CodeQL C# analysis, weekly Dependabot updates, SHA-pinned Actions, tag-to-main release provenance guard, SHA256 manifests and GitHub attestations for tag releases. Local settings and lyrics responses have size/depth limits; File Shelf confirms a wider set of executable/script types. PR Dependency Review is pending until GitHub Dependency Graph is enabled in repository settings. Optional Authenticode SHA-256/RFC3161 signing is wired for trusted builds but requires the repository owner to configure a trusted CA PFX and password as protected Actions secrets. Chrome/Safe Browsing, Defender and SmartScreen reputation still require real-file review; signing is not a malware-clean guarantee. |
| B18 | Partially implemented | Timed pill status and tray balloon fallback; notification queue, quiet hours and Windows toast backend are missing. |
| B19 | Build/package CI verified; release validation remains | 0.9.1 separates portable ZIP and installer into independent Actions artifacts, each with its own SHA256 file. The release job reconstructs the standalone EXE from the verified ZIP and regenerates a combined manifest. Coverage reporting, signing and full tag-release QA remain. |
| B20 | Partially implemented | Startup checkbox re-entry guard, `--startup`, DPI/display handling and `ShowInTaskbar=False`; explicit extended styles and focus-stealing QA remain. |

## Verification performed

- Parsed all 7 project/XAML/manifest/props XML files successfully.
- Parsed the 3 GitHub YAML files successfully.
- Checked all 31 event-handler references in `MainWindow.xaml`; no missing handler names were found.
- Checked every project-reference path; all referenced project files exist.
- Core test coverage has expanded since the 0.4.0 baseline; the 0.9.0 pull-request run is the verification source for the current count.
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

Continue with the original prompt's phases: finish extracting StateStore DTO validation/migration into Core tests; complete the Dynamic Island pill and accessibility; finish File Shelf shell icons and cancellable UNC resolution; complete settings, localization, global hotkeys and notifications; expand Focus trends and Water analytics; add coverage reporting; record CPU/RAM baselines; and validate actual installation/upgrade/uninstall and mixed-DPI behavior on Windows 10/11. The new brand and navigation treatment still needs visual review on real Windows DPI configurations. Do not tag this package as `v1.0.0`.


## 0.10.2 security hardening (verification pending)

- NuGet restore/build fails on known package advisories NU1901–NU1904. CodeQL C# analysis, NuGet auditing and scheduled Dependabot are configured. Pull-request Dependency Review awaits the repository Dependency Graph setting.
- GitHub Actions references are pinned to immutable SHAs, job permissions are scoped, and only tags reachable from `main` can reach the release/provenance path.
- The application bounds local settings and third-party lyrics response size/depth, limits lyrics candidates, and asks before opening a broader set of executable/script/shortcut extensions.
- SHA-256 verification instructions and GitHub artifact-attestation verification are documented for tagged GitHub Releases.
- Authenticode signing is optional and only becomes active when a trusted code-signing certificate is supplied through protected GitHub Actions secrets. There is no private key in source control. Until then, files remain unsigned.


## 0.11.0 — Startup and sizing improvements

- Startup now uses a safe-mode boundary and initializes the tray before optional integrations. The tray exposes Show, Hide, Settings, log-folder and Quit actions with an embedded-icon fallback.
- The UI-size choice (Small/Medium/Large) is persisted using schema 5. Missing or invalid values migrate to Medium without changing existing user data.
- Compact and expanded dimensions are calculated in Core from the selected monitor's work area in DIPs, bounded to 90% of the available area. One root LayoutTransform scales the whole surface consistently.
- Native positioning uses physical virtual-desktop coordinates. The previous calculation divided the monitor's global screen origin by the monitor DPI, which was incorrect for non-primary monitors.
- Automated Core sizing tests were added. Actual 100–200% DPI and mixed-monitor behavior remains pending on Windows.


## 0.11.0 — theme system

- The WPF color tokens were extracted into `Themes/Theme.<Name>.xaml`; shared non-color corner tokens live in `Themes/Tokens.xaml`.
- Theme-aware brush consumers use `DynamicResource`, including generated Lyrics, Tasks and File Shelf elements. Theme selection replaces the active merged dictionary at runtime.
- Themes: Midnight (default), Aurora, Sunset, Mono, Light and Windows accent. Windows accent attempts to read the user's accent and app light/dark setting; unavailable/high-contrast registry data falls back to Midnight.
- Accent override accepts validated `#RRGGBB`; surface opacity is clamped to 60–100%. These settings are persisted in schema 5 with safe defaults for older settings files.
- Core tests cover HEX parsing, WCAG contrast calculations and theme-name migration. Palette rendering, real Windows accent registry values and contrast at all control states need manual Windows review.

- Motion uses short RenderTransform/Opacity/Window-size storyboards only during explicit interaction; music pulse runs only while playing on the visible Music page. No new decorative DispatcherTimer was added.
- The Reduce motion setting and Windows `SystemParameters.ClientAreaAnimation` disable transitions. Stopping/closing/hiding the island clears transient clocks and restores transforms.
- A saved Pin open setting keeps the island expanded across launch/activation. Popup, modal-dialog and file-drag state prevent hover-intent collapse.
