# Manual Windows QA checklist

Run this checklist on Windows 10 build 19041+ and Windows 11. Record OS build, display scaling, monitor arrangement and app version with each report.

## Startup and lifetime

- [ ] On a fresh profile, double-click the EXE without arguments; verify the compact island visibly appears at the top of the selected monitor within 15 seconds.
- [ ] Launch the EXE twice; verify there is one island and one tray icon and the second launch activates the first window.
- [ ] Confirm fullscreen auto-hide is off by default; enable it explicitly and verify only real fullscreen apps hide the island, while desktop, Explorer and taskbar never do.
- [ ] Verify the new Nexa island/sun ICO appears correctly in the executable, taskbar, installer wizard and system tray at common icon sizes.
- [ ] Launch with `--startup`; verify it starts hidden and does not steal focus.
- [ ] Use tray menu to show the existing instance.
- [ ] Close with the title-bar hide button; verify the process remains in the tray.
- [ ] Choose Exit from tray; verify the process exits and tray icon disappears.
- [ ] Sign out/shut down with the app running; verify the OS session is not blocked and settings persist.

## Window and display

- [ ] Hover-intent, collapse delay and popup interactions.
- [ ] DPI 100%, 150% and 200%.
- [ ] One monitor and two monitors with different DPI; select each target monitor in Settings, disconnect/reconnect a display, and verify fallback/reselection.
- [ ] Fullscreen game/video hides island; desktop, Explorer and taskbar do not count as fullscreen.
- [ ] Verify the island does not unexpectedly steal focus from the active application.
- [ ] Check Midnight, Aurora, Sunset, Mono, Light and Windows accent on Windows 10 and Windows 11; confirm theme consistency, readable fallback materials and no accidental mixed palettes.
- [ ] Navigate every page using Tab, Shift+Tab and Enter; confirm active navigation is visible and the keyboard-focus outline never disappears.
- [ ] Test hover, pressed and disabled controls; verify labels remain legible and focus order follows the visual navigation order.
- [ ] Check the theme-aware mark, ICO and vector icons at 100%, 150% and 200% display scaling; no blur, clipping or text overlap. Verify Acrylic/Mica transparency on Windows 11 and the readable fallback on Windows 10.

## Media and lyrics

- [ ] Test Spotify, YouTube in Edge/Chrome and another Windows Media Session source.
- [ ] Verify title/artist, play/pause, previous/next, seek and playback position.
- [ ] With the expanded Music page active, verify Space and Media Play/Pause, Media Previous/Next, and Ctrl+Left/Right seek by five seconds with start/end clamping.
- [ ] Focus a text input on another page or enter a text-editing control; verify the media shortcuts do not consume Space or Ctrl+Arrow while typing.
- [ ] Change track during lyric lookup; verify an old request cannot populate the new track.
- [ ] Test a track with synced lyrics, no lyrics (404), plain lyrics only, network offline and timeout.
- [ ] Verify plain lyrics display readable text and stanza spacing without starting timed line highlighting.
- [ ] Verify metadata suffixes such as (Official Video), [Official Audio], [Lyrics] and [4K] are removed from the lookup query while Live/Remastered versions are preserved.
- [ ] Change tracks during direct lookup and 404 search fallback; stale lyrics must not populate the new track.
- [ ] Verify LRC fractional timestamps and offset are aligned.

## Focus, water and tasks

- [ ] Start, pause, resume, reset and complete Focus/Break cycles.
- [ ] Complete Focus sessions before and after local midnight; verify the seven-day bars use local calendar dates and include empty days.
- [ ] Close/reopen after a completed session; verify it is counted once, lifetime count remains intact, and only new 0.9.0+ completions appear in daily history.
- [ ] Verify history is pruned beyond 365 days and bounded to 1,000 records without affecting the active Focus session.
- [ ] Close/reopen during Focus and Break; verify UTC deadline recovery, remaining time, completed-session count and whole-break expiry.
- [ ] Collapse or tray-hide during Focus; verify the one-second UI countdown stops but completion/phase notifications still fire.
- [ ] Add water; use Undo and verify only the latest entry is removed; check daily total, goal, reminder window and suppression after goal.
- [ ] Verify the seven-day summary rolls over at local midnight; compare totals at local midnight and across a date change.
- [ ] Confirm water history includes zero-intake days and excludes entries older than the 365-day retention window.
- [ ] Verify reminder behavior across midnight and overnight reminder windows.
- [ ] Add/edit tasks, filter All/Open/Done, complete/delete; verify overdue reminders are grouped.
- [ ] Verify task reminders mark each overdue task once and skip completed/already-reminded tasks.
- [ ] Confirm old settings.json Task and WaterEntries records load after the Core model move without losing IDs, dates, amounts or reminder flags.
- [ ] Create daily, weekly and monthly recurring tasks with a due date/time; verify the selected recurrence is retained when editing.
- [ ] Complete a recurring task; verify the completed occurrence remains in Done and exactly one next future occurrence is created with the same due time.
- [ ] Test monthly recurrence anchored on day 29/30/31 across February and verify the original anchor returns in later months.
- [ ] Quick-add with `#today`, `#tomorrow`, `#yyyy-MM-dd` and `@HH:mm`; verify invalid tokens remain in the title.

