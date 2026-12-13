# Nexa Island — Master Design System

> WPF / .NET 10 desktop utility · Development version 0.11.0  
> Style source: UI/UX Pro Max design-intelligence workflow, WPF stack guidance and UX rules, adapted to an adaptive Windows Dynamic Island surface.

## Product and visual direction

- Product: productivity and desktop utility surface for media, lyrics, focus, water, tasks, files and system controls.
- Platform: Windows 10 (19041+) and Windows 11, WPF.
- Style: **Fluent 2 restraint × adaptive glass themes**.
- Visual character: theme-aware glass surfaces, semantic borders, readable text levels and a restrained accent.
- Midnight is the default, with Aurora, Sunset, Mono, Light and Windows accent alternatives. The surface remains compact and desktop-first; this is not a mobile layout.

## Semantic tokens

The stable WPF keys live in `Themes/Theme.<Name>.xaml`; shared geometry and typography contracts live in `Themes/Tokens.xaml`. Theme-dependent brushes are referenced with `DynamicResource` so a selection can replace the active dictionary without restarting the process.

| Theme | Base | Accent | Primary text |
|---|---|---|---|
| Midnight (default) | `#090B14` | `#9B8CFF` | `#F7F7FF` |
| Aurora | `#07171C` | `#42E6D2` | `#F1FFFD` |
| Sunset | `#1A0F0D` | `#FF8A70` | `#FFF4EF` |
| Mono | `#060608` | `#FFFFFF` | `#F7F7F8` |
| Light | `#F5F7FC` | `#235CDD` | `#151D2E` |
| Windows accent | Windows surface | System accent | Follows Windows light/dark mode |

Semantic keys include `PanelBrush`, `SurfaceBrush`, `SurfaceRaisedBrush`, `PrimaryTextBrush`, `SecondaryTextBrush`, `MutedTextBrush`, `AccentBrush`, `AccentHoverBrush`, `OnAccentBrush`, `SuccessBrush`, `WarningBrush`, `DangerBrush` and `FocusBrush`. A user accent override is a validated `#RRGGBB` value; surface opacity is clamped to 60–100%.

All body text must meet WCAG AA contrast (4.5:1); large text and essential icons must meet at least 3:1. A color is never the only carrier of status. Mono remains available for users who prefer the original black-and-white appearance.

## Typography and scale

- Segoe UI, Windows-native; no downloaded font.
- Page title 19 px Semibold; body/control at least 13 px; metadata 12 px.
- Spacing unit 4 px; common steps 8 / 12 / 16 / 24 / 32.
- Control radius 10 px; card radius 16 px; outer island radius 24 px.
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
- Active navigation uses both a selected accent-tinted glass surface and a theme-appropriate foreground.
- The text and status must remain meaningful without color alone.
- No control is left visually enabled when its Windows endpoint/service is unavailable.

## Anti-patterns

- High-saturation gradients over large surfaces or accent colors that fail contrast.
- Emoji or arbitrary Unicode glyphs as navigation icons.
- Excessive blur, glow or transparency that harms legibility.
- Body text smaller than 13 px or metadata smaller than 12 px.
- Hidden keyboard focus, ambiguous icon-only actions, clipped labels or hover-only functionality.
- Always-running animations and unnecessary background polling.

## Release gate

The CI build proves XAML compilation, formatting, smoke startup and packaging. It does not prove visual rendering or physical-device behavior. Before 1.0.0, complete Windows 10/11 visual QA at 100/150/200% DPI, keyboard and screen-reader checks, tray/taskbar icon verification, default audio-device switching, File Shelf UNC cancellation and install/upgrade/uninstall.


## Adaptive sizing

- The default size is **Vừa**; users can choose **Nhỏ** or **Lớn** in Settings.
- Compact and expanded bounds are computed from the target monitor's work area rather than fixed 460×66 / 760×470 values.
- The entire island uses one root scale transform for consistent typography, spacing and controls. The window is clamped to 90% of the work area.
- Verify 100–200% scaling and secondary-monitor placement on Windows before declaring the behavior certified.

## Themes and appearance

- Theme selection is live and persisted: Midnight, Aurora, Sunset, Mono, Light, Windows accent.
- Optional accent override accepts `#RRGGBB`; invalid values are rejected before persistence. Surface opacity is adjustable from 60% to 100%.
- Accent gradients are restrained and limited to progress, selected navigation and primary actions. Large panel surfaces stay flat/glassy.
- Windows accent mode reads the accent and app light/dark preference safely; unsupported/high-contrast/failed reads fall back to Midnight.


## Windows High Contrast

Windows High Contrast takes precedence over every Nexa theme, custom accent and surface-opacity choice. Nexa maps shell, surfaces, text, borders, focus and primary actions to the active Windows system colors. The user's saved palette and custom appearance settings remain stored and are restored automatically when High Contrast is turned off. Status meaning must remain readable without relying on hue alone.
