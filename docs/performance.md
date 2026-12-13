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

- Island motion uses short event-triggered WPF animations only: window morph (280/220 ms), page/card entrance (up to 200 ms), nav indicator (160 ms), status pill (145/110 ms) and progress/seek easing (220 ms). No extra dispatcher timer is created for animation.
- Music pulse is permitted only while media is actively playing on the visible expanded Music page. Page/card/nav/progress/status clocks are stopped on collapse, hide, fullscreen auto-hide, suspend and shutdown. Reduced Motion and the Windows Animation effects preference bypass all movement. Status notifications shown while collapsed update text instantly.
- SystemEvents.PowerModeChanged stops transient animation on suspend and refreshes window placement, reminder scheduling, Focus deadline and media metadata on resume. Verify wake behavior against actual Windows sleep/resume and disconnected/reconnected audio devices.
- Native file/folder/confirmation dialogs use a modal-depth collapse guard; the hover-collapse timer may retry only while a modal dialog, popup, pointer capture or file drag is actively preventing collapse.
