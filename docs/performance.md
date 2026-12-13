# Nexa Island performance verification

This guide defines a repeatable baseline. It does not claim that CPU or RAM targets have already been met.

## Measurement script

Run Nexa Island in the state you want to measure, open a separate PowerShell window, and run:

```powershell
.\tools\Measure-NexaIsland.ps1 -Seconds 300 -IntervalSeconds 1 -OutputPath .\performance-idle.csv
```

Repeat with the same computer, Windows power mode, app build, display topology and sampling duration for each profile:

1. Compact pill, no media session, tray visible for five minutes.
2. Expanded Music page, no active playback.
3. Playing media with Lyrics page visible.
4. Focus session active while the Focus page is visible.
5. Focus session active while collapsed.
6. Focus session active while tray-hidden.
7. System page visible with ordinary network activity.
8. Open a File Shelf entry hosted on a disconnected/slow UNC path and check UI responsiveness.

## Metrics

The script samples:
- CPU as a percentage of total machine logical-processor capacity, not one core.
- Working set and private bytes (MB).
- Handle and thread counts.

The summary reports average, p50 and p95 CPU plus peak memory. Keep each raw CSV; compare the same profiles across builds. Use Release builds. Do not compare a warm Debug build with a cold Release build.

## Runtime design constraints

- Media is event-driven. Bursts of Windows media events are coalesced rather than queued one by one.
- Timeline position is extrapolated from the last WinRT update. Position-only events do not force redundant WPF metadata/layout updates.
- Lyrics cache is bounded to 64 entries, with a 15-minute positive TTL and 2-minute empty-result TTL.
- Lyrics and System-page timers run only while the expanded window is visible on the matching page.
- Music progress updates run only while the expanded Music page is visible and playback is active.
- Focus uses an absolute UTC deadline. Its one-second countdown runs only while the Focus page is visible; while collapsed or hidden it wakes at the next Focus/Break deadline. Completed-session statistics are recomputed only on restore or completion, not on each countdown tick.
- Reminder scheduling is one-shot and based on the next due item.
- File Shelf existence checks and ShellExecute run away from the WPF dispatcher so disconnected network locations do not freeze the island.
- Fullscreen detection still polls while the feature is enabled because the app must detect when a foreground fullscreen application exits. It is suspended when the user manually hides Nexa to the tray.

## Release gate

Before tagging v1.0.0, collect idle and active measurements on at least one Windows 10 device and one Windows 11 device. Include the OS build, logical CPU count, RAM, display scaling, current app version, average/p50/p95 CPU, peak private bytes, peak working set, handle/thread counts and any perceived lag/input delay.

No "zero CPU", "zero lag" or fixed RAM guarantee should be made without repeatable measurements on supported hardware.


## 0.11.0 motion constraints

- Morph, page, status, button and card animations are event-driven Storyboards; they exist only during a user-visible transition. No polling timer was added for decoration.
- The brand-mark pulse is permitted only while media is playing and the expanded Music page is visible. It is stopped on pause, page change, collapse, hide and shutdown.
- Reduced motion is the OR of the in-app preference and the Windows `SystemParameters.ClientAreaAnimation` setting. When disabled, WPF transitions and transform scaling are applied instantly or skipped.
- Animated HWND resize and repeated native re-centering must be measured on Windows at 100%, 150% and 200% DPI. Keep the raw CSV from `tools/Measure-NexaIsland.ps1`; CI does not certify compositor smoothness or idle CPU.
