# Nexa Island — Brand Guidelines

Version: 0.10.1 development  
Status: source-of-truth for the current app identity

## Brand idea

Nexa Island is a small, calm layer above the desktop: present when useful, quiet when not. The mark uses a floating ivory island, a terracotta sun and a sage ridge over a graphite platform. It should feel like a considered Windows utility, not a futuristic AI product.

## Visual language

- **Primary direction:** Fluent 2 restraint with a minimal, editorial hierarchy.
- **Mood:** quiet, warm, tactile, precise and useful.
- **Avoid:** cyan/blue/purple accents, neon, AI gradients, excessive glass blur, emoji as navigation icons, decorative animation and mixed icon families.
- **Materials:** warm graphite surfaces with restrained translucency, visible borders and a single warm accent.

## Palette

| Token | Hex | Role |
|---|---|---|
| Graphite 950 | `#171814` | Window base |
| Graphite 900 | `#1F201B` | Main island shell |
| Graphite 800 | `#292A24` | Content surface |
| Graphite 700 | `#32332B` | Raised control |
| Input | `#23241E` | Text input surface |
| Ivory | `#F1EBDD` | Primary text / mark |
| Stone | `#D9D1C2` | Secondary text |
| Warm Grey | `#B7B1A5` | Muted labels |
| Terracotta | `#D77955` | Primary accent, active navigation, focus |
| Terracotta Hover | `#E38A65` | Hover / active accent |
| Sage | `#A1A987` | Secondary mark / calm status |
| Border | `#5A574C` | Surface separation |

Normal text on graphite surfaces uses Ivory, Stone or Warm Grey. Terracotta is used selectively; never use color alone to convey an error or selected state. Terracotta with the dark raised surface has a measured contrast ratio above 4.5:1.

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