## File Shelf and system

- [ ] Add files and folders, remove, open and drag files out of File Shelf; verify only Copy is offered.
- [ ] Pin a disconnected UNC path and open it; verify the UI remains responsive while background path resolution fails.
- [ ] Remove or move a pinned file; verify missing-file behavior.
- [ ] Open `.exe`, `.bat`, `.ps1` and `.lnk`; verify confirmation is shown.
- [ ] Test network paths/UNC with a disconnected host.
- [ ] Verify pin/network/Caps Lock/keyboard info and quick Settings links.
- [ ] Compare the Nexa output slider with Windows Quick Settings and Sound Settings; changes made in Windows should appear on the next System-page refresh.
- [ ] Verify the Nexa slider changes the default output volume, step buttons adjust by 5%, and mute toggles the endpoint mute state.
- [ ] Change the default output device, disconnect/reconnect a USB or Bluetooth output, and verify Nexa follows the new default or clearly disables controls when no render endpoint is available.
- [ ] Leave the System page collapsed/hidden for several minutes; verify audio endpoint reads do not continue polling in the background.
- [ ] Verify Acrylic, Mica and Off on Windows 11 22H2+, check the status text, and confirm the dark fallback remains readable when the native backdrop is unavailable or transparency is disabled.
- [ ] Verify the WinGlass fallback on Windows 10; confirm changing mode does not introduce animation or recurring CPU activity.

## Build artifacts and checksums

- [ ] In a successful Actions run, confirm portable and installer are separate artifacts; each contains only one package choice plus its SHA256 manifest.
- [ ] Download only the portable artifact, extract it, verify its checksum, and open README.md offline to confirm the bundled logo SVG renders.
- [ ] Download only the installer artifact, verify its checksum, install per-user, launch, upgrade and uninstall.
- [ ] For a tag release, confirm the release includes the standalone EXE, portable ZIP, installer and combined checksum manifest. Verify the EXE checksum matches the binary extracted from the portable ZIP.

## Storage and installer

- [ ] Confirm settings survive restart and the original 0.1.0 JSON is retained/migrated.
- [ ] Corrupt `settings.json`; verify `.bak` recovery and corrupt file preservation.
- [ ] Simulate read-only/full disk; verify the app logs a useful error and does not claim data was saved.
- [ ] Install per-user without admin; run; uninstall while keeping data.
- [ ] Repeat uninstall and choose to delete user data.
- [ ] Validate SHA256 values against downloaded EXE, ZIP and installer.

## Performance and accessibility

- [ ] Run `tools/Measure-NexaIsland.ps1` for five minutes in compact idle, expanded idle, playing lyrics, Focus visible and Focus hidden profiles; retain CSV.
- [ ] Compare average/p50/p95 total-machine CPU, peak private bytes and working-set range with the same machine/build conditions.
- [ ] Leave app idle for 10 minutes; record CPU and working set.
- [ ] Check for orphaned processes, timer leaks and tray ghost icons after exit.
- [ ] Tab order, Narrator labels, contrast and high-DPI text sizing.

## Known limitations to expect in this development build

- Mixed-DPI multi-monitor positioning, native WinGlass rendering and actual install/upgrade/uninstall need interactive Windows verification.
- Full bilingual/theme settings, graphical Focus/Water statistics, actual Core Audio endpoint volume, File Shelf shell icons/cancellable UNC resolution and Windows toast notifications remain incomplete.


## 0.7.0 — Water reminder settings

- [ ] Save a personal-bottle amount at 50 ml and 2,000 ml; reject values outside the range and verify the quick-add button uses the saved amount.
- [ ] Verify 30, 45, 60, 90 and 120-minute reminder intervals are saved and restored after restarting the app.
- [ ] Set a same-day window (08:00–22:00): reminders must not appear before opening or after closing.
- [ ] Set an overnight window (20:00–06:00): reminders may appear on both sides of midnight but not during daytime.
- [ ] Reach the daily water goal: reminders stop until the next local day; a new day allows the schedule to resume.
- [ ] Confirm the UI remains responsive while reminder scheduling changes and no periodic polling is introduced.


## Security and download verification

