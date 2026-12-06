# Nexa Island — Master Design System

> WPF / .NET 10 desktop utility · Development version 0.10.1  
> Style source: UI/UX Pro Max design-intelligence workflow, WPF stack guidance and UX rules, adapted to a fixed-size Windows Dynamic Island surface.

## Product and visual direction

- Product: productivity and desktop utility surface for media, lyrics, focus, water, tasks, files and system controls.
- Platform: Windows 10 (19041+) and Windows 11, WPF.
- Style: **Fluent 2 restraint × Minimal / Swiss hierarchy**.
- Visual character: warm graphite, ivory typography, terracotta actions and sage secondary accent.
- The app is intentionally dark and compact. This is not a mobile layout and does not inherit mobile bottom-navigation or touch-only assumptions.

## Semantic tokens

| Token | Value |
|---|---|
| `window-base` | `#171814` |
| `panel` | `#E91F201B` |
| `surface` | `#292A24` |
| `surface-raised` | `#32332B` |
| `surface-hover` | `#3C3D33` |
| `surface-pressed` | `#444439` |
| `input` | `#23241E` |
| `primary-text` | `#F1EBDD` |
| `secondary-text` | `#D9D1C2` |
| `muted-text` | `#B7B1A5` |
| `accent` | `#D77955` |
| `accent-hover` | `#E38A65` |
| `on-accent` | `#211914` |
| `sage` | `#A1A987` |
| `focus-ring` | `#F0A27F` |
| `border` | `#5A574C` |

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
- Retain device-independent units and PerMonitorV2 DPI behavior.
- No new recurring timer or blur-heavy effect for decorative purposes.

## Interaction states

- Default / hover / pressed / disabled / keyboard-focus must be visually distinct.
- Hover and pressed feedback must not change layout bounds.
- Active navigation uses both a selected surface and an accent foreground.
- The text and status must remain meaningful without color alone.
- No control is left visually enabled when its Windows endpoint/service is unavailable.

## Anti-patterns

- AI-style cyan/blue/purple gradients or neon.
- Emoji or arbitrary Unicode glyphs as navigation icons.
- Decorative glass blur on every card.
- Text smaller than 12 px for ordinary labels.
- Hidden keyboard focus, ambiguous icon-only actions, clipped labels or hover-only functionality.
- Always-running animations and unnecessary background polling.

## Release gate

The CI build proves XAML compilation, formatting, smoke startup and packaging. It does not prove visual rendering or physical-device behavior. Before 1.0.0, complete Windows 10/11 visual QA at 100/150/200% DPI, keyboard and screen-reader checks, tray/taskbar icon verification, default audio-device switching, File Shelf UNC cancellation and install/upgrade/uninstall.
