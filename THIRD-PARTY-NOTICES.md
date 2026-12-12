# Third-party dependency inventory — release draft

**Status: NOT COMPLETE. Do not attach this file as a final legal notice bundle until every package license and required text has been verified against the exact release commit.**

This inventory is based on the current project files. It is not an exhaustive SBOM and does not replace package-by-package license review.

## Runtime / application dependencies

| Component | Current reference | Use | Release action |
|---|---|---|---|
| Microsoft .NET 10 / WPF / Windows SDK APIs | `TargetFramework=net10.0-windows10.0.19041.0`; self-contained win-x64 publish | App runtime and native Windows UI | Inspect the actual .NET runtime pack and its third-party notices used by the exact publish; bundle required notices. |
| Microsoft.Web.WebView2 | NuGet `1.0.4370.26` | Official embedded YouTube player host | Inspect the exact downloaded `.nupkg` license expression and license file; include all notices required for binary redistribution. |
| Microsoft Edge WebView2 Runtime | Installed runtime on the user's Windows machine | Renders the official embedded player | Do not copy or repackage the runtime unless separately authorized; follow Microsoft's runtime distribution terms. |

## Development and test dependencies

| Component | Version in source | Use | Release action |
|---|---:|---|---|
| Microsoft.NET.Test.Sdk | 17.13.0 | Test runner, development only | Verify exact package license and keep it out of the runtime bundle. |
| xunit | 2.9.3 | Core unit tests, development only | Verify exact package license and keep it out of the runtime bundle. |
| xunit.runner.visualstudio | 3.1.5 | Test discovery/runner, development only | Verify exact package license and keep it out of the runtime bundle. |

## Build tooling

- Inno Setup 6 is used by CI to build the per-user installer. It is a build tool, not a runtime library embedded into NexaIsland. Verify the currently applicable Inno Setup license and any commercial-use conditions for the distribution workflow.
- GitHub Actions are build infrastructure. Their exact action references are pinned in the workflow; review their licenses and usage terms as part of the release compliance review.

## External services and names

- Spotify Web API/OAuth service source is excluded from the default public binary by the `EnableSpotifyBusinessIntegration=false` build property. If Business access is later approved and the feature is enabled, re-evaluate the Spotify platform terms and any additional distribution obligations for that exact release.

- Spotify Web API / Spotify desktop app: accessed only through official OAuth/API or Windows Media Session. Spotify retains ownership of its marks and content. Public Web API integration is gated on Business access approval.
- YouTube Data API / embedded player: accessed only through official APIs. YouTube retains ownership of its marks and audiovisual content. The player remains visible with YouTube controls, branding and ads.
- LRCLIB: external lyrics lookup. Lyrics remain subject to the rights of their respective authors and publishers.
- Browser names and service names are plain-text compatibility identifiers only; no endorsement or sponsorship is implied.

## Nexa project assets

- `NexaIsland/Assets/nexa-logo.svg`, `nexa-mark.svg`, and `nexa.ico` are the project's own identity assets, subject to confirmation of author/rights-holder provenance by the project owner.
- `NexaIsland/App.xaml` contains project-authored WPF vector geometry and design tokens.
- Segoe UI is requested from Windows and is not bundled as a font file.
- Media artwork is received from Windows Media Session/provider metadata, decoded in memory and not included in the installer or portable package.

## Required completion before v1.0.0

1. Generate an SBOM from the exact release commit including transitive runtime dependencies.
2. Inspect the exact license metadata and package license files in the restored NuGet cache for every runtime and development package.
3. Include required license texts and copyright notices for binary redistribution.
4. Verify the .NET single-file publish's runtime notices and the installer tool's license terms.
5. Replace this draft with a completed dependency/license manifest and remove every `PENDING` marker.
6. Have the project owner review and approve the completed notice bundle.

**This document intentionally does not guess license expressions.** The exact package version and package archive must be inspected rather than copying the license shown for a different version.
