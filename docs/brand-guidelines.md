# Nexa Island — Brand Guidelines

Version: 0.11.0 development
Status: source-of-truth for the current app identity

## Brand idea

Nexa Island is a small, calm layer above the desktop: present when useful, quiet when not. The mark uses a white floating island and sun above a smoked-black platform. The product should feel like a considered Windows utility, not a futuristic AI product.

## Visual language

- **Primary direction:** Fluent 2 restraint with adaptive smoked-glass surfaces. The logo/mark remains monochrome while the interface supports controlled user-selectable accents.
- **Mood:** quiet, precise, airy, premium and useful.
- **Avoid:** neon, uncontrolled gradients, excessive blur, emoji as navigation icons, idle/decorative animation and mixed icon families. Cyan, blue, violet and coral are permitted only as restrained named theme palettes or explicit user choices.
- **Materials:** layered translucent surfaces, fine semantic borders, clear typography and consistent theme-aware cards. Midnight is the default; Mono retains the original smoked-black/white identity.

## Palette

| Token | Hex | Role |
|---|---|---|
| Midnight base | `#070A12` | Default window base |
| Midnight panel | `#0F1422` | Main shell tint |
| Midnight surface | `#1C2435` | Recessed panel |
| Midnight raised | `#232D42` | Controls and cards |
| Midnight hover | `#333F58` | Hover state |
| Midnight accent | `#6D28D9` | Default accent |
| Midnight focus | `#C4B5FD` | Focus ring |
| Primary text | `#F8FAFC` | Main text |
| Secondary text | `#E2E8F0` | Supporting text |
| Muted text | `#B0BBCB` | Secondary metadata |
| Glass border | `#66B5C6EA` | Translucent borders |
| Selected surface | `#3A6D28D9` | Selected navigation surface |

The product mark remains monochrome. The application offers Midnight, Aurora, Sunset, Mono, Light and WindowsAccent palettes. Statuses still need a textual label or icon; color alone must never carry meaning. Keep text contrast strong on both native backdrop and Windows 10 fallback.

## Theme variants

| Theme | Accent | Intended character |
|---|---|---|
| Midnight | `#6D28D9` | Default deep navy and violet |
| Aurora | `#0891B2` | Cool teal glass |
| Sunset | `#E11D48` | Warm coral glass |
| Mono | `#FFFFFF` | Legacy black-and-white |
| Light | `#1D4ED8` | Light surfaces with blue accent |
| WindowsAccent | System | Reads Windows light/dark mode and DWM accent when available |

Custom accent accepts `#RRGGBB`; invalid input is rejected and reset restores the selected palette default. Accent foreground is selected by relative-luminance contrast.

## Typography

- Use the Windows-native **Segoe UI** family; do not bundle a web font.
- Page titles: 18 px, Semibold.
- Body/control labels: 12–13 px.
- Compact metadata: 12 px; use muted text only for secondary information.
- Numeric controls and timers should remain legible and avoid decorative letter spacing.

## Layout and components

- Use a 4/8 px rhythm: 4, 8, 12, 16, 24 and 32.
- Keep the Dynamic Island silhouette and its compact/expanded behavior.
- Use 10 px control corners, 14 px cards and a 22 px outer shell.
- Ordinary controls have a minimum 36 px hit target; primary actions are at least 40 px high. Hover/pressed effects keep stable layout bounds and keyboard focus remains visible.
- Navigation uses one outline-vector family, 17 px icons and text labels. The selected destination changes both surface and foreground.
- Inputs retain visible labels, clear focus borders and readable selection colors.
- Keep long lists inside scrollable regions; do not clip labels to force density.

## Motion and feedback

- Preserve hover-intent and collapse delays; do not collapse while a popup, captured input or file drag is active. Pin Open disables automatic collapse.
- Morph Window bounds/corner radius in 280 ms open / 220 ms close, reveal content after the opening morph is mostly complete, and stagger the first cards within 200 ms total.
- Use RenderTransform for hover/press scale and a sliding selected-navigation indicator. Do not change layout bounds for micro-interactions.
- A subtle mark pulse is allowed only during active playback on the visible Music page; short status-pill motion is allowed only on the expanded visible surface.
- Reduced Motion and Windows Animation effects must bypass all movement. Stop content animations on collapse and transient animations on hide, fullscreen, suspend and shutdown. No decorative timers or idle animations.
- Show clear confirmation for saved changes and actionable fallback text when a Windows capability is unavailable.

## Logo and icon use

- Use `Assets/nexa-mark.svg` for the vector mark and `Assets/nexa-logo.svg` for the wordmark lockup.
- The installed app, taskbar and tray share `Assets/nexa.ico` (multi-size Windows icon derived from the new artwork).
- Maintain clear space around the mark at least the width of the sun.
- Do not rotate, stretch, recolor, outline or add glows to the mark.
