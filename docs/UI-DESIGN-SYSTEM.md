# Nexa Island — UI design system

## Visual direction

Nexa uses a midnight-blue glass surface with aurora-mint actions and a restrained champagne focus color. The shell should feel like a compact desktop companion, not a web dashboard. Surfaces are layered by depth; borders stay subtle and high-contrast text remains the primary source of hierarchy.

## Design tokens

| Role | Token | Hex |
|---|---|---|
| App canvas | WindowBaseBrush | #0A0F17 |
| Main panel | PanelBrush | #111A26 |
| Raised surface | SurfaceRaisedBrush | #253445 |
| Input surface | InputBrush | #152230 |
| Main text | PrimaryTextBrush | #F3F7FC |
| Secondary text | SecondaryTextBrush | #D0DBE8 |
| Muted text | MutedTextBrush | #A1B0C1 |
| Primary action | AccentBrush | #79DEC9 |
| Focus ring | FocusBrush | #FFC978 |
| Success | SuccessBrush | #7AD9AC |
| Warning | WarningBrush | #FFC978 |
| Destructive | DangerBrush | #FF8F9A |

## Component rules

- Use 18–22 px radii for primary cards and 10–12 px for controls.
- Buttons use a raised surface, visible hover/pressed feedback, disabled opacity and a keyboard focus ring.
- Navigation has persistent icon and text labels; selection is expressed with a mint-tinted surface and border.
- Keep one primary action per card. Helper copy should be short and muted, while labels remain legible.
- Do not rely on color alone to communicate status; retain text labels and accessible names.
- Use consistent spacing: 4/8/12/16/20/24 px. Avoid dense, edge-to-edge control groups.

## Motion

- Hover expansion has a short intentional delay to prevent accidental opening.
- Window expansion/collapse runs around 300 ms; page transitions run around 215–230 ms with easing.
- Respect the Windows animation preference through SystemParameters.ClientAreaAnimation. When motion is disabled, render final states without transitions.
- Avoid continuous decorative animation and expensive blur effects; the OS backdrop remains progressive enhancement.

## Accessibility and resilience

- Keep keyboard focus visibly distinct from hover.
- Maintain AutomationProperties names on icon-only compact controls.
- Keep all critical labels readable on glass fallback surfaces.
- Provider failures must not alter the shell's layout or leave a blank player pane.
