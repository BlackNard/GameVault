# Note editor view: roomy writing screen with correct mixed-language direction

## Intent
Session notes are cramped: the list and the editor share half a panel on a page that is only about 560 px tall, so the note box is small. Mixed Arabic/English notes also break: the first language written sets the side for later lines and for the title. The owner wants a refined editor and a roomier, single view.

## Goals
- The note editor uses the full width and most of the height of the notes page.
- Every line (and the title) starts from the edge of its own first letter: left for English, right for Arabic/Hebrew, also on a new line made with Enter and when the first letter changes.
- Sessions stay one click away without sharing the screen.
## Non-goals
- No formatting (bold, lists, images); notes stay plain text, stored exactly as today (no schema change).
- No new dependency, no controller navigation, no change to how notes are saved, exported (Markdown/PDF/Obsidian) or reviewed.
## Anti-goals
- Losing text, changing saved notes, or making a write/read/save slower. An unsaved draft must never be lost when switching session.

## Approaches
1. Two screens (list, then editor with Back): simple, but an extra step for every session.
2. **One wide screen, the session list folds away as a slide-over (chosen by the owner).** The editor owns the page; a "Sessions" button (and a short list of date chips on hover/keyboard) opens the list over the left edge; choosing a session closes it.
3. Editor first with a strip of session chips: compact, but poor for many sessions.

## Design (as decided)
- `NotesView` keeps its header, statistics and tab buttons (Sessions / Activity / Review). The Sessions tab shows the editor at full width; the sessions table moves into a slide-over panel (same table, sort and "Newest first" choice), opened by a `Sessions` button beside Read/Edit, closed by choosing a row, Escape or clicking outside. The page grows with the window: the editor takes the remaining height, with a sensible minimum.
- Hover help on every new control (`SettingHelp.Text`); motion through `Motion` (respects Reduce motion).
- Direction: a small `NoteEditor` control (RichTextBox-based, plain text) with `TextDirection` deciding each paragraph's `FlowDirection` after every change, including the paragraph created by Enter (starts from the first letter typed, empty line keeps the previous side until a letter is typed). The title becomes the same control in single-line mode so it follows its first letter too. Reading view uses the same paragraph rules.
- Safety: draft protection when switching sessions (the existing `NoteEditorState` rules), copy/paste as plain text, undo works, no formatting commands.

## Left to the builder
Exact slide-over size and animation, minimum editor height, keyboard shortcuts (Ctrl+S already exists? keep any that do), and the tests (direction per paragraph incl. Enter and first-letter change, slide-over open/close and draft kept, source-contract tests for hover help).

## Verification
Unit/headless tests for direction rules and the view wiring; `verify.ps1` and source audit; the owner checks the real window at 1080p and 2K with Arabic, English and mixed notes.