- [ ] Confirm settings files larger than 2 MiB or JSON deeper than 24 levels are rejected safely; confirm a valid `.bak` still recovers.
- [ ] Verify oversized LRCLIB responses (over 2 MiB), oversized lyric strings (over 256 KiB), and very large candidate arrays are rejected/bounded without hanging the UI.
- [ ] Verify every executable/script/shortcut extension in File Shelf prompts before launch, including `.ps1`, `.hta`, `.url`, `.reg`, `.lnk`, `.msi`, `.scr` and `.com`.
- [ ] Check NuGet restore for NU1901–NU1904, run CodeQL C# analysis and dependency review.
- [ ] Verify workflow action references are immutable SHAs and PR workflows receive no signing certificate secrets.
- [ ] On a tagged GitHub Release, run `gh attestation verify <asset> -R legendarynetworksupport/NexaIsland` and compare each file hash with `SHA256SUMS.txt`.
- [ ] When a trusted publisher certificate is configured, verify EXE and installer with `Get-AuthenticodeSignature` (Status `Valid`) and SignTool; check SHA-256 and timestamp. When no certificate exists, document the artifact as unsigned.
- [ ] Scan release EXE, ZIP and installer with Microsoft Defender and a reputable multi-engine service before requesting a Google Safe Browsing review. Do not ask users to disable Safe Browsing or SmartScreen.


## 0.11.0 startup recovery and tray

- [ ] Start with an unavailable/read-only LocalAppData folder; verify the island still renders and a Vietnamese warning points to the log.
- [ ] Simulate an optional media or audio initialization failure; verify the app remains open and other pages remain usable.
- [ ] Verify the tray icon appears before optional media initialization and remains available while the process is alive.
- [ ] Use tray actions: Mở Nexa Island, Ẩn xuống khay, Cài đặt, Mở thư mục nhật ký and Thoát.
- [ ] Temporarily remove or rename the embedded ICO in a test build; verify the Windows application icon is used as a fallback.


## 0.11.0 sizing and target monitor

- [ ] Verify Small / Medium / Large settings persist after restart and scale the complete surface consistently.
- [ ] Test 1366×768, 1920×1080 and 3840×2160 work areas at 100%, 125%, 150% and 200% display scaling.
- [ ] Select a secondary monitor positioned left/right/above the primary; verify the island is top-centered and clamped inside its working area.
- [ ] Disconnect the selected monitor; verify fallback to the primary monitor without off-screen placement.

## 0.11.0 theme and typography

- [ ] Switch live between Midnight, Aurora, Sunset, Mono and Light; verify shell, navigation, generated task cards, File Shelf and lyric highlighting all update without restarting.
- [ ] Select Windows accent; verify it follows the Windows app light/dark preference and accent, or safely falls back to Midnight when registry data is unavailable.
- [ ] Turn Windows High Contrast on while each Nexa theme is selected; verify Windows system window/text/control/highlight colors take priority and ignore custom accent/opacity while preserving the saved preferences. Turn High Contrast off and verify the selected Nexa theme and custom appearance return.
- [ ] Enter valid accent hex values with and without `#`; verify invalid values are rejected and never persisted.
- [ ] Adjust surface opacity from 60% to 100%; verify surfaces remain readable and the value survives restart.
- [ ] Check normal, hover, pressed, selected, disabled and focus states in all six themes; confirm body text ≥4.5:1 and large text/essential icons ≥3:1.
- [ ] Verify body controls remain at least 13 px, metadata at least 12 px, page titles 19 px and primary actions have at least 40 px height.
- [ ] Verify a legacy schema 4 settings file migrates to schema 5 with Midnight, 88% opacity, no accent override, motion enabled and pin disabled without losing existing settings.


## 0.11.0 motion, reduced motion and drag intent

- [ ] Expand and collapse repeatedly; verify smooth top-center morph, rounded corners, no clipping and no window-position drift. Confirm expand is about 280 ms and collapse about 200 ms.
- [ ] Switch each page; verify brief fade/translate, and the first cards appear with a restrained stagger.
- [ ] Play music on the visible Music page; verify the brand mark pulse appears only while playback is active and stops on pause, page switch, collapse or hide.
- [ ] Enable Nexa's “Giảm hiệu ứng chuyển động”; verify morph, page, status and button scale transitions stop immediately and the UI remains visible.
- [ ] Turn off Windows Settings > Accessibility > Visual effects > Animation effects; verify the same instant behavior even when Nexa's own toggle is off.
- [ ] Enable “Ghim”; leave the window and verify it stays expanded, restart Nexa and verify the saved pin preference is honored. Disable pin and verify normal hover-collapse returns.
- [ ] Open a ComboBox dropdown and a modal file picker/confirmation; move the pointer outside the island and verify it does not collapse under the popup/dialog.
- [ ] Drag one or more files from Explorer onto the compact pill; verify it expands, switches to File Shelf, accepts the drop, and does not collapse before drop/leave.
- [ ] Hide to tray or trigger fullscreen auto-hide during an animation; verify all transient animations stop and resume cleanly when shown again.
