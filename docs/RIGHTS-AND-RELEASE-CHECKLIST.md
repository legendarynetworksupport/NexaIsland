# Rights, attribution and public-release checklist

This file is an engineering checklist, not legal advice or a guarantee that a release cannot receive a complaint or takedown notice. The project owner must confirm ownership, third-party permissions and the applicable law before distributing version 1.0.0.

## Nexa-authored identity and interface

- Product name used in this repository: **Nexa Island**. Before public launch, the owner should perform a trademark/name clearance search in the intended markets. A repository name or an unused-looking search result is not trademark clearance.
- Project artwork is maintained in `NexaIsland/Assets/nexa-logo.svg`, `NexaIsland/Assets/nexa-mark.svg` and `NexaIsland/Assets/nexa.ico`. The logo, mark and app icon are intended as Nexa-specific assets. Keep original editable sources and record the author/owner and creation date.
- The native WPF icon geometries and visual tokens are maintained in `NexaIsland/App.xaml`. UI layouts, copy, and the current warm smoked-glass/champagne/sage treatment are developed for Nexa.
- Do not import third-party product screenshots, artwork, source code, icon packs, proprietary fonts, marketing copy, animations, or sounds without checking the exact license and receiving permission where required.
- The notch/hover concept and media controls are broad product interaction ideas. Nexa's implementation uses its own name, artwork, component composition, palette, typography hierarchy and expanded-workspace navigation. Do not reproduce another product's exact screen, iconography, copy, or distinctive trade dress.
- Segoe UI is requested by name from Windows. The font files are not copied into this repository or installer.
- No endorsement or affiliation with another desktop utility, music platform, browser vendor or streaming service is implied.

## Music metadata and artwork

- Current track information and artwork come from Windows Media Session metadata or official provider APIs. Artwork is decoded in memory with a 4 MiB input limit and is not included in Nexa's distributable assets.
- Album covers, artist names, track names, thumbnails and recordings remain the property of their respective rights holders. Showing metadata to the current listener does not grant Nexa a license to redistribute it, use it in marketing, train on it, or include it in screenshots/installer artwork.
- Do not download, store permanently, re-host, remix, crop, recolor or redistribute provider artwork unless the provider's terms and the relevant rights holder expressly allow that use.
- Do not include music, lyric text, video clips, album art or YouTube thumbnails in release materials unless the project has the required rights. Use screenshots made from original Nexa UI with properly authorized test data.

## Spotify integration

- The default public binary excludes the direct Spotify Web API service source and hides its OAuth/API UI. Re-enable only after Spotify Business access approval through an explicitly authorized build using `-EnableSpotifyBusinessIntegration`.
- Spotify desktop/browser playback can still be controlled through Windows Media Session when supported.
- Use Spotify's official authorization and Web API only. No scraping, password collection, reverse engineering, stream ripping, audio recording, or download/offline feature.
- Do not embed a Spotify Client Secret in the desktop application. Keep OAuth tokens in Windows Credential Manager and request only the scopes needed.
- Use the Spotify name only as a plain-text compatibility/provider label. Do not use Spotify logos, wordmarks, distinctive green trade dress, or names in a way that implies sponsorship or endorsement unless permitted by Spotify's brand rules.
- Public access is a release blocker until the app is accepted for the correct Spotify access tier. Spotify's December 2026 developer guidance distinguishes Personal (owner plus up to five users) from Business (registered business, KYB verification and approval for a public product). Re-check the live dashboard and current terms before release.
- Official references: [Spotify Developer Terms](https://developer.spotify.com/terms), [Access tiers](https://developer.spotify.com/personal/documentation/web-api/concepts/access-tiers), and [Business access](https://developer.spotify.com/business).

## YouTube integration

- Use YouTube Data API v3 and the official embedded player only. Do not scrape YouTube/YouTube Music pages or use unofficial APIs.
- Before any embed, query `videos.list?part=id,status` and check `status.madeForKids` and `status.embeddable`. Only embed when the API explicitly reports `madeForKids=false` and `embeddable=true`; open in YouTube's own site if status is true, missing or unknown.
- Keep the official player visible and unobstructed, with controls, branding and ads intact. Do not add overlays over the player or its controls, hide/minimize/deactivate the player window while playback continues, play videos in the background, download videos, or separate audio/video.
- The Music Center stops and clears the player when its window becomes hidden, minimized, deactivated or closed. The main always-on-top notch is temporarily lowered while the Music Center is open so it cannot overlay the embedded player.
- Display YouTube-provided titles and thumbnails without altering their meaning or appearance. Do not use YouTube's logo/brand features in a way that suggests Nexa is endorsed by YouTube.
- YouTube API data and embedded playback requirements are documented in [Developer Policies](https://developers.google.com/youtube/terms/developer-policies), [Developer Policy Guide](https://developers.google.com/youtube/terms/developer-policies-guide), [Required Minimum Functionality](https://developers.google.com/youtube/terms/required-minimum-functionality), and [Branding Guidelines](https://developers.google.com/youtube/terms/branding-guidelines).

## Dependencies and notices

Before each release:
1. Generate a fresh software bill of materials (SBOM) for the exact release commit and inspect both direct and transitive packages.
2. Check the exact license expression and notices shipped in every NuGet package version, including `Microsoft.Web.WebView2`; do not infer a package license from another version.
3. Include all notices/license texts required for binary redistribution. Keep build-only/test dependencies distinguished from runtime dependencies.
4. Review the .NET self-contained runtime, WebView2 SDK/runtime deployment requirements, Inno Setup build tool, and any native dependencies.
5. Confirm the license terms and notice requirements for all release tooling and CI actions.
6. Re-run vulnerability and dependency checks on the exact tag commit.

The WebView2 SDK package currently referenced is `Microsoft.Web.WebView2 1.0.4370.26`. This record alone is not a substitute for inspecting the exact package's license metadata and redistribution notices at release time.

## Nexa source-code license and contributor rights

- `LICENSE.TODO` records that the project owner has not selected a source-code license.
- Do not add MIT, Apache-2.0, GPL or any other license without explicit approval from the rights holder.
- Before publishing 1.0.0, the owner must decide whether the source is proprietary or open source, identify the correct legal copyright holder, confirm rights to all contributions, and add the approved license/notice files.
- A public GitHub repository without a LICENSE file is not automatically open-source or licensed for reuse.

## Final release gate

- [ ] Owner confirms the rights holder and contribution provenance for all project code and assets.
- [ ] Owner chooses and approves the repository's source/binary license and required notices.
- [ ] Name/trademark clearance has been reviewed for target markets.
- [ ] Exact-release SBOM and completed dependency-license notices are attached; `THIRD-PARTY-NOTICES.md` has no PENDING markers.
- [ ] Third-party package license inventory and SBOM are attached to the release.
- [ ] Spotify access tier and use case are approved for the intended audience.
- [ ] YouTube API/player implementation has been checked against the current policies.
- [ ] Screenshots, website images, marketing material, videos and audio use only original or properly licensed content.
- [ ] Windows 10/11 visual, keyboard, DPI, installation and upgrade QA is complete.
