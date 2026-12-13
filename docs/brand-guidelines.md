# Nexa Island — Brand Guidelines

Version: 0.11.0 development  
Status: source-of-truth for the current app identity

## Brand idea

Nexa Island is a small, calm layer above the desktop: present when useful, quiet when not. The mark uses a floating island and sun over a compact glass platform. Its accent and text brushes follow the active theme; the product should feel like a considered Windows utility, not a futuristic AI product.

## Visual language

- **Primary direction:** Fluent 2 restraint with adaptive, theme-aware glass surfaces.
- **Default mood:** Midnight graphite, a vivid but controlled violet accent, crisp typography and quiet motion.
- **Available themes:** Midnight, Aurora, Sunset, Mono, Light and Windows accent.
- **Avoid:** excessive blur, neon saturation, full-surface gradients, decorative animation, emoji as navigation icons and mixed icon families.
- **Materials:** layered glass surfaces, fine semantic borders and theme-aware text levels. Keep large surfaces flat; reserve accent gradients for progress, selection and primary actions.

## Semantic palette

| Theme | Base | Accent | Primary text |
|---|---|---|---|
| Midnight | `#090B14` | `#9B8CFF` | `#F7F7FF` |
| Aurora | `#07171C` | `#42E6D2` | `#F1FFFD` |
| Sunset | `#1A0F0D` | `#FF8A70` | `#FFF4EF` |
| Mono | `#060608` | `#FFFFFF` | `#F7F7F8` |
| Light | `#F5F7FC` | `#235CDD` | `#151D2E` |
| Windows accent | Windows system surface | Windows accent | follows light/dark mode |

Semantic resource keys remain stable across dictionaries: `PanelBrush`, `SurfaceBrush`, `PrimaryTextBrush`, `AccentBrush`, `SuccessBrush`, `WarningBrush`, and `DangerBrush`. Accent overrides accept `#RRGGBB`; surface opacity is user-adjustable from 60% to 100%.

All theme body-text combinations must meet WCAG AA contrast (4.5:1). Large text and essential iconography must meet at least 3:1. Status is never conveyed by color alone. When Windows High Contrast is active, the system window, text, control and highlight colors override all Nexa palettes and opacity settings; the saved user theme returns when High Contrast is disabled. Verify this behavior and the Windows 10 translucent fallback on real devices.

## Typography

- Use the Windows-native **Segoe UI** family; do not bundle a web font.
- Page titles: 19 px, Semibold.
- Body text and controls: at least 13 px; compact metadata: 12 px.
- Compact metadata: 12 px; use muted text only for secondary information.
- Numeric controls and timers should remain legible and avoid decorative letter spacing.

## Layout and components

- Use a 4/8 px rhythm: 4, 8, 12, 16, 24 and 32.
- Keep the Dynamic Island silhouette and its compact/expanded behavior.
- Use 10 px control corners, 14 px cards and a 22 px outer shell.
- Buttons have a minimum 36 px hit target (40 px for primary actions), stable bounds and visible hover, pressed, disabled and keyboard-focus states.
- Navigation uses one outline-vector family, 17 px icons and text labels. The selected destination changes both surface and foreground.
- Inputs retain visible labels, clear focus borders and readable selection colors.
- Keep long lists inside scrollable regions; do not clip labels to force density.

## Motion and feedback

- Preserve the existing intent delays for expand/collapse.
- Use short, non-layout-shifting hover/pressed transitions. No idle pulsing or always-running animation.
- Show clear confirmation for saved changes and actionable fallback text when a Windows capability is unavailable.

## Logo and icon use

- Use `Assets/nexa-mark.svg` for the vector mark and `Assets/nexa-logo.svg` for the wordmark lockup.
- The installed app, taskbar and tray share `Assets/nexa.ico` (multi-size Windows icon derived from the new artwork).
- Maintain clear space around the mark at least the width of the sun.
- Do not rotate, stretch, outline or add glows to the mark. Let its accent and text follow semantic theme resources.
