# Nexa Island

A lightweight Dynamic Island-style desktop companion for Windows 10 (build 19041+) and Windows 11, built with WPF and .NET 10. This source package is an **intermediate 0.4.0 platform upgrade**, not a certified 1.0 release. Manual QA on real Windows devices is still required.

## Get a build

After pushing this repository to GitHub:

1. Open **Actions** and select **Build Nexa Island (Windows x64)**.
2. Run the workflow manually or push to `main`/`master`.
3. Wait for both the Core test and Windows build jobs to pass.
4. Download the **NexaIsland-win-x64** artifact from the successful run.
5. Extract `NexaIsland-win-x64.zip` for portable use, or run `NexaIsland-Setup-*.exe` to install per-user.

Pushing a `vX.Y.Z` tag creates a GitHub Release containing the EXE, portable ZIP, installer and `SHA256SUMS.txt`. Code signing is not configured; Windows SmartScreen may warn about an unsigned executable.

## Current features

- Desktop pill with hover-intent expansion and last-page retention.
- Single-instance startup and activation of the existing window.
- Fullscreen detection using Windows notification state and a monitor-coverage fallback, with a unit-tested Core policy.
- Optional Windows startup using `--startup`, hiding before media initialization without intentionally stealing focus.
- Event-driven Windows Media Session integration, estimated playback position and a progress timer active only while the Music page is open.
- LRCLIB lookup with 404 handling, search fallback and an LRC parser supporting offsets and multiple timestamps.
- Basic Pomodoro, water tracking, due-task reminders, File Shelf and system information.
- Local JSON persistence with atomic replacement and `.bak` recovery.
- Rotating logs under `%LOCALAPPDATA%\NexaIsland\logs`.
- WinGlass selector for Acrylic, Mica or Off. Native DWM system backdrops are requested on Windows 11 build 22621+; unsupported systems use a translucent WPF fallback.
- GitHub Actions run [#8](https://github.com/legendarynetworksupport/NexaIsland/actions/runs/47497304374) passed all 28 Core tests, Windows self-contained publish, selected format checks, startup/single-instance smoke test, Inno Setup compilation, portable ZIP/checksum creation and artifact upload.

## Build locally

Requirements per the supplied specification: Windows 10 build 19041+, .NET 10 SDK and Inno Setup 6 (only if building the installer manually). **Lifecycle warning:** Microsoft ended .NET 10 support on November 10, 2026. This branch retains .NET 10 to honor the original specification, but a separate framework upgrade should be validated before a long-term production release.

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\NexaIsland\build-windows.ps1
```

Output: `NexaIsland/publish/NexaIsland.exe`.

Run Core tests:

```bash
dotnet test tests/NexaIsland.Core.Tests/NexaIsland.Core.Tests.csproj --configuration Release
```

## Privacy

Settings, tasks, water logs and File Shelf paths are stored locally in `%LOCALAPPDATA%\NexaIsland`. File Shelf stores paths only and does not upload or copy original files. When the user requests lyrics, track title, artist, album and (when available) duration are sent over HTTPS to `lrclib.net`. There are no accounts, ads or telemetry.

## Known limitations

This is not a completed 1.0 release. The GitHub Windows runner can build and package the executable, but it is not an interactive desktop QA session. Remaining work includes full module/ViewModel separation, restart-resilient Focus sessions, separate settings/data files and comprehensive migrations, complete bilingual/theme settings UI, real Core Audio volume, shell icons for File Shelf, Windows toast notifications, full multi-monitor selection, coverage reporting and hands-on QA on Windows 10/11. See `docs/UPGRADE-STATUS.md`, `docs/DECISIONS.md` and `docs/manual-test-checklist.md`.
