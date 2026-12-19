# Shell: history, command palette, toasts, now playing

Part of the UI overhaul (ticket #90, phases 2 and 3). The logic lives in `GameVault.Core/ShellModels.cs` (tested without WPF); `MainWindow.Shell.cs` wires it to the window.

## What it does
- **Back and Forward** in the title bar (also Alt+Left, Alt+Right and the mouse back/forward buttons) across Library, Settings and each game page and tab. The breadcrumb next to the buttons shows where you are (for example `Library › TEKKEN 8 › Sessions & notes`). Going back to a game that no longer exists skips it. If a screen cannot be left (unsaved note, open editor, a running operation) the move is undone and the history stays as it was.
- **Command palette (Ctrl+K or the title bar search pill):** type to jump to a game or Settings, add a game, play a game, back up a game, or switch theme. Matching ranks prefix, word start, substring, then loose in-order matches. Up and Down move, Enter runs, Esc closes.
- **Toasts:** every message the app used to write to the bottom status line now appears as a toast at the bottom right. The first sentence is the title. Messages that describe a problem stay until dismissed; others disappear after about five seconds (eight with an action). The old status line is hidden but still the single place code writes to, so no caller changed.
- **Now playing chip:** while a game runs, the title bar shows its name and elapsed time; clicking it opens the game page.
- **Design tokens:** shape tokens (`AppRadius`, `AppRadiusSmall`) and the title bar button styles (`TitleIconButton`, `TitlePillButton`) are in `Styles.xaml`. Colours stay in `ThemePalette`.

## Notifications (the bell, issue #40)
- The bell in the title bar (left of the window buttons) shows a badge with the number of notices you have not looked at. Click it (or press Esc / click elsewhere to close) to see the list: title, detail, an action button, a dismiss button and **Clear all**.
- It holds notices that must not vanish like a toast: a newer Geemo version (Open release page), "Geemo did not close normally last time" (Save diagnostics) and backup-needs-attention alerts (Review). Logic: `GameVault.Core/NoticeCenter.cs`; window code: `MainWindow.Notices.cs`. Toasts are still used for passing messages.

## Library, game page, rail, settings and drawer (UI overhaul, same PR)
- **Library (issue #125):** the search box sits beside the title. A "Continue playing" banner (`MainWindow.Continue.cs`) shows the game played last with Play or Stop, its save status, the three played before it and a chart of the last seven days (a click opens Statistics); it is hidden while searching or looking at removed games, and gets shorter in a small window. Status filters are plain tabs; rating, tags and removed games are in one Filter menu, beside Sort, Views and the cover-grid / compact-list switch. Cover cards have a status badge and hover actions (Play and a more-actions menu). Right-click a card or row for Play, Back up now, Open install folder, Edit, Sessions & notes, Remove. The tabs drive the original (now hidden) status filter. Artwork in the grid and list is still shown whole; only the banner covers are filled.
- **Game page (issue #127, `MainWindow.GamePage.cs`):** a banner with artwork, cover, title, status, favourite, stars, Play or Stop and a "…" menu (edit, open install folder, back up saves, add to list, launch settings, remove). Under it three facts that open their detail: time played (Statistics), saves (Saves tab) and last played (Sessions tab). Tabs are About, Sessions (playthroughs above the notes), Saves and Media. About has a Recent list of the last four sessions beside it when the window is wide enough. The separate Back button is gone: use the title bar history or the breadcrumb.
- **Talking screen (issue #129):** each theme names its font (`ThemeDefinition.Font`, and `TextFont` where text and buttons differ); `AppFonts` writes `AppTitleFont`, `AppControlFont`, `AppBodyFont` and `AppGeemoFont` with the theme's colours, using the plain font for areas turned off in Settings (`Data/plain-fonts.txt`). Buttons have a 2 px border and a hard shadow they press onto. `GeemoScreen` is Geemo beside a small screen, in the library header (window wide enough), on the game banner and in the startup window; its words are in `Core/GeemoLines`, and it types only when motion is on.
- **Sounds (issue #131):** synthesised by `Core/SoundSynth` (no sound files); `Core/SoundRules` keeps them silent in the background and while a game runs (except the start tune); `SoundPlayback` plays them and is silent until the app gives it an output, so tests never make a sound. Settings (`Data/sounds.txt`): Geemo sounds, Click sounds, volume.
- **Voice and tips (issue #133):** notices show on Geemo's screen. `Core/GeemoVoice` holds his lines for moments where nothing is at stake (one in four cheeky); problems, warnings and confirmations keep plain wording. `Core/GeemoTips` picks a tip (at most one per start, each once); `MainWindow.Tips` shows it only when nothing is in the way. Seen tips and the Geemo tips switch are in `Data/tips.json`.
- **Moods and movement (issue #135):** `Core/GeemoMoods` picks one mood; `GeemoLife` shows any picture marked `GeemoLife.Mood` in that mood, with the steady movement and antics from `Core/GeemoMovements`, only in the front window. Settings → Geemo movement: Lively, Calm or Still (`Data/geemo-movement.txt`); Reduce motion means Still. Tabs and menus pop through `Motion`. One Geemo per view: `GeemoStage` ranks them (overlay, tip, page middle, page header, side bar) and the others turn invisible in place; notices carry no face.
- **Remaining screens (issue #137):** Geemo speaks on the welcome, What's new and empty pages (`GeemoScreen.Saying`) and stands beside dialogs (which keep plain wording) and on the year recap; cards built in code take the theme's corners with `.Rounded()`.
- **Side bar (issue #123, `MainWindow.Rail.cs`, `Rail.cs`):** 72 px of icons with Geemo on top, the last four games you opened this session, and the current place filled with the main colour. The arrows at the bottom show or hide the names; the choice is kept in `Data/rail-wide.marker`. Geemo holds a controller while a game runs. The page sits in a rounded frame inside the window.
- **Settings:** a section menu (Appearance, Backups, Background, Capture, Storage) that scrolls to the section.
- **Edit game, Launch settings and Add game** open in a right-hand drawer over the page instead of replacing it. The page behind is disabled while the drawer is open.

## Not in this change
Continue-playing row, saved filter views, settings search, and the global Backups and Captures pages from the prototype are not built yet.



## Manual checks (owner)
1. Open a game, switch tabs, press Back and Forward: each returns to the right game and tab; Back is disabled at the start.
2. Open Sessions & notes, type a note without saving, press Back: you are asked about unsaved changes and cancelling keeps you where you were.
3. Ctrl+K opens the palette; type part of a game name, press Enter; try Settings, Add game, Play, Back up now; Esc closes.
4. Do something that reports a result (back up, save): a toast appears; a failure stays until dismissed.
5. Launch a game: the chip with its running time appears in the title bar.
6. Drag the title bar and use the window buttons: the new title bar controls must not block moving or maximizing the window.

- **Geemo's tour (issue #141):** `Core/GeemoTour` holds the stops and replies, `TourView` draws the dim, the light and his hops, `MainWindow.Tour` opens pages by pressing the side bar buttons. Shown once (`Data/tour-seen.txt`), replayed from Settings, General; What's new and tips wait for it.
