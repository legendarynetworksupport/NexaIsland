# Nexa Island

<p align="center"><img src="NexaIsland/Assets/nexa-logo.svg" alt="Nexa Island" width="420" /></p>

Nexa Island is a lightweight floating desktop companion for Windows 10 (build 19041+) and Windows 11, built with WPF and .NET 10. Its identity, source and visual assets are developed specifically for Nexa. This source package is the **0.10.2 development increment**, not a certified 1.0 release. Manual QA on real Windows devices is still required.

## Get a build

After pushing this repository to GitHub:

1. Open **Actions** and select **Build Nexa Island (Windows x64)**.
2. Run the workflow manually or push to `main`/`master`.
3. Wait for both Core tests and the Windows build to pass.
4. Download **one** artifact:
   - `NexaIsland-portable-win-x64`: portable ZIP and SHA256.
   - `NexaIsland-installer-win-x64`: per-user setup installer and SHA256.
5. Choose one package; you do not need to download both.

The Actions artifacts omit the extra standalone EXE because that same binary is already inside the portable ZIP and installer. When a `vX.Y.Z` tag points to a commit reachable from `main`, the release job validates the packages, publishes the EXE, portable ZIP, installer and combined `SHA256SUMS.txt`, and creates GitHub build-provenance attestations for release assets. The `v1.0.0` tag is additionally blocked until an owner-approved `LICENSE` exists, `LICENSE.TODO` is removed, and the rights/Windows QA checklists are fully completed. See `docs/RIGHTS-AND-RELEASE-CHECKLIST.md`.

**Code signing:** no private key or certificate is committed to the repository. The workflow supports optional Authenticode signing with SHA-256 and an RFC 3161 timestamp when the repository owner configures the protected Actions secrets `WINDOWS_SIGNING_CERT_BASE64` and `WINDOWS_SIGNING_CERT_PASSWORD`. Without a trusted publisher certificate, downloads remain unsigned and Windows SmartScreen or Chrome may still show a reputation/download warning. A signature verifies the publisher and detects changes; it does not guarantee that Safe Browsing will remove every warning.

### Verify downloads

For a GitHub Release asset, install GitHub CLI and verify the hash, Authenticode signature and build provenance:

```powershell
Get-FileHash .\NexaIsland.exe -Algorithm SHA256
Get-AuthenticodeSignature .\NexaIsland.exe | Format-List Status,SignerCertificate
gh attestation verify .\NexaIsland.exe -R legendarynetworksupport/NexaIsland
```

