# Geemo stage 1 (brand) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. The owner chose to have it built in the session.

**Goal:** The three new themes, theme shapes, the mascot art and the new icon, on `feature/geemo`.

**Spec:** `docs/superpowers/specs/2026-12-19-geemo-redesign-design.md` (issue #121).

## Global Constraints

- No new package; fonts wait (they need a download the owner must allow).
- No rename yet; asset file names stay (`GameVault.ico`, `GameVault.svg`).
- All themes pass the contrast test; nothing copies BMO.
- Headless tests only.

## Review Focus

A light theme (Cosy cream) on screens that assume dark; hard-coded radii or colours left in code-built views; the icon at 16 px.

### Task 1: Themes
`ThemeCatalog`: `enum ThemeShape { Soft, Square }`, `ThemeDefinition.Shape` (default `Soft`); add `Retro night` (first, `DefaultId`), `Cosy cream`, `Arcade` (`Square`). `AppSettings.Default.Theme` = `ThemeCatalog.DefaultId`. Existing saved theme names are untouched. Tests: `ThemeTests` expectations follow the new default; new test that the default settings use the default theme.

### Task 2: Shapes
`ThemePalette.ApplyDefinition` sets `AppRadiusTiny/AppRadiusSmall/AppRadius/AppRadiusLarge` (Soft 8/10/14/18, Square 2/2/4/4); `Styles.xaml` defines the Soft values and every XAML corner of 4-6, 8, 10/12, 14/16 refers to them with `DynamicResource` (pills of 11 stay). Code-built views follow in their screen stages. Tests: radii per shape; no literal radius of those sizes left in XAML.

### Task 3: Mascot and icon
`Core`: `enum GeemoMood { Idle, Playing, Resting, Working, Problem, Party }`. `App/GeemoArt.Draw(GeemoMood) : DrawingImage`. `Assets/GameVault.svg` becomes the Geemo face (paths only) and `scripts/generate-app-icon.ps1` regenerates the `.ico`. Tests: every mood draws with its own face; the icon still decodes at 16 and 256 px.

### Task 4: Verify, PR into `feature/geemo`, test build `geemo-stage-1`.
