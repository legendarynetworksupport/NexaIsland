# Nexa Island — Brand Guidelines

Version: 0.10.2 development · 1.0.0 preparation  
Status: source-of-truth for the current app identity

## Brand idea

Nexa Island is a small, calm layer above the desktop: present when useful, quiet when not. The current mark is a project-authored geometric island-and-sun symbol over a smoked-black platform; all production logo and icon artwork must remain original to Nexa. The product should feel like a considered Windows utility, not a futuristic AI product.

## Visual language

- **Primary direction:** Fluent 2 restraint with warm smoked-glass surfaces, champagne edges and a quiet sage accent.
- **Mood:** quiet, precise, warm, premium and useful.
- **Avoid:** cyan/blue/purple accents, neon, colorful AI gradients, excessive blur, emoji as navigation icons, decorative animation and mixed icon families.
- **Materials:** charcoal translucent surfaces, fine champagne-tinted borders, cream typography, restrained sage feedback, and track artwork used as a local accent only.

## Palette

| Token | Hex | Role |
|---|---|---|
| Black 950 | `#090B0A` | Window base |
| Black Glass | `#E6101311` | Main shell tint |
| Surface | `#821F211C` | Recessed panel |
| Raised Glass | `#B82B2D27` | Controls and cards |
| Hover Glass | `#CC41433B` | Hover state |
| Cream White | `#F6F2E9` | Primary text and mark |
| Soft Cream | `#E0DDD4` | Secondary text |
| Warm Gray | `#ADA99F` | Muted labels |
| Champagne Edge | `#68F0E4CC` | Translucent borders |
| Selection | `#3DDCC69A` | Selected navigation surface |

The interface is near-monochrome with restrained champagne and sage accents. Statuses still need a textual label or icon; color alone must never carry meaning. Keep text contrast strong on both the native backdrop and the Windows 10 fallback.

## Typography

- Use the Windows-native **Segoe UI** family; do not bundle a web font.
- Page titles: 18 px, Semibold.
- Body/control labels: 12–13 px.
- Compact metadata: 12 px; use muted text only for secondary information.
- Numeric controls and timers should remain legible and avoid decorative letter spacing.

## Layout and components

- Use a 4/8 px rhythm: 4, 8, 12, 16, 24 and 32.
- Keep the Nexa floating-notch silhouette and its compact/expanded behavior.
- Use 10 px control corners, 14 px cards and a 22 px outer shell.
- Buttons have a minimum 34 px height, stable bounds and visible hover, pressed, disabled and keyboard-focus states.
- Navigation uses an original outline-vector family, 17 px icons and a narrow vertical left rail. Tooltips name icon-only destinations; selected destination changes both surface and foreground.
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
- Do not rotate, stretch, recolor, outline or add glows to the mark.
