# Nexa Island architecture (interim)

## Current dependency direction

```text
NexaIsland (WPF / Windows)
  ├── Services (WinRT media, Win32 interop, storage, LRCLIB)
  ├── Models (persisted application state)
  └── references NexaIsland.Core

NexaIsland.Core (.NET 10)
  └── pure application logic; no WPF or Windows references

NexaIsland.Core.Tests
  └── tests NexaIsland.Core on Windows and Linux
```

`NexaIsland.Core` contains the LRC parser and lyric-line model, UTC-based Focus session clock/state and bounded completed-session statistics, quick task-entry parser, recurring-task scheduler, Task/Water domain models/services, responsive IslandSizingPolicy, and JSON-compatible ThemePreferences/color contrast logic. The WPF project retains view composition and Windows integrations; StateStore remains the JSON file boundary while Core owns Task/Water normalization, collection rules, responsive sizing calculations and theme preference normalization. The existing MainWindow.xaml.cs remains the primary composition/UI class; a full View/ViewModel/module split is not yet complete.

## Responsive shell sizing

IslandSizingPolicy calculates compact/expanded sizes in DIPs from the selected monitor work area. MainWindow.CalculateWindowTarget converts WinForms physical-pixel bounds to DIPs with the target monitor DPI, applies the Small/Medium/Large UiScale to the shell root, clamps the visible window inside the work area and re-resolves the selected monitor on display changes. The Core policy keeps rendered bounds within 90% of the work area; tests cover laptop, Full HD, 4K, user scales and constrained work areas. Actual mixed-DPI, unplug/replug and clipping behavior still require Windows desktop QA.

## Theme and motion

ThemePreferences keeps existing flat settings JSON field names (ThemeName, AccentHex, SurfaceOpacityPercent) and provides pure Core defaults/normalization. ThemeService swaps dynamic resource dictionaries at runtime. IslandMotionService owns short WPF morph/page/card/navigation/status/progress transitions; the main window stops content animation clocks on collapse and transient clocks on hide/suspend/shutdown. Neither theme changes nor decorative motion introduce a polling timer.

## Persistence

The current release continues to read `%LOCALAPPDATA%\NexaIsland\settings.json` for backward compatibility. `StateStore` normalizes null/invalid collections and basic numeric ranges, writes a flushed temp file, atomically replaces the old file, and retains `settings.json.bak`. Files without `SchemaVersion` are treated as schema 0 and migrated to schema 1 without renaming the existing user data file. Focus history and planned session duration are additive JSON properties; the existing schema marker and settings path stay unchanged.

## Platform boundary

Windows-only services remain in `NexaIsland/Services`. `WinInterop` wraps the current P/Invoke calls and falls back safely when an API is unavailable. The application targets `net10.0-windows10.0.19041.0`, `win-x64`, self-contained and single-file. Trimming and invariant globalization remain disabled.

## Build and validation

- Linux CI: `dotnet test` for `NexaIsland.Core.Tests`.
- Windows CI: publish WPF as self-contained single-file, start the EXE in hidden startup mode for a brief process-liveness smoke test, create portable ZIP and checksums, and compile the Inno Setup installer.
- Manual desktop QA is still necessary for input/focus behavior, actual DPI transitions, monitor changes, media sessions, shutdown, volume integration and visual quality.
