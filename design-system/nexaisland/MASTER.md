# Nexa Island — Master Design System

> WPF / .NET 10 desktop utility · Development version 0.10.1  
> Style source: UI/UX Pro Max design-intelligence workflow, WPF stack guidance and UX rules, adapted to a fixed-size Windows Dynamic Island surface.

## Product and visual direction

- Product: productivity and desktop utility surface for media, lyrics, focus, water, tasks, files and system controls.
- Platform: Windows 10 (19041+) and Windows 11, WPF.
- Style: **Fluent 2 restraint × Black & White Glass**.
- Visual character: smoked-black translucent surfaces, fine white borders and clear white typography.
- The app is intentionally dark and compact. This is not a mobile layout and does not inherit mobile bottom-navigation or touch-only assumptions.

## Semantic tokens

| Token | Value |
|---|---|
| `window-base` | `#060608` |
| `panel` | `#C608080B` |
| `surface` | `#7A17171B` |
| `surface-raised` | `#C6222227` |
| `surface-hover` | `#D9323238` |
| `surface-pressed` | `#E747474D` |
| `input` | `#99141418` |
| `primary-text` | `#F7F7F8` |
| `secondary-text` | `#E4E4E6` |
| `muted-text` | `#B8B8BE` |
| `accent` | `#FFFFFF` |
| `focus-ring` | `#FFFFFF` |
| `border` | `#70FFFFFF` |
| `selected-surface` | `#2EFFFFFF` |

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
- Active navigation uses both a selected glass surface and a white foreground.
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


## Adaptive sizing

- The default size is **Vừa**; users can choose **Nhỏ** or **Lớn** in Settings.
- Compact and expanded bounds are computed from the target monitor's work area rather than fixed 460×66 / 760×470 values.
- The entire island uses one root scale transform for consistent typography, spacing and controls. The window is clamped to 90% of the work area.
- Verify 100–200% scaling and secondary-monitor placement on Windows before declaring the behavior certified.
