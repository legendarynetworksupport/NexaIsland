# Technical decisions and validation record

## 2026-12-05 — Intermediate platform upgrade

### Scope delivered in this source package

- Added `NexaIsland.Core` for the LRC parser and a separate xUnit test project. Core remains platform-independent.
- Kept the existing WPF app and persisted settings schema compatible with the 0.1.0 JSON file; added `SchemaVersion` defaulting to 0 for older files and migrated it to 1.
- Retained the existing WPF/.NET 8/Windows x64/self-contained/single-file approach. `PublishTrimmed` and `InvariantGlobalization` are explicitly disabled in the build script.
- Added one process mutex plus an activation event; second launches signal the existing process. The activation listener starts after the first window is shown, so startup signals are retained by the auto-reset event. `--startup` hides before media initialization and does not intentionally activate the window.
- Added rotating logs (1 MiB × 3) and AppDomain, dispatcher and unobserved-task exception handlers. Dispatcher-fatal failures are logged and the app shuts down rather than continuing in an unknown UI state.
- Added Per-Monitor V2 DPI-awareness declarations and response to WM_DPICHANGED / display-settings events. Initial placement still uses the primary monitor work area and a queried DPI scale; full monitor selection/drag-position persistence remains open.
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

### Not verified in this environment

- No .NET SDK is installed in the authoring environment; `dotnet build` and `dotnet test` could not be run locally.
- No Windows desktop is available here; WPF startup, visual behavior, DPI changes, tray behavior and installer install/uninstall have not been manually tested.
- The GitHub Actions workflow has not run because no repository remote or GitHub credentials were supplied.
- A short process-liveness smoke test on `windows-latest` is not a substitute for testing WPF visual behavior or Windows shutdown/session-ending behavior on an interactive desktop.

## Framework lifecycle warning (checked 2026-12-05)

The supplied specification explicitly requires .NET 8, so this source still targets `net8.0-windows10.0.19041.0`. Microsoft ended .NET 8 support on 2026-11-10; it no longer receives security servicing or technical support. This is a deliberate compatibility choice to honor the supplied prompt, not a recommendation for a new long-lived release. Before calling the product production-ready, schedule and validate a separate retargeting effort to a currently supported LTS framework (Microsoft lists .NET 10 LTS through November 2028). Reference: https://dotnet.microsoft.com/en-us/platform/support/policy. Do not silently retarget this branch because the user-provided specification sets .NET 8 as an invariant.

## Remaining 1.0 decisions / work

The supplied upgrade specification's Phases 1–9 are not complete. Highest priority follow-up items include extracting Focus/Water/Tasks/storage logic into Core and tests; making Focus resumable across restarts; separating settings and user data; complete theme and vi/en resource localization; multi-monitor positioning; a full module/feature architecture; actual Core Audio volume endpoint support; asynchronous File Shelf icon/existence checks; complete notification routing; and desktop QA. Do not tag this intermediate source as `v1.0.0`.
