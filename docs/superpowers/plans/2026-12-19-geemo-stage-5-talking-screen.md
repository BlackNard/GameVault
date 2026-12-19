# Geemo stage 5: Talking screen Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The app built so far looks like the Talking screen: new fonts, buttons that press down, and Geemo speaking on a small screen.

**Architecture:** Fonts are WPF resources named `AppBodyFont` and `AppTitleFont`; the Pixel font setting swaps the second at application level. Button shape and shadow live in `Styles.xaml` and `ThemePalette`. Geemo's screen is one control whose words and typing rules live in `Core`.

**Tech Stack:** C# / WPF / .NET 10, xUnit. Issue #129, branch `feature/geemo-stage-5`, PR into `feature/geemo`.

**Spec:** `docs/superpowers/specs/2026-12-19-geemo-redesign-design.md` ("Talking screen")

## Global Constraints

- Only free, SIL OFL fonts; licence texts shipped and listed in `THIRD-PARTY-NOTICES.txt`. Downloading them needs the owner's yes.
- Screen colours in every theme: screen `#1C1529`, text `#E9C078`. Typing 18 ms a letter; a click shows the whole line; no typing when `Motion.Enabled` is false.
- Pixel letters never below 16 px, never for body text or more than two lines. No flashing cursor.
- Corners from `{DynamicResource AppRadius…}`; no number from 4 to 16.
- High Contrast keeps system colours and shows no shadow or screen lines.
- Not in this stage: sounds, tips, more voice lines, hop and blink, screens not yet redesigned (they only inherit fonts and buttons).

## Review Focus

- A game title in Arabic or Japanese: falls back to a Segoe font and stays readable.
- A very long game name in Geemo's line: at most two lines, then an ellipsis; no layout jump.
- 900 × 620 window: the screen never pushes Play, search or "Add game" out of view.
- Switching game or page while a line is typing: the old line stops; only the new one shows.
- Pixel font off, then restart: stays off, and every title uses the body font.

---

### Task 1: Fonts

**Files:**
- Create: `src/GameVault.App/Assets/Fonts/` with `Nunito-Regular.ttf`, `Nunito-SemiBold.ttf`, `Nunito-Bold.ttf`, `PixelifySans-Regular.ttf`, `PixelifySans-SemiBold.ttf`, `OFL-Nunito.txt`, `OFL-PixelifySans.txt`
- Modify: `GameVault.App.csproj`, `THIRD-PARTY-NOTICES.txt`, `Styles.xaml`, every `FontFamily="Segoe UI Variable, Segoe UI"` / `new FontFamily("Segoe UI Variable, Segoe UI")` in `src/GameVault.App` (not `Notes/PdfNoteWriter.cs`)
- Test: `tests/GameVault.App.Tests/GeemoFontTests.cs`

**Sources (pinned):** Nunito from `google/fonts` at `c7e2740188205a85323c7385547f6f59b4f2245a`, path `ofl/nunito/`; Pixelify Sans from `eifetx/Pixelify-Sans` at `39df74aba80df8157546034b878e8be1eb565ced`, path `fonts/ttf/` and `OFL.txt`.

**Interfaces:**
- Produces: resources `AppBodyFont`, `AppPixelFont`, `AppTitleFont` (`FontFamily`, `pack://application:,,,/GameVault;component/Assets/Fonts/#…, Segoe UI Variable, Segoe UI`).

- [ ] **Step 1:** Failing tests: `BodyFontIsNunitoWithThreeWeights` (`Fonts.GetTypefaces` on the resource yields weights 400, 600, 700), `PixelFontHasRegularAndSemiBold`, `NoViewNamesSegoeAsItsFont` (source scan, exception `PdfNoteWriter.cs`), `FontLicencesAreShipped` (csproj copies both OFL files to `licenses/fonts/`; notices name both).
- [ ] **Step 2:** `dotnet test tests/GameVault.App.Tests --filter FullyQualifiedName~GeemoFont` → FAIL.
- [ ] **Step 3:** Download the seven files, add `<Resource>` for the fonts and `<Content Link="licenses/fonts/…">` for the licences, define the resources, replace the literals with `{DynamicResource AppBodyFont}` (code: `SetResourceReference`).
- [ ] **Step 4:** Titles: add `FontFamily="{DynamicResource AppTitleFont}"` to page titles and game titles (XAML and code-built headings of size 24 and up that are words, not numbers).
- [ ] **Step 5:** Tests pass; commit `Geemo fonts: Nunito and Pixelify Sans`.

### Task 2: Pixel font setting

**Files:**
- Create: `src/GameVault.Infrastructure/Storage/PixelFontPreference.cs`, `src/GameVault.App/AppFonts.cs`
- Modify: `Core/SettingsCatalog.cs`, `MainWindow.xaml` (`CatAppearance`), `MainWindow.Settings.cs`, `App.xaml.cs` (before the splash)
- Test: `tests/GameVault.Tests/PixelFontPreferenceTests.cs`

