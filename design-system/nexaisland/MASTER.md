# Nexa Island — Master Design System

> WPF / .NET 10 desktop utility · Development version 0.10.2  
> Style source: UI/UX Pro Max design-intelligence workflow, WPF stack guidance and UX rules, adapted to a fixed-size Windows Dynamic Island surface.

## Product and visual direction

- Product: productivity and desktop utility surface for media, lyrics, focus, water, tasks, files and system controls.
- Platform: Windows 10 (19041+) and Windows 11, WPF.
- Style: **Fluent 2 restraint × Adaptive Glass**.
- Visual character: layered glass surfaces, fine semantic borders, clear typography and controlled theme accents. The Nexa mark remains monochrome; the interface supports user-selected accents.
- Midnight is the default dark palette; Mono preserves the original black-and-white appearance. Aurora, Sunset, Light and WindowsAccent are optional variants. This remains a compact desktop surface, not a mobile layout.

## Semantic tokens

| Token | Midnight value / role |
|---|---|
| window-base | `#070A12` |
| panel | `#0F1422` at 90% alpha |
| surface | `#1C2435` at 65% alpha |
| surface-raised | `#232D42` |
| surface-hover | `#333F58` |
| surface-pressed | `#485270` |
| input | `#172234` |
| primary-text | `#F8FAFC` |
| secondary-text | `#E2E8F0` |
| muted-text | `#B0BBCB` |
| accent (default) | `#6D28D9` |
| focus-ring | `#C4B5FD` |
| border | `#66B5C6EA` |
| selected-surface | `#3A6D28D9` |

Other palettes live in sibling dictionaries: Aurora, Sunset, Mono, Light and WindowsAccent. Mono preserves the previous monochrome theme.

## Typography and scale

- Segoe UI, Windows-native; no downloaded font.
- Page title 18 px Semibold; body/control 12–13 px; metadata 12 px.
- Spacing unit 4 px; common steps 8 / 12 / 16 / 24 / 32.
- Control radius 10 px; card radius 14 px; outer island radius 22 px.
- Icon sizes 17 px in navigation; one outline family at 1.6 px stroke.

## WPF implementation contracts

- Keep declarative layout in XAML and reusable values in `App.xaml`.
- Use semantic DynamicResource brushes for app surfaces, text, borders and states. Keep palette values in NexaIsland/Themes/Theme.*.xaml; avoid per-screen raw hex colors.
- Use native WPF controls and routed events. Keep code-behind for orchestration, not ad-hoc visual trees.
- Keep attached Grid/Dock properties for layout and ScrollViewer for long pages.
- Use vector geometry for structural navigation icons. Icon-only actions require an AutomationProperties.Name.
- Ensure keyboard focus is visible, focus order follows visual order, and disabled controls are unmistakable.
- Retain device-independent units and PerMonitorV2 DPI behavior.
- No new recurring timer or blur-heavy effect for decorative purposes.

## Interaction states

- Default / hover / pressed / disabled / keyboard-focus must be visually distinct.
- Hover and pressed feedback must not change layout bounds.
- Active navigation uses both a selected glass surface and the current semantic accent.
- Theme, custom accent HEX and surface opacity are normalized and persisted through schema 3.
- The text and status must remain meaningful without color alone.
- No control is left visually enabled when its Windows endpoint/service is unavailable.

## Runtime themes and motion

- Midnight is the default; Aurora, Sunset, Mono, Light and WindowsAccent are explicit alternatives.
- Custom accent accepts six-digit RGB HEX. Reset restores the selected palette default; accent foreground uses relative-luminance contrast.
- Surface opacity is bounded to 60–100%. Check readability at both ends of the range.
- Expand uses a short 150 ms fade-in. Pin Open bypasses automatic collapse; popup, captured-input and file-drag states defer collapse.
- Reduced Motion disables the fade-in; Windows client-area-animation preference is also respected. Do not add idle loops or high-frequency polling.

## Anti-patterns

- Uncontrolled neon or multi-stop gradients; accents must remain semantic and restrained.
- Excessive blur, glow or transparency that harms legibility.
- Text smaller than 12 px for ordinary labels.
- Hidden keyboard focus, ambiguous icon-only actions, clipped labels or hover-only functionality.
- Always-running animations and unnecessary background polling.

## Release gate

The CI build proves XAML compilation, formatting, smoke startup and packaging. It does not prove visual rendering or physical-device behavior. Before 1.0.0, complete Windows 10/11 visual QA at 100/150/200% DPI, keyboard and screen-reader checks, tray/taskbar icon verification, default audio-device switching, File Shelf UNC cancellation and install/upgrade/uninstall.
