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

- [ ] Verify Nexa's vertical left icon rail at 100%, 150% and 200% DPI; all eight page tooltips are accessible and mouse-wheel / Alt+Left/Right navigation works without intercepting scrolling in page content.
- [ ] Verify warm smoked-glass palette, champagne/sage accents and fine glass edge on Windows 10 fallback and Windows 11 Acrylic/Mica; ensure text contrast stays readable over light and dark wallpapers.
- [ ] Play media with album art and without album art; confirm the cover appears in the compact notch and expanded Music page, updates on track changes, and falls back cleanly on oversized/invalid art.
- [ ] Search YouTube videos; confirm each selection is checked through videos.list for status.madeForKids and status.embeddable before embedding. Made for Kids or unknown-status videos must open externally, not embed.
- [ ] Start an eligible YouTube embed, then minimize, hide or switch away from the Music Center; verify playback stops and does not continue in the background. Confirm the topmost notch never overlays the player.
- [ ] Verify artwork retrieval does not add recurring polling or cause UI stutter when playback timeline events arrive.

- [ ] Hover-intent, collapse delay and popup interactions.
- [ ] DPI 100%, 150% and 200%.
- [ ] One monitor and two monitors with different DPI; select each target monitor in Settings, disconnect/reconnect a display, and verify fallback/reselection.
- [ ] Fullscreen game/video hides island; desktop, Explorer and taskbar do not count as fullscreen.
- [ ] Verify the island does not unexpectedly steal focus from the active application.
- [ ] Check the monochrome smoked-black / white palette on Windows 10 and Windows 11; confirm there are no legacy blue/purple/terracotta surfaces.
- [ ] Navigate every page using Tab, Shift+Tab and Enter; confirm active navigation is visible and the keyboard-focus outline never disappears.
- [ ] Test hover, pressed and disabled controls; verify labels remain legible and focus order follows the visual navigation order.
- [ ] Check the monochrome mark, ICO and vector icons at 100%, 150% and 200% display scaling; no blur, clipping or text overlap. Verify Acrylic/Mica transparency on Windows 11 and the readable fallback on Windows 10.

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


## Motion, adaptive color and background startup

- [ ] Hover the compact notch and verify the 520×66 to 960×520 morph is smooth, stays horizontally centered on the selected monitor, and reverses cleanly when the pointer leaves during expansion.
- [ ] Rapidly switch between Music, Lyrics, Focus, Water, Tasks, Shelf, System and Settings; confirm only the selected page remains visible after each fade/slide transition.
- [ ] Play tracks with distinctly different album artwork; verify the accent, selected navigation state, glass edge and media progress tint change smoothly and remain readable.
- [ ] Stop playback or use a source without artwork; verify the default warm champagne accent returns.
- [ ] Turn off Windows animation effects and verify Nexa switches to immediate transitions without leaving pages transparent or hidden.
- [ ] Enable “Khởi động cùng Windows”, sign out/in or restart, and verify Nexa starts hidden in the notification area without taking focus; open it from the tray and verify single-instance behavior.
- [ ] Disable “Khởi động cùng Windows”, restart, and verify Nexa no longer auto-starts.
