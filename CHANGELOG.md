# Changelog

## 1.0.0

Initial release.

- **Army cap raised from 18 to 36** (configurable, minimum 18) in the battle setup.
- **Scrollable army list** — extra armies scroll inside the original list area
  (mouse wheel, drag or scrollbar) instead of running off-screen.
- Mouse wheel over the army list scrolls the list instead of zooming the map preview.
- **Taller dropdown popups** (~20 unit entries visible instead of ~5–7) with
  **fast wheel scrolling** (40 px/notch instead of 1 px/notch). Both configurable.
- **Alphabetical ordering** of the Category and Unit dropdowns, with row selections
  preserved across list rebuilds.
- **Locale-proof decimals** — values like `1.5` (army shape) and `5.6` (movement
  speed) no longer turn into `15`/`56` after save/reload on comma-decimal locales
  (Swedish, German, …). Both `.` and `,` are accepted as input.
- Fault-isolated patch loading: a failing patch is logged but never disables the
  other features.