**Interfaces:**
- Produces: `PixelFontPreference.IsOn(ApplicationPaths) : bool` (on unless `Data/pixel-font-off.marker`), `PixelFontPreference.Set(ApplicationPaths, bool on)`, `AppFonts.Apply(ResourceDictionary resources, bool pixel)` setting `AppTitleFont`.

- [ ] **Step 1:** Failing tests: `PixelFontIsOnByDefault`, `TurningItOffSurvivesReload`.
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement as `RailPreference` does; add checkbox `PixelFontChoice`, label "Pixel font", `local:SettingHelp.Text="Retro letters for titles and Geemo. Turn off for plainer text."`, and its `SettingsCatalog` entry (keywords `pixel retro letters text eyes titles geemo`).
- [ ] **Step 4:** Tests pass (the settings catalogue test included); commit `Add the Pixel font setting`.

### Task 3: Buttons and corners

**Files:**
- Modify: `Core/ThemeCatalog.cs` (`ThemeShape.Screen`, used by Retro night), `ThemePalette.cs`, `Styles.xaml` (default `Button`, `PrimaryButton`)
- Test: `tests/GameVault.App.Tests/GeemoButtonTests.cs`

**Interfaces:**
- Produces: resource `AppShadow` (theme chrome darkened to 60 %; transparent in High Contrast). `Screen` radii: Tiny 4, Small 6, normal 6, Large 8.

- [ ] **Step 1:** Failing tests: `RetroNightHasSmallCorners`, `EveryThemeGivesButtonsADarkerShadow`, `PressedButtonMovesDownOntoItsShadow` (load the template, set pressed via the trigger list: `IsPressed` sets `TranslateTransform` Y = 3), `FlatButtonStylesHaveNoShadow` (Rail, TitleIcon, TabLink, CardButton, ChipButton).
- [ ] **Step 2:** Run → FAIL. **Step 3:** Template: shadow `Border` offset 3 px behind a 2 px bordered face; hover border `AppAccent`; the shadow sits inside the control's height so no layout moves.
- [ ] **Step 4:** Full App tests pass; commit `Geemo buttons press down`.

### Task 4: Geemo's screen

**Files:**
- Create: `Core/GeemoLines.cs`, `Core/TypingRules.cs`, `src/GameVault.App/GeemoScreen.cs`, `src/GameVault.App/MainWindow.Geemo.cs`
- Modify: `MainWindow.xaml` (library header, game banner), `MainWindow.GamePage.cs`, `MainWindow.Continue.cs`
- Test: `tests/GameVault.Tests/GeemoLinesTests.cs`, `tests/GameVault.App.Tests/GeemoScreenTests.cs`

**Interfaces:**
- Produces: `TypingRules.Visible(TimeSpan elapsed, int length) : int` (one per 18 ms, capped); `GeemoLines.Library(string? recentGame)`, `GeemoLines.Game(string name, bool running) : string`; `GeemoScreen.Say(string line)`, `GeemoScreen.ShowAll()`, `GeemoScreen.Line : string`.

**Lines (exact):** library with a recent game `"{name} is waiting when you are."`; without `"Pick a game. I'll keep the time."`; game idle `"{name}. Good choice."`; running `"Keeping time for {name}."`.

- [ ] **Step 1:** Failing tests: `TypingShowsOneLetterEach18Ms` (0 → 0, 18 → 1, 10 s → length), the four lines, `ScreenShowsWholeLineWithoutMotion`, `ClickShowsWholeLine`, `NewLineReplacesTheTypingOne`, `ScreenReaderGetsTheWholeLine`.
- [ ] **Step 2:** Run → FAIL. **Step 3:** The control holds a hidden copy of the whole line to reserve its size (two lines at most, then ellipsis); a `DispatcherTimer` that stops when done; faint `DrawingBrush` lines; font `AppTitleFont`, 17 px.
- [ ] **Step 4:** Place a 40 px `GeemoArt` mascot with the screen in the library header (between title and search) and at the right of the game banner; hide both below a content width of 900. Say the line when the page is shown or the game starts or stops, not every second.
- [ ] **Step 5:** Tests pass; commit `Geemo speaks on a small screen`.

### Task 5: Check and hand over

- [ ] Off-screen renders (temporary test, deleted after): library and game page in Retro night, Cosy cream, Midnight; 900 × 620; Pixel font off; one Arabic title.
- [ ] Update `docs/ui-shell.md` and the Geemo bullet in `CLAUDE.md`.
- [ ] `pwsh -NoProfile -File ./scripts/verify.ps1` and `./scripts/audit-release-source.ps1` pass.
- [ ] PR into `feature/geemo` ("Closes #129", "Refs #120"); test build `geemo-stage-5` with GameVault closed; owner checks by hand.
