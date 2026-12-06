# Nexa Island — Brand Guidelines

Version: 0.10.1 development  
Status: source-of-truth for the current app identity

## Brand idea

Nexa Island is a small, calm layer above the desktop: present when useful, quiet when not. The mark uses a white floating island and sun above a smoked-black platform. The product should feel like a considered Windows utility, not a futuristic AI product.

## Visual language

- **Primary direction:** Fluent 2 restraint with monochrome frosted-glass minimalism.
- **Mood:** quiet, precise, airy, premium and useful.
- **Avoid:** cyan/blue/purple accents, neon, colorful AI gradients, excessive blur, emoji as navigation icons, decorative animation and mixed icon families.
- **Materials:** smoked-black translucent surfaces, fine white borders, layered dark cards and clear white typography.

## Palette

| Token | Hex | Role |
|---|---|---|
| Black 950 | `#060608` | Window base |
| Black Glass | `#C608080B` | Main shell tint |
| Surface | `#7A17171B` | Recessed panel |
| Raised Glass | `#C6222227` | Controls and cards |
| Hover Glass | `#D9323238` | Hover state |
| Ivory White | `#F7F7F8` | Primary text and mark |
| Soft White | `#E4E4E6` | Secondary text |
| Silver | `#B8B8BE` | Muted labels |
| Glass Border | `#70FFFFFF` | Translucent borders |
| Selection | `#2EFFFFFF` | Selected navigation surface |

The interface is monochrome. Statuses still need a textual label or icon; color alone must never carry meaning. Keep text contrast strong on both the native backdrop and the Windows 10 fallback.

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
- Buttons have a minimum 34 px height, stable bounds and visible hover, pressed, disabled and keyboard-focus states.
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
- Do not rotate, stretch, recolor, outline or add glows to the mark.