Compare SHA-256 with the corresponding entry in `SHA256SUMS.txt`. Check the installer in the same way. `NotSigned` means Authenticode is absent, not that the file has been confirmed clean. Attestations apply to release assets from the tag workflow, not every Actions/PR artifact. See [Chrome's download warning types](https://support.google.com/chrome/answer/6261569?hl=en); do not disable Safe Browsing to run a blocked file.

## Current features

- Original floating notch with hover-intent expansion and last-page retention.
- Expanded workspace with Nexa's own vertical icon rail, tooltips, mouse-wheel and Alt+Arrow page navigation.
- Cover-led Now Playing view; bounded Windows media artwork is decoded in memory and softly informs the media accent.
- New monochrome island mark and wordmark, multi-resolution Windows ICO, vector navigation glyphs and a warm smoked-glass interface with restrained champagne and sage accents.
- Refreshed WPF design tokens, translucent dark surfaces, fine white glass borders, Segoe UI typography, clearer navigation hierarchy and visible focus/pressed/disabled states.
- Single-instance startup and activation of the existing window.
- Fullscreen detection using Windows notification state and a monitor-coverage fallback, with a unit-tested Core policy.
- Optional Windows startup using `--startup`, hiding before media initialization without intentionally stealing focus.
- Event-driven Windows Media Session integration, estimated playback position and a progress timer active only while the Music page is open.
- Consistent vector navigation icons with selected-page, hover, pressed, disabled and visible keyboard-focus states.
- LRCLIB lookup with 404 handling, search fallback and an LRC parser supporting offsets and multiple timestamps.
- Focus/Pomodoro stores UTC deadlines, supports pause/resume and restores after restart; its one-second display timer runs only while the Focus page is visible.
- Water tracking includes undo for the latest entry and a rolling seven-day summary.
- Tasks support status filters, editing and quick tokens `#today`, `#tomorrow`, `#yyyy-MM-dd` and `@HH:mm`.
- File Shelf pins files and folders; existence checks and shell launches run off the WPF dispatcher to avoid freezes on slow UNC paths.
- Settings can select the target monitor; positioning queries the target monitor's DPI.
- The System page controls the default Windows render endpoint through Core Audio: slider, 5% step buttons and mute toggle.
- Media refresh bursts are coalesced; position-only timeline updates do not trigger redundant UI events; the lyrics cache is capped at 64 entries.
- Local JSON persistence with atomic replacement and `.bak` recovery.
- Rotating logs under `%LOCALAPPDATA%\NexaIsland\logs`.
- WinGlass selector for Acrylic, Mica or Off. Native DWM system backdrops are requested on Windows 11 build 22621+; unsupported systems use a translucent WPF fallback.
- CI runs Core tests, Windows self-contained publish, format verification, startup/single-instance smoke test and Inno Setup; it uploads separate portable and installer artifacts so each download contains only one distribution choice. These checks do not replace interactive Windows QA, CPU/RAM measurements or DWM rendering verification; see the Actions tab and `docs/manual-test-checklist.md`.

## Brand and UI system

See `NexaIsland/Assets/nexa-logo.svg`, `NexaIsland/Assets/nexa-mark.svg`, `docs/brand-guidelines.md` and `design-system/nexaisland/MASTER.md` for the current visual identity and WPF design tokens.

## Intellectual property and third-party notices

Before v1.0.0, complete `docs/RIGHTS-AND-RELEASE-CHECKLIST.md` and replace the draft `THIRD-PARTY-NOTICES.md` with a verified dependency/license bundle. The repository owner has not yet approved a source license; public visibility does not grant reuse or redistribution rights.

## Build locally

Requirements per the supplied specification: Windows 10 build 19041+, .NET 10 SDK and Inno Setup 6 (only if building the installer manually). **Runtime lifecycle:** .NET 8 reached end of support on November 10, 2026. The app now targets .NET 10 LTS, supported through November 14, 2028. Keep .NET 10 servicing updates current during that period. [Official Microsoft support policy](https://dotnet.microsoft.com/en-us/platform/support/policy).

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\NexaIsland\build-windows.ps1
```

Output: `NexaIsland/publish/NexaIsland.exe`.

Run Core tests:

```bash
dotnet test tests/NexaIsland.Core.Tests/NexaIsland.Core.Tests.csproj --configuration Release
```

## Spotify integration in public builds

Spotify desktop/browser playback remains available through Windows Media Session when exposed by the player. Direct Spotify Web API/OAuth is excluded from default public builds until the project receives Spotify Business access approval. No Client Secret is embedded. See `docs/MUSIC-INTEGRATIONS.md`.

## Privacy

Settings, tasks, water logs and File Shelf paths are stored locally in `%LOCALAPPDATA%\NexaIsland`. File Shelf stores paths only and does not upload or copy original files. When the user requests lyrics, track title, artist, album and (when available) duration are sent over HTTPS to `lrclib.net`. There are no accounts, ads or telemetry.

## Known limitations

This is not a completed 1.0 release. The GitHub Windows runner can build and package the executable, but it is not an interactive desktop QA session. Remaining work includes module/ViewModel separation, separate settings/data files and migrations, complete bilingual/theme settings UI, shell icons and cancellable UNC resolution for File Shelf, Windows toast/quiet hours, recurrence and Focus/Water statistics, coverage, code signing and hands-on Windows 10/11 install/upgrade/uninstall and mixed-DPI QA. CPU/RAM baselines also need to be recorded on real devices with `tools/Measure-NexaIsland.ps1`. See `docs/UPGRADE-STATUS.md`, `docs/DECISIONS.md` and `docs/manual-test-checklist.md`.
