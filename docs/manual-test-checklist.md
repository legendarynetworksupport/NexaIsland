# Manual Windows QA checklist

Run this checklist on Windows 10 build 19041+ and Windows 11. Record OS build, display scaling, monitor arrangement and app version with each report.

## Startup and lifetime

- [ ] Launch the EXE twice; verify there is one island and one tray icon.
- [ ] Launch with `--startup`; verify it starts hidden and does not steal focus.
- [ ] Use tray menu to show the existing instance.
- [ ] Close with the title-bar hide button; verify the process remains in the tray.
- [ ] Choose Exit from tray; verify the process exits and tray icon disappears.
- [ ] Sign out/shut down with the app running; verify the OS session is not blocked and settings persist.

## Window and display

- [ ] Hover-intent, collapse delay and popup interactions.
- [ ] DPI 100%, 150% and 200%.
- [ ] One monitor and two monitors with different DPI; disconnect/reconnect a display.
- [ ] Fullscreen game/video hides island; desktop, Explorer and taskbar do not count as fullscreen.
- [ ] Verify the island does not unexpectedly steal focus from the active application.

## Media and lyrics

- [ ] Test Spotify, YouTube in Edge/Chrome and another Windows Media Session source.
- [ ] Verify title/artist, play/pause, previous/next, seek and playback position.
- [ ] Change track during lyric lookup; verify an old request cannot populate the new track.
- [ ] Test a track with synced lyrics, no lyrics (404), plain lyrics only, network offline and timeout.
- [ ] Verify LRC fractional timestamps and offset are aligned.

## Focus, water and tasks

- [ ] Start, pause, resume, reset and complete Focus/Break cycles.
- [ ] Close/reopen during Focus (known limitation: session persistence is not yet implemented).
- [ ] Add water; check daily total, goal, reminder window and suppression after goal.
- [ ] Verify reminder behavior across midnight and overnight reminder windows.
- [ ] Add tasks with due times; complete/delete; verify overdue reminders are grouped.

## File Shelf and system

- [ ] Add, remove, open and drag files out of File Shelf; verify only Copy is offered.
- [ ] Remove or move a pinned file; verify missing-file behavior.
- [ ] Open `.exe`, `.bat`, `.ps1` and `.lnk`; verify confirmation is shown.
- [ ] Test network paths/UNC with a disconnected host.
- [ ] Verify pin/network/Caps Lock/keyboard info and quick Settings links.
- [ ] Verify volume commands and compare with Windows system volume.

## Storage and installer

- [ ] Confirm settings survive restart and the original 0.1.0 JSON is retained/migrated.
- [ ] Corrupt `settings.json`; verify `.bak` recovery and corrupt file preservation.
- [ ] Simulate read-only/full disk; verify the app logs a useful error and does not claim data was saved.
- [ ] Install per-user without admin; run; uninstall while keeping data.
- [ ] Repeat uninstall and choose to delete user data.
- [ ] Validate SHA256 values against downloaded EXE, ZIP and installer.

## Performance and accessibility

- [ ] Leave app idle for 10 minutes; record CPU and working set.
- [ ] Check for orphaned processes, timer leaks and tray ghost icons after exit.
- [ ] Tab order, Narrator labels, contrast and high-DPI text sizing.

## Known limitations to expect in this intermediate build

- Focus state is not yet persisted across application restarts.
- Full bilingual/theme settings, advanced multi-monitor placement, actual Core Audio volume slider and full File Shelf async shell icon support are not yet implemented.
