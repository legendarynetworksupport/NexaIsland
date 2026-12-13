# Technical decisions and validation record

## 2026-12-05 — Intermediate platform upgrade

### Scope delivered in this source package

- Added `NexaIsland.Core` for the LRC parser and a separate xUnit test project. Core remains platform-independent.
- Kept the existing WPF app and persisted settings schema compatible with the 0.1.0 JSON file; added `SchemaVersion` defaulting to 0 for older files and migrated it to 1.
- Retained the existing WPF/Windows x64/self-contained/single-file approach at that milestone. The initial package targeted .NET 8; it was subsequently retargeted to .NET 10 LTS in the 0.4.0 foundation branch. `PublishTrimmed` and `InvariantGlobalization` remain disabled in the build script.
- Added one process mutex plus an activation event; second launches signal the existing process. The activation listener starts after the first window is shown, so startup signals are retained by the auto-reset event. `--startup` hides before media initialization and does not intentionally activate the window.
- Added rotating logs (1 MiB × 3) and AppDomain, dispatcher and unobserved-task exception handlers. Dispatcher-fatal failures are logged and the app shuts down rather than continuing in an unknown UI state.
- Added Per-Monitor V2 DPI-awareness declarations and response to WM_DPICHANGED / display-settings events. Initial 0.2 implementation used the primary monitor; 0.4.0 adds a saved monitor selector and target-monitor DPI lookup, with mixed-DPI placement still awaiting manual verification.
- Fullscreen logic excludes shell desktop/tray windows and checks Windows notification state before using rectangle coverage as a fallback. `FullscreenPolicy` is pure Core code and has tests for QUNS_BUSY=2, D3D fullscreen=3, presentation=4 and accepts-notifications=5. This corrects an enum-value mistake found during API verification against the Microsoft Win32 reference (https://learn.microsoft.com/en-us/windows/win32/api/shellapi/ne-shellapi-query_user_notification_state).
- Added `.bak` settings recovery and single-instance smoke test; no destructive migration is intended.
- Extracted the LRC parser. Tests cover empty/null input, fractions, multiple timestamps, metadata, offsets, sorting and invalid seconds.
- Added portable package, checksum, Inno Setup installer and a split-permission release workflow.

### Dependencies

- Added xUnit 2.9.3, xUnit runner 3.1.5 and Microsoft.NET.Test.Sdk 17.13.0 for tests only. These packages are not included in the published WPF application runtime. The LRC parser uses only the .NET base class library.
- No new runtime UI, DI, logging or media dependencies were added.

### GitHub Actions version validation

The workflow action major tags were checked against their upstream GitHub release/documentation pages on 2026-12-05:

- `actions/checkout@v7` — upstream `v7.0.1` exists: https://github.com/actions/checkout/releases
- `actions/setup-dotnet@v6` — upstream `v6.1.0` exists: https://github.com/actions/setup-dotnet/releases
- `actions/upload-artifact@v7` — upstream `v7.0.2` exists: https://github.com/actions/upload-artifact/releases
- `actions/download-artifact@v8` — upstream `v8.0.2` exists: https://github.com/actions/download-artifact/releases
- `softprops/action-gh-release@v3` — upstream `v3.0.5` exists: https://github.com/softprops/action-gh-release/releases

The workflow gives `contents: read` to build/test jobs and `contents: write` only to the tag-triggered release job.

### Verification boundaries

- No .NET SDK or interactive Windows desktop is installed in the authoring environment, so local `dotnet build`, local `dotnet test` and manual WPF testing were not available here.
- GitHub Actions run [#8](https://github.com/legendarynetworksupport/NexaIsland/actions/runs/47497304374) completed successfully on 2026-12-05: all 28 Core tests passed; Windows self-contained WPF publish, selected `dotnet format` checks, startup/single-instance smoke test, Inno Setup compilation, portable ZIP/checksum creation and artifact upload all passed.
- The uploaded `NexaIsland-win-x64` artifact is available from that run for 14 days. The workflow's process smoke test does not verify visual rendering or user interaction.
- Still requires interactive Windows QA: WinGlass Acrylic/Mica appearance, Windows 10 fallback, DPI/multiple monitors, tray/menu, media controls, sign-out/shutdown, and actually installing/upgrading/uninstalling the generated setup package.

## 2026-12-05 — WinGlass and CI repair (0.3.0)

- The first Actions run failed because `LrcParser.cs` used an invalid expression combining an integer and a range. The source now uses a parenthesized range start; the subsequent Ubuntu Core test job passed.
- The first workflow had no packaging/upload steps after installing Inno Setup. The revised workflow now creates the portable ZIP, standalone EXE, per-user installer, SHA256 manifest, and uploads one `NexaIsland-win-x64` artifact. Tag builds have a separate least-privilege release job.
- Added `global.json` with .NET SDK 8.0.400 and `latestFeature` roll-forward, so the installed .NET 8 patch SDK is selected even on hosted runners that also contain .NET 10/11.
- Added a WinGlass selector with Acrylic, Mica, and Off options. On Windows 11 build 22621+, it requests `DWMSBT_TRANSIENTWINDOW` (Desktop Acrylic) or `DWMSBT_MAINWINDOW` (Mica) using `DwmSetWindowAttribute(DWMWA_SYSTEMBACKDROP_TYPE)`; Windows 10 and unsupported configurations retain a readable translucent fallback. The choice is stored in existing settings JSON.
- The app window uses a non-layered WPF HWND to allow DWM backdrops. Verify its appearance on Windows 11 and fallback readability on Windows 10; native backdrop behavior is not visually certified by the non-interactive CI runner.
- The Actions smoke check starts the published app in startup-hidden mode, launches it a second time to verify single-instance behavior, confirms the second process exits while the first remains alive, then stops the first process.

### Current Actions verification
- The first run exposed CS0019 in the LRC parser. The next Windows publish exposed missing `System.IO`/`System.Net.Http` imports, WPF/WinForms type-name ambiguities and invalid `DispatcherTimer.Priority` initializers. These errors were fixed on `codex/fix-ci-and-glass`.
- The final branch run [#8](https://github.com/legendarynetworksupport/NexaIsland/actions/runs/47497304374), commit `ca489f8`, completed with conclusion `success`: Core tests passed (28/28); Windows WPF publish passed; selected formatting checks passed; EXE startup and single-instance smoke test passed; Inno Setup compiled; portable ZIP, standalone EXE and SHA256 manifest were assembled; artifact upload succeeded.
- This verifies the build and automated process smoke check, not full interactive UI behavior. Do not tag this intermediate package as `v1.0.0`.

## Framework lifecycle decision (checked 2026-12-05)

The 0.4.0 foundation migrates the WPF app, Core library, tests, SDK pin and CI runners to .NET 10 LTS. Microsoft lists .NET 10 LTS through November 14, 2028; .NET 8 ended support on November 10, 2026. This avoids starting the first release on an unsupported runtime. Keep .NET 10 servicing updates current. Reference: https://dotnet.microsoft.com/en-us/platform/support/policy.

## 2026-12-05 — First-release foundation and performance work (0.4.0)

- Retargeted the app, Core and test projects to `net10.0-windows10.0.19041.0` / `net10.0`; `global.json`, Windows/Linux setup-dotnet jobs and build script now target .NET 10 SDK.
- Added a UTC deadline-based Focus session clock and persisted Focus state. The app restores running/paused/expired Focus and Break phases after restart. The Focus countdown timer only runs every second while the Focus page is visible; while collapsed/hidden it is scheduled for the next deadline.
- Added quick task tokens (`#today`, `#tomorrow`, `#yyyy-MM-dd`, `@HH:mm`), edit and status filter UI.
- Added Water undo and a seven-day rollup.
- Added monitor selection persisted by display device name and target-monitor effective DPI lookup; mixed-DPI placement still needs desktop QA.
- File Shelf now accepts directories and runs existence checks/ShellExecute off the WPF dispatcher so a slow or disconnected UNC path cannot block input/rendering.
- Media event bursts are coalesced to a single active refresh plus one pending refresh. Position-only timeline updates do not trigger redundant WPF metadata/layout events.
- Lyrics lookup results are cached in memory with a 64-entry maximum, 15-minute positive TTL and 2-minute empty-result TTL.
- Added `tools/Measure-NexaIsland.ps1` and `docs/performance.md` for repeatable CPU, working-set, private-bytes, handle and thread sampling. No performance target is marked achieved until interactive measurements are recorded on real Windows machines.
- These additions do not complete the full v1.0 spec: module/ViewModel separation, settings/data migration, complete bilingual/themes, Core Audio endpoint volume, shell icons, cancellable UNC behavior, recurrence, richer statistics, toast notifications, accessibility, coverage and interactive Windows QA remain.

## Remaining 1.0 decisions / work

The supplied upgrade specification's Phases 1–9 are not complete. Highest priority follow-up items include extracting Focus/Water/Tasks/storage logic into Core and tests; making Focus resumable across restarts; separating settings and user data; complete theme and vi/en resource localization; multi-monitor positioning; a full module/feature architecture; actual Core Audio volume endpoint support; asynchronous File Shelf icon/existence checks; complete notification routing; and desktop QA. Do not tag this intermediate source as `v1.0.0`.


## 2026-12-06 — Water reminders and personal bottle (0.7.0)

- Added `WaterReminderPolicy` to Core so reminder eligibility and next-due calculation are deterministic and covered by cross-platform tests.
- The reminder window uses local wall-clock times with an inclusive opening and exclusive closing boundary. A start time later than the end time represents an overnight window; equal values mean an all-day window to avoid an accidentally disabled schedule.
- Reminder intervals are normalized to 15–240 minutes in persisted state. The UI exposes the supported presets of 30, 45, 60, 90 and 120 minutes.
- Reaching the daily water goal means no further reminder is scheduled until the local-day boundary triggers a re-evaluation. A recently recorded drink also restarts the reminder interval so the app does not immediately ask the user to drink again. The policy schedules the next eligible time rather than polling.
- The existing `WaterBottleMl` setting is now exposed in the UI and can be used as a one-tap quick-add amount. Existing 150/250/500 ml buttons remain.
- Settings are additive JSON properties with safe defaults; no data migration or runtime package is required.
- CI formatting verification now includes the new Core policy and tests. Physical Windows UI/time-window QA remains outstanding.


## 2026-12-06 — Lyrics fallback and metadata normalization (0.8.0)

- A lyrics lookup may return synchronized LRC or plain text. The Core-facing result identifies the mode explicitly so the UI never tries to time-highlight plain text.
- Prefer valid synchronized timestamps; when LRCLIB has no usable synchronized lines, fall back to plain lyrics from the same response or the search endpoint.
- Keep the existing strict duration tolerance (three seconds) when a duration is available during search fallback. Do not silently show lyrics for a different recording merely because its title matched.
- Normalize only common video-platform suffixes such as Official Video/Audio, Lyrics, Visualizer, HD and 4K before lookup. Preserve meaningful qualifiers such as Live and Remastered.
- Plain lyric parsing normalizes CRLF/CR, removes a leading UTF-8 BOM, trims line edges and preserves blank lines between stanzas.
- The UI displays an explicit unsynchronized status and does not start the 500 ms lyric highlight timer for plain-text results.
- No new package, background poll or persisted schema property is required.


## 2026-12-06 — Focus history and Music keyboard controls (0.9.0)

- Added a planned-duration field to the existing Focus session state so a completed run can be recorded once before the clock advances into Break or resets after an expired cycle.
- Focus history stores completion time in UTC and planned focus duration. The Core summary converts completion times to the supplied local time zone, includes empty days in the seven-day view, retains at most 365 days and 1,000 records, and rejects invalid/future records.
- History is additive to the existing `settings.json`; the schema version, file path and lifetime completed-session counter are unchanged. No daily breakdown is invented for older sessions because only a lifetime counter existed before 0.9.0.
- Music shortcuts are app-window scoped: Space/Media Play-Pause, Media Previous/Next and Ctrl+Left/Right seek by five seconds while the expanded Music page is active. Text-editing controls are excluded. These are not system-wide hotkeys.
- Focus statistics refresh on application restore and completed-session transitions only. They add no polling timer; existing countdown cadence remains unchanged.
- WinGlass work in this increment clarifies DWM/fallback status text and the readability intent. Native material appearance still requires interactive Windows verification.
- Verification boundary: CI can compile the WPF project, run Core tests and perform the existing process smoke test, but cannot certify real keyboard focus, DWM rendering or media-provider behavior.


## 2026-12-06 — Smaller Actions downloads without trimming the application (0.9.1)

- Measurement from the successful 0.9.0 Windows publish job: `NexaIsland.exe` was 78.12 MB. The Actions artifact was 227,937,323 bytes because it uploaded three overlapping deliverables: the standalone EXE, a portable ZIP containing that EXE, and an installer containing the same EXE.
- Split Actions downloads into `NexaIsland-portable-win-x64` and `NexaIsland-installer-win-x64`. Each has a package-specific SHA256 manifest. Users can download only the package format they want; the standalone EXE is not duplicated in the Actions artifacts.
- Keep the standalone EXE in versioned GitHub Releases. The release job downloads both artifacts, verifies each package checksum, extracts the EXE byte-for-byte from the portable ZIP, then validates the original combined `SHA256SUMS.txt` carried in the installer artifact against the reconstructed EXE, ZIP and installer.
- Do not turn on `PublishTrimmed`, Native AOT or invariant globalization as a size shortcut for this WPF/WinRT application. The delivered EXE is already below 100 MB; trimming or runtime changes would risk reflection/XAML/WinRT compatibility and user-machine requirements without addressing the duplicated Actions bundle.
- This is a packaging-only optimization. No app code, runtime dependency, persisted state or UI behavior changes.


## 2026-12-06 — Native Core Audio output control (0.10.0)

- Added a small Windows-only interop service over the built-in MMDevice / IAudioEndpointVolume COM interfaces. It reads and sets the default multimedia render endpoint's master scalar volume and mute state.
- The System page now exposes endpoint volume in a slider, 5% step buttons and a mute toggle. It re-reads endpoint state with the existing 12-second System-page refresh; the timer runs only while the expanded System page is active.
- Slider writes use a 140 ms interaction debounce so dragging does not repeatedly activate COM objects. No audio endpoint polling runs when the System page is hidden/collapsed.
- Replaced synthetic volume-key injection with direct endpoint calls. COM failures appear as an unavailable endpoint state and are logged once per unavailable period; the app does not display a false success.
- No NuGet runtime package, persisted setting or background worker was added. Build/COM activation is CI-verifiable; matching physical device changes, USB/Bluetooth reconnects and live synchronization with Windows Settings still require manual Windows QA.


## 2026-12-06 — Nexa Island brand system and WPF UI refresh (0.10.1)

- Established a warm, non-blue brand palette: graphite surfaces, ivory/stone text, terracotta action accent and sage secondary accent. The palette and rationale are recorded in `docs/brand-guidelines.md`.
- Added editable `nexa-mark.svg` and `nexa-logo.svg` assets plus a multi-size Windows ICO derived from the new island/sun concept. The same ICO is consumed by the app executable, system tray and Inno Setup installer.
- Rebuilt application resources as semantic WPF brushes and reusable control styles. Updated the compact header, navigation surface and vector outline navigation icons; selection is exposed through both background and accent foreground.
- Added visible keyboard focus, pressed, hover and disabled states while keeping native WPF controls, existing page handlers and app behavior.
- Saved the master tokens and implementation contracts in `design-system/nexaisland/MASTER.md`. Decisions follow UI/UX Pro Max WPF guidance: XAML resources for styling, semantic tokens, native controls, accessible names for icon-only actions, keyboard focus and DPI-safe vector geometry.
- No runtime dependency or settings schema change was added. CI must validate XAML compilation and publish; visual, tray, contrast and accessibility behavior still need a physical Windows 10/11 review.


## 2026-12-06 — Monochrome glass direction and Windows icon correction (0.10.1)

- Refined the first identity draft to the requested modern black-and-white direction: white floating-island mark, smoked-black platform, translucent white borders and monochrome navigation.
- Replaced the warm accent palette with semantic grayscale tokens. Windows 11 Acrylic/Mica remains preferred where DWM accepts it; unsupported systems receive a smoked-black fallback rather than an unverified claim of native blur.
- Regenerated `Assets/nexa.ico` as a valid Windows icon resource with explicit 16, 32 and 48 px DIB image entries. The same file remains the source for the executable, tray and installer.
- Kept all app surfaces token-driven; no new runtime dependency, data field, recurring timer or blur animation was introduced.


## 2026-12-07 — Security baseline and release provenance

- Enabled NuGet vulnerability auditing for all dependency scopes and treats NuGet advisories NU1901–NU1904 (low through critical) as errors during restore/build.
- Added CodeQL C# analysis, NuGet vulnerability reporting and weekly Dependabot updates for NuGet and GitHub Actions. Pull-request Dependency Review is deferred until the repository's Dependency Graph setting is enabled.
- Pinned workflow actions to reviewed immutable commit SHAs; reduced job permissions to the minimum required.
- Added explicit size/depth/count limits to remote LRCLIB responses and local settings JSON; rejects oversized metadata and bounds search candidates. Expanded File Shelf's executable/script/shortcut confirmation list.
- Release builds now require their tag commit to be reachable from `main`, publish SHA-256 manifests, and create GitHub artifact attestations for release assets. These attestations show build provenance; they are not a malware scan or a guarantee that a file is safe.
- Added optional SHA-256 Authenticode signing with RFC 3161 timestamping for trusted main/tag builds. No signing private key/certificate was committed. Real signing and the corresponding SmartScreen/reputation improvement remain dependent on the repository owner provisioning a trusted CA certificate in protected GitHub Actions secrets.
- No elevation, telemetry, app-data upload, runtime dependency or settings schema change was introduced.


## 2026-12-13 — Startup recovery audit (phase 1)

- Static audit found several failure paths that could leave a user without a usable recovery surface: StateStore created its LocalAppData directory during field initialization, before the main-window constructor completed; settings were loaded synchronously on the WPF dispatcher; and MediaSessionService.StartAsync was awaited without a local fallback, allowing an optional WinRT/media failure to reach the dispatcher-fatal handler and close the application.
- Tray initialization occurred only after settings parsing, monitor selection, positioning and DWM setup. A failure earlier in this sequence could prevent the tray icon from being created. The tray menu also lacked direct Settings and log-folder actions.
- The store constructor is now side-effect free; settings are loaded on a background task and unexpected storage errors fall back to defaults while retaining .bak recovery. Crash logs try %LOCALAPPDATA%\\NexaIsland\\logs first and fall back to %TEMP%\\NexaIsland\\logs if the preferred directory cannot be written.
- Tray creation now happens before the rest of window initialization and provides Show/Hide, Settings, Open log folder, startup toggle and Quit. Media-session startup is isolated and reports a Vietnamese status message without disabling the rest of the island.
- Root-cause confidence: the reported machine-specific failure was not reproduced and no startup log/dump from that machine was available. The items above are confirmed unsafe startup paths that are now guarded; they are not asserted as the single proven cause of the original report.
- Verification boundary: Core tests, Windows WPF publish, formatting, visible-window launch smoke test and single-instance activation smoke test ran in GitHub Actions. A non-interactive Windows runner cannot verify tray rendering, a machine without audio/media devices, LocalAppData ACL failures, mixed-DPI placement or final visual appearance.


## 2026-12-13 — Adaptive theme, sizing and island interaction phases

- Phase 2 introduced a pure Core sizing policy and persisted Small/Medium/Large size preference. WPF derives dimensions from the selected monitor work area in DIPs, clamps the scaled window to 90% of the work area and re-evaluates on DPI/display changes. Core tests cover common and constrained work areas; mixed-DPI visual placement remains a manual Windows check.
- Phase 3 adds semantic runtime dictionaries for Midnight (default), Aurora, Sunset, Mono, Light and WindowsAccent. The mark stays consistent while application surfaces/text/selection resolve through dynamic resource keys. Custom accents are six-digit RGB HEX, opacity is clamped to 60–100%, and Core computes WCAG relative luminance and contrast to choose an accent foreground. State schema 3 carries theme, accent, opacity, Reduced Motion and Pin Open preferences; older JSON receives defaults through property initializers and normalization.
- Theme application is event-driven and does not add a polling timer or external package. A short expand fade is the only added transition; it is disabled by Reduced Motion and the Windows client-area-animation preference. Pin Open is restored at startup. Popup, input-capture and drag-over states defer auto-collapse; file drag-over expands the island and a successful drop selects File Shelf.
- Compatibility note: Mono retains the previous monochrome surface treatment. The brand mark itself remains monochrome; theme accents are confined to interface resources.
- Verification boundary: source review and Core/Windows CI cover build and smoke checks. Theme rendering, accessibility, mixed-DPI, actual file drag/drop and popup behavior still require the manual Windows checklist before release.


## 2026-12-13 — Motion service and lifecycle decisions

- Phase 4 uses direct WPF Window width/height/left/top animation with a 280 ms expand / 220 ms collapse CubicEase. The island remains a real Window-sized hit-test surface throughout the morph, preserving pointer semantics and monitor anchoring. The alternative of keeping a maximum-size host Window and animating a clipped inner shell was not selected because the invisible portion of the host would remain a larger hit-test region unless a separate native window region were maintained. This trade-off requires interactive Windows QA for resize stutter on supported GPUs.
- A dedicated IslandMotionService owns window morph, page/card choreography, navigation indicator, status pill, music pulse and progress/seek easing. Content animations are cancelled before collapse; the morph itself is allowed to finish. All transient clocks are stopped on hide, fullscreen hide, suspend and shutdown. No decorative DispatcherTimer was added.
- Status-pill animation is only used while the expanded surface is visible; reminders received while collapsed update the compact text without starting a WPF animation. The music pulse is limited to actively playing media while the expanded Music page is visible. Reduced Motion and SystemParameters.ClientAreaAnimation both bypass animations.
- Native file/folder/confirmation dialogs use a modal-depth guard so hover collapse cannot hide the island behind a modal owner. The guard is released in finally and normal collapse resumes afterward.
- SystemEvents.PowerModeChanged now stops transient clocks on suspend and recalculates placement, reminders, Focus deadline and media snapshot after resume. The selected monitor is resolved again against current display topology.
- Verification boundary: source and CI validate compilation, Core tests, process smoke and packaging. Actual window resize smoothness, hit-testing during morph, dialog/modal behavior, PowerModeChanged delivery, visual reduced-motion behavior and GPU-specific performance still require the manual Windows checklist.


## 2026-12-13 — Startup visibility audit and 0.11.0 release defaults

- The original owner-reported startup failure was not reproduced on the author's physical machine, so a single machine-specific root cause cannot be asserted. Source review did find a concrete legacy-settings regression risk: schema-1 settings could carry the old implicit HideInFullscreen=true value. StateStore now migrates schema versions below 2 to HideInFullscreen=false, preserving visibility on first upgrade unless fullscreen hiding is explicitly enabled.
- Normal interactive launch now re-shows and repositions the window after WPF ContentRendered via ShowFromActivation. The --startup path intentionally remains hidden and does not steal focus. Optional-service failures are logged/isolated and the tray is initialized before optional startup work.
- Verification path: the Windows Actions workflow asserts a visible window appears within 15 seconds, remains visible through a second launch and activates the existing single instance. This is process/window-visibility smoke testing, not proof of rendered pixels, tray usability or behavior on the owner's specific device.
- Version 0.11.0 is now the default for the WPF project, visible version label, AppVersion fallback, manual build script and Inno Setup fallback so locally built artifacts do not silently retain 0.10.2 metadata.


## 2026-12-13 — Theme preference serialization and Settings simplification

- Added a pure Core ThemePreferences record with the same three field names as IslandState: ThemeName, AccentHex and SurfaceOpacityPercent. StateStore delegates normalization to this model.
- The persisted JSON shape remains flat/top-level; no nested ThemePreferences node was added. Legacy files missing these fields receive Midnight, an empty accent and 88% opacity from property initializers before normalization.
- Core tests cover legacy JSON defaults, top-level JSON serialization/deserialization, invalid theme/HEX fallback and 60–100% opacity clamping.
- The Settings page keeps common controls visible and moves monitor selection plus WinGlass to a collapsed “Nâng cao” expander. File Shelf's file picker is the primary action; folder selection remains secondary. Existing control names and event handlers remain unchanged.


## 2026-12-13 — Responsive sizing fallback

- IslandSizingPolicy already calculates compact/expanded sizes from monitor work-area DIPs, returns one UiScale for Small/Medium/Large and clamps visible bounds to 90% of the work area. MainWindow converts the selected monitor's physical WinForms rectangle to WPF DIPs and applies the scale through the shell root LayoutTransform.
- Fixed the monitor/DPI failure fallback so it also parses and applies the saved UiSize rather than silently resetting the root scale to Medium. The fallback uses WPF primary-screen DIPs and recenters the scaled window.
- Core tests cover 1366×728 laptop, 1920×1040 Full HD, 3840×2100 4K, user scale and 90% constraints. Physical DPI transitions, monitor unplug/replug and actual page clipping remain manual Windows QA.


## 2026-12-13 — Water and Settings visual density

- Water keeps quick intake amounts, the user's bottle as the primary add action, Undo and seven-day summary in the main view. Goal, bottle-size and reminder schedule controls remain in the same page and retain their control names/handlers, but are grouped under a collapsed "Mục tiêu & lịch nhắc" Expander to reduce simultaneous controls.
- Settings keeps startup, fullscreen, size, theme, accent, surface opacity, Reduced Motion and Pin Open visible. Monitor, WinGlass, open-data-folder and application Quit remain available under "Nâng cao". The tray continues to provide its independent Quit command.
