# Geemo: new name, new look and new layout

Date: 2026-12-19. Status: approved; stages 1 to 4 built. **Talking screen and tips** were added later the same day and await the owner's approval.

## Intent

GameVault has grown from keeping saves into a launcher for PC players' offline games that tracks play, statistics, game information and save files. The name and the look should say that: **Geemo** ("Game More"), with a cute retro feel and its own mascot, a little retro PC monitor.

## Goals

1. One recognisable identity: name, mascot, icon, shapes, type and words.
2. A new layout for the library and game page, carried through every screen.
3. Retro night as the main look; Cosy cream and Arcade as choices; the 15 existing themes kept, with the Geemo shapes and mascot.
4. Installed copies update to Geemo in place, keeping library, saves, backups, settings and recordings.

## Non-goals

- New features (achievements, controller navigation, cloud sync, sharing).
- Renaming the GitHub repository, the data folder layout or internal code names (namespaces, markers such as `.gamevault.lock`, pipe and job names).

## Anti-goals

- An existing copy that stops receiving updates, or loses or hides player data.
- A look that copies BMO (Cartoon Network): no teal console body, limbs or its face.
- Decoration that costs speed or readability: nothing animates while idle, text keeps its contrast, Reduce motion stops all movement.
- Any paid font, asset, package or service.

## Approaches

| Approach | Trade-off |
|---|---|
| **A. Staged on one long-lived branch (chosen)**: shared styles and brand first, then screen by screen; merge and release when complete | One finished release; `main` stays releasable for fixes; the branch must be kept up to date |
| B. A second new shell built beside the old one, then switched | No half-states, but every screen is wired twice |
| C. Release each stage publicly | Earlier feedback, but players see a half-old, half-new app and a name change mid-way |

## Brand

