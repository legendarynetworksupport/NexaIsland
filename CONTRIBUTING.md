# Contributing

Thanks for helping improve Nexa Island.

## Development setup

- Windows 10 build 19041+ or Windows 11 for the WPF application.
- .NET 8 SDK.
- Inno Setup 6 if you need to build the installer locally.

## Workflow

1. Create a focused branch from `main`.
2. Read the relevant source and update `docs/DECISIONS.md` when changing architecture or dependencies.
3. Keep `NexaIsland.Core` free of WPF and Windows-only dependencies.
4. Add or update Core unit tests for logic that can be tested without the UI.
5. Run `dotnet test tests/NexaIsland.Core.Tests/NexaIsland.Core.Tests.csproj -c Release`.
6. On Windows, run `NexaIsland/build-windows.ps1` and the applicable checks in `docs/manual-test-checklist.md`.
7. Use Conventional Commit messages, for example `fix(storage): recover settings from backup`.

## Pull requests

Include the behavior changed, test results, Windows version/DPI if relevant, and remaining QA risks. Do not include personal data, secrets, crash dumps containing private data, or user files.
