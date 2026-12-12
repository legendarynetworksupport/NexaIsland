# Music integrations — implementation and release gates

This document records the first implementation slice for the public, hybrid Spotify + YouTube plan.

## Implemented in this branch

### One-step browser music overlay

- NexaIsland's existing top-center island now acts as Nexa's compact now-playing notch. When a supported browser or app starts media, the title and artist appear automatically in the small bar.
- Play/pause, previous and next controls live in that same bar. A very thin progress line advances while media is playing.
- Hover the island to open the existing workspace; move away to collapse it. The expanded Music page remains available for seek and lyrics.
- Basic browser playback requires no Spotify sign-in, YouTube API key or Music Center setup: simply play a supported website in Chrome, Edge or another browser that exposes a Windows media session.
- Windows Media Session selection now falls back to another currently playing session if Windows' current session is paused.

### Provider integrations

- Provider-neutral music records and an `IMusicProvider` contract.
- Windows Media Session reads bounded album-art thumbnails (maximum 4 MiB), caches them per media track and presents them in the compact notch and expanded Now Playing card.
- Optional Spotify desktop OAuth using Authorization Code + PKCE, a loopback callback, a random `state` check, token refresh, and playback read / pause / resume / next / previous. This service is excluded from the default public binary and compiled only with `EnableSpotifyBusinessIntegration=true` after Business access approval.
- In approved builds only, Spotify refresh/access tokens are stored as a Windows generic credential for the current Windows user; no Spotify Client Secret is accepted or embedded.
- YouTube Data API v3 public-video search with an explicit caller-supplied API key, bounded response size/depth, embeddable-video filtering, and a short in-memory search cache.
- A `videos.list?part=id,status` verification step for every search batch. Nexa embeds only videos explicitly marked `status.embeddable=true` and `status.madeForKids=false`; true, missing or unknown Made for Kids state falls back to the user's browser.
- A reusable WPF WebView2 control for the official YouTube embedded player. It keeps YouTube's own player controls/branding/ads, disables autoplay, sets a desktop Referer header, validates video IDs, and enforces a 480×270 minimum viewport.

## Current UI coverage and remaining work

The main Music page now opens a separate Music Center window with Spotify connect/disconnect, now-playing refresh, search, playback commands, YouTube Data API search, official embedded player selection, and a Windows Media Session status panel. YouTube Music is not an independent public playback API: hybrid support means Windows Media Session for an already-running browser/app session, plus the official embedded YouTube player for videos selected inside NexaIsland. No scraping, hidden player, audio extraction, or background playback is implemented.

Remaining work includes unifying playback controls across providers, playlist/library views, richer player state and progress synchronization, a dedicated setup flow for public API configuration, and automated provider tests. Spotify Business approval and Google quota deployment remain external prerequisites.

## Mandatory public-release gates

### Spotify

**Public build default:** Direct Spotify Web API integration is compile-time disabled unless the owner explicitly builds with `-EnableSpotifyBusinessIntegration` after Business access approval. In the default public binary, the OAuth/API service source is excluded from compilation and the Spotify API panel is replaced with an explanation. Spotify desktop/browser playback remains supported through Windows Media Session when the app/browser exposes a session.

Spotify's current access-tier rules distinguish Personal from Business. Personal is intended for non-commercial personal projects, has an owner + up to five allowlisted users, and requires Premium for the app owner. A public product offered to all users requires Business access, business verification, and Spotify approval. Do not ship a public Spotify connection until that approval is granted. The API tier can also restrict endpoint availability; handle 403/429 responses and never assume every account can control playback.

- Register the loopback redirect URI exactly as `http://127.0.0.1:43821/callback`.
- Supply only the public Spotify Client ID at runtime. Never place a Client Secret in the desktop app.
- The initial scopes are deliberately limited to current playback read, playback state read, and playback modification. The public build does not compile this Spotify Web API service until approval.
- Playback commands target the user's active Spotify device. A 404/no active device or 403/unsupported account must be shown as a capability limitation, not worked around.

### YouTube

- YouTube Data API keys are not secrets, but a key embedded in a public desktop executable can be extracted and abused. This implementation accepts a key at runtime and does not ship one. For a public release, use a controlled backend/proxy with quota monitoring and abuse controls, or let each user supply a key with clear setup instructions and quota limits.
- The default YouTube Data API quota is limited; search is quota-expensive. Cache and throttle requests and monitor quota. Do not promise unlimited search.
- YouTube embedded playback must remain visible, retain YouTube controls/branding/ads, and must not be hidden, obscured, audio-extracted, downloaded, or allowed to continue as background playback. Nexa stops and clears playback when the Music Center is minimized, hidden, deactivated or closed. The app lowers its always-on-top notch while the Music Center is active so it cannot cover the player.
- The embedded player needs a working Microsoft Edge WebView2 Runtime. Provide a browser fallback if it is unavailable.

## Security and QA before enabling the UI

- Manual visual QA must verify artwork decoding/fallback, vertical left navigation rail, keyboard navigation, glass contrast and 100/150/200% DPI on Windows 10/11.

- Test PKCE/state rejection, denied consent, callback timeout, refresh rotation, token expiry, credential deletion, and invalid/corrupt credential data.
- Test Spotify 401/403/404/429 and Retry-After handling; do not aggressively poll playback.
- Test YouTube invalid keys, quota exhaustion, non-embeddable results, Made for Kids videos, missing/unknown audience status, oversized/malformed responses, and WebView2 runtime absence. Confirm all non-eligible videos open in the system browser instead of embedding.
- Verify that no token, API key, authorization code, or raw OAuth callback is written to logs.
- Add provider-specific UI tests and real Windows 10/11 QA before marking the feature complete.

## Configuration

- Spotify: create an app in the Spotify Developer Dashboard, add the exact loopback redirect URI above, and configure its Client ID in the future Music > Integrations settings.
- YouTube: enable YouTube Data API v3 in Google Cloud and configure a restricted/monitored API key in the future Music > Integrations settings. Do not commit the key.