- **Name:** Geemo. Line: "Game more".
- **Mascot** (redesigned 2026-12-19 after research; the first cream monitor was too close to Apple's Happy Mac): a flat matte coral monitor whose frame is a letter **G**, a dark screen, two amber **text-cursor bars** for eyes, a small half smile, an arcade **joystick** on its head, plain arms and violet feet. Restrained, dry and confident rather than sweet. Vector, its own colours in every theme. The icon has separate drawings for 48 px and up (head and joystick), 24 to 32 px (G and face) and 16 px (G and eyes).
- **Mascot states:** idle, hello, cheeky, playing (gamepad), resting (asleep, joystick down, no play for 7 days), working (holding a save disk), problem and party (year recap). The joystick tilts with the mood. A state change is a short cross-fade; otherwise it is still.
- **Where it appears:** top of the side rail, startup window, empty states, welcome, What's new, year recap, notifications about saves. Never over a game.
- **Words:** short, friendly, plain. Warnings stay literal.
- **Type:** see **Talking screen** below.

## Geemo as a character

**He changes colour (owner's choice, stage 7).** Every picture of Geemo in the app wears the chosen theme's colours; Retro night is his own. The program and taskbar icon stay his own colours.

Owner's requirement: Geemo is part of almost every interaction, so using the app feels like dealing with Geemo.

**Tone (owner's choice).** Mostly a cheerful buddy, sometimes a cheeky sidekick with a joke to lighten the mood. About one light moment in four is cheeky, never the same joke twice in a row. Jokes appear only where nothing is at stake: success messages, game start, empty states, welcome, What's new, the year recap and idle greetings. Never in problems, warnings or confirmations.

**Voice.** Geemo speaks in the first person in messages, notifications, empty states, welcome, confirmations, What's new and the year recap ("I found your Frostpunk saves and backed them up."). Rules:

- The fact comes first, in plain words: which game, what happened, what the choice does. Character is the flavour around it, never instead of it.
- Warnings and anything deleted, replaced, sent or forced (restore, remove, Force stop, updates) stay direct; no jokes there or in errors.
- Short. No baby talk, no guilt ("you haven't played in a week"), no line that must be read twice.
- Button and field labels stay ordinary words ("Play", "Back up now"), so the app is scannable.
- Common messages have a few variants; the words live in one place (`Core`), where tests check length and that names and numbers are present.

**Sounds.** Short soft retro blips for button presses, tab and menu changes, toggles and dialogs, and distinct little tunes for game start, saves backed up, a notice, a problem and the year recap. Rules:

- Made for Geemo by a script in the repository (synthesised), so no licence or cost.
- Settings: **Geemo sounds** (on by default), a volume, and a separate switch for click sounds, so notices can stay audible without clicks.
- Silent while a game runs and while GameVault is not the focused window; no sound for hovering or typing; never the only signal of anything.
- Loaded once and played without delaying the click.

**Motion.** Buttons, tabs and menus get a small press or pop in Geemo's style, through `Motion`, so Reduce motion turns it off.

## Talking screen (the chosen style)

The owner found stages 1 to 4 too close to a theme swap and picked this style from three clickable mockups, asking that it not tire the eyes.

| Approach | Trade-off |
|---|---|
| A. Toy console: round font, chunky buttons | Warm and easy to read, least retro |
| **B. Talking screen (chosen):** Geemo speaks on a small retro screen | Most character; needs care so it stays restful |
| C. Arcade cabinet: neon, pixel everything | Loudest; competes with game covers |

- **Geemo's screen:** wherever Geemo says something (library greeting, game page, notices, empty states, welcome, tips), the words sit on a dark screen in amber pixel letters beside the mascot. It keeps its own colours in every theme (screen `#1C1529`, amber `#E9C078`), so it reads in light themes too. Very faint screen lines, only inside it.
- **Typing:** about 18 ms a letter; a click shows the whole line; off with Reduce motion. Screen readers get the whole line at once. The space for the line is reserved, so nothing moves while it types.
- **Geemo moves (owner, after stage 9):** every picture of him keeps moving in the way of his mood and does small things now and then (hop, tilt, wiggle, wink, wave, blink), only while GameVault is in front. **Geemo movement** in Settings: Lively (default), Calm (blinks only) or Still; Reduce motion makes him still. He is the one exception to "nothing animates while idle".
- **Type (changed after the owner's first try):** each theme has its own font, used by the whole app. Only Retro night and Arcade are retro: pixel letters (Pixelify Sans) for titles and Geemo, Space Mono for text, numbers and buttons; Cosy cream uses Nunito; the other themes use a font that comes with Windows (nothing bundled or downloaded). Four switches give titles, buttons and menus, text, and Geemo's screen the plain round font (Nunito) instead. Pixelify Sans, Space Mono and Nunito are SIL OFL, shipped as static weights with their licences. Missing characters fall back to Segoe UI.
- **Buttons:** 2 px border, a 3 px hard shadow, and they press down on click; amber border on hover; the main action is coral. Corners still come from the theme; Retro night's become small (6 to 8).
- **Easy on the eyes:** no pure black or pure white behind text; no flashing cursor; the text switch turns pixel letters off for small text.
- **Startup window:** the chosen theme and its font, Geemo hopping while it loads and the status typed on his screen; still with Reduce motion.

## Tips

Owner's requirement: Geemo points out settings, for example how to turn off click sounds.

- A tip is a line on Geemo's screen with **Show me** (opens Settings at that option) and **Got it**. It sits at the bottom left beside the side bar, covers no button the player needs, and stays until closed.
- At most one tip per start, each tip once, never while a game runs, never during a warning, error or dialog. **Geemo tips** in Settings turns them off; the first tip says so.
- First tips: click sounds (shown after the first few clicks: "Clicks getting on your nerves? You can switch them off."), Geemo's volume, themes, Reduce motion, the Pixel font, automatic save backups, capture shortcuts. A tip is only written for an option that exists, and each names a `SettingsCatalog` entry, which a test checks.
- Words and the choice of the next tip live in `Core`; seen tips are kept in a new document, `Data/tips.json`.

## Looks

A theme supplies colours and, new, a shape (corner size) and accent type. Everything else is shared.

- **Retro night (default):** background `#241C33`, rail `#1B1528`, surface `#3B2F4F`, cream `#F2E3C6`, coral `#FF8A70`, amber `#FFD36E`; soft corners.
- **Cosy cream:** light paper `#F8EFDC`, terracotta `#D9664F`, sage `#6F9C8A`, brown text `#3B2A20`; soft corners.
- **Arcade:** navy `#0F1730`, mint `#5CF2C4`, pink `#FF5D8F`, yellow `#FFC93C`; square corners.
- **The 15 existing themes:** same colours, Geemo shapes, type and mascot.

All 18 pass the existing text-contrast test. The theme picker stays.

**My call, to confirm:** on the first Geemo start everyone moves to Retro night once, with a notice naming the previous theme and a one-click way back.

## Layout

**Shell.** A 72 px icon rail: Geemo, Library, Statistics, Journal, Lists, Backups, Captures; Settings and Quit at the bottom. Every icon has a tooltip and an accessible name; the rail can be widened to show names. The title bar keeps search (Ctrl+K), back and forward, notifications and the running-game pill with Stop.

**Library.** A "Continue playing" banner (cover, title, time played, save status, Play) with this week's hours and a seven-day chart; plain tabs for the status filters, with sort, saved views and grid or list at the right; then the cover grid. The banner is left out when nothing has been played.

**Game page.** A banner with artwork, cover, title, Play or Stop, status, favourite and a "…" menu (edit, open folder, add to list, launch settings, remove). Three facts under it: time played, save status, last played; each opens its detail. Tabs: **About**, **Sessions** (sessions, notes and playthroughs), **Saves**, **Media**. A short Recent list beside About. Statistics, Steam hours and game information stay one click away. The Journal stays separate from session notes, as before.

**Other screens** (Statistics, Journal, Lists, Backups, Captures, Settings, editors, pickers, dialogs, welcome, What's new, year recap, startup window, tray) keep their functions and take the new shapes, spacing, headings and empty states. Their layouts change only where the new shell requires it.

No function is removed.

## Rename and handover

Installed copies (0.1.x) accept an update only as `GameVault-Setup-<version>-win-x64.exe` from `BlackNard/GameVault`, and compare the download address with that repository.

- The setup file name and the repository **stay as they are** in the first Geemo releases. The Geemo app also learns to accept `Geemo-Setup-…`, so the file name can change in a later release, once old copies are no longer expected.
- The installer keeps its **AppId**, so an update installs into the same folder and the data stays where it is. New installs default to `Programs\Geemo`.
- `GameVault.exe` becomes `Geemo.exe`. The installer removes the old program file and old shortcuts, creates new ones and relaunches `Geemo.exe`. It never touches `Data`, `Profiles` or vaults.
- Names players see change everywhere: window, tray, notices, installer, release title ("Geemo 0.2.0"), documents, licence text (the owner approves that wording).
- The existing safety copy and before/after library check cover the update.

## Stages (each a pull request into `feature/geemo`, with a test build)

1. Brand assets, shape and type tokens, three new themes.
2. Shell: rail, title bar, startup window.
3. Library.
4. Game page.
5. Talking screen style: fonts, buttons and Geemo's screen, applied to everything built so far.
6. Sounds and sound settings.
7. Geemo's voice and tips.
8. Mascot states and movement.
9. Remaining screens and dialogs, in the finished style.
10. Rename and handover.
11. Whole-app check, then merge to `main` and release as **0.2.0**.

## Testing

- Contrast for all 18 themes; every rail button named and with help; Reduce motion covers mascot changes.
- Updater accepts both setup names and only from this repository.
- Installer test on a GitHub runner: install 0.1.3, update to Geemo, data unchanged, old program file and shortcuts gone, new ones present.
- Off-screen renders of changed layouts; the owner checks every screen on the test builds, at a narrow window and on a light theme.

## Before release (owner)

Check the name **Geemo** for trademarks and domains; a similarly named "Geemu: PC Game Finder" appears on Google Play.

## Left to the builder

Exact spacing, font choice within the rules above, icon drawing details and transition timings.
