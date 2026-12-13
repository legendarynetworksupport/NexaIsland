# Nexa Island — Master Design System

> WPF / .NET 10 desktop utility · Development version 0.10.2 · 1.0 release preparation  
> Style source: UI/UX Pro Max design-intelligence workflow, WPF stack guidance and UX rules, adapted to Nexa's floating desktop notch and utility workspace.

## Product and visual direction

- Product: productivity and desktop utility surface for media, lyrics, focus, water, tasks, files and system controls.
- Platform: Windows 10 (19041+) and Windows 11, WPF.
- Style: **Fluent 2 restraint × warm smoked glass**, with an original hover-expand notch, an independent left-side icon rail, and artwork-responsive media surfaces.
- Visual character: smoked charcoal glass, fine warm-white/champagne edges, cream typography, a restrained sage/champagne semantic accent and album artwork as the media focal point. Avoid saturated blue/purple and neon gradients.
- The app is intentionally dark, compact and desktop-first. The expanded workspace uses a narrow vertical rail on the left; the music page uses a cover-led Now Playing layout. These are Nexa-specific composition choices, not a replica of another product.

## Semantic tokens

| Token | Value |
|---|---|
| `window-base` | `#090B0A` |
| `panel` | `#E6101311` |
| `surface` | `#821F211C` |
| `surface-raised` | `#B82B2D27` |
| `surface-hover` | `#CC41433B` |
| `surface-pressed` | `#E554554A` |
| `input` | `#A11B1C17` |
| `primary-text` | `#F6F2E9` |
| `secondary-text` | `#E0DDD4` |
| `muted-text` | `#ADA99F` |
| `accent` | `#E1CCAA` (soft champagne) |
| `sage` | `#AAB7A2` |
| `focus-ring` | `#E1CCAA` |
| `border` | `#68F0E4CC` |
| `selected-surface` | `#3DDCC69A` |

## Typography and scale

- Segoe UI, Windows-native; no downloaded font.
- Page title 18 px Semibold; body/control 12–13 px; metadata 12 px.
- Spacing unit 4 px; common steps 8 / 12 / 16 / 24 / 32.
- Control radius 10 px; card radius 14 px; outer island radius 22 px.
- Icon sizes 17 px in navigation; one outline family at 1.6 px stroke.

## WPF implementation contracts

- Keep declarative layout in XAML and reusable values in `App.xaml`.
- Use semantic resources for all app surfaces, text, borders and states; avoid per-screen raw hex colors.
- Use native WPF controls and routed events. Keep code-behind for orchestration, not ad-hoc visual trees.
- Keep attached Grid/Dock properties for layout and ScrollViewer for long pages.
- Use vector geometry for structural navigation icons. Icon-only actions require an AutomationProperties.Name.
- Ensure keyboard focus is visible, focus order follows visual order, and disabled controls are unmistakable.
- Retain device-independent units and PerMonitorV2 DPI behavior. The expanded page selector is an independent vertical left rail with hover tooltips; mouse-wheel and Alt+Arrow navigation are optional keyboard/mouse shortcuts.
- No new recurring timer or blur-heavy effect for decorative purposes. Use the existing event-driven Windows Media Session and bounded artwork cache; do not poll media just for artwork.

## Interaction states

- Default / hover / pressed / disabled / keyboard-focus must be visually distinct.
- Hover and pressed feedback must not change layout bounds.
- Active navigation uses both a selected warm glass surface and an accessible champagne foreground.
- The text and status must remain meaningful without color alone.
- No control is left visually enabled when its Windows endpoint/service is unavailable.

## Anti-patterns

- Cyan/blue/purple or neon AI gradients.
- Emoji or arbitrary Unicode glyphs as navigation icons.
- Excessive blur, glow or transparency that harms legibility.
- Text smaller than 12 px for ordinary labels.
- Hidden keyboard focus, ambiguous icon-only actions, clipped labels or hover-only functionality.
- Always-running animations and unnecessary background polling.

## Release gate

The CI build proves XAML compilation, formatting, smoke startup and packaging. It does not prove visual rendering or physical-device behavior. Before 1.0.0, complete Windows 10/11 visual QA at 100/150/200% DPI, keyboard and screen-reader checks, tray/taskbar icon verification, default audio-device switching, File Shelf UNC cancellation and install/upgrade/uninstall.
