# Geemo's live tour (issue #141)

Geemo introduces himself inside the real app, not on slides (the owner's choice: he is dynamic).

- **When:** once, on the first start. A new player hears a hello; a player updating hears about the makeover. Replay from Settings, General. The old app name is never said.
- **How:** the app dims, Geemo switches on in the middle, then hops beside Library, Backups, Journal and Settings, lighting each and opening it. He talks on his screen, and the player answers with buttons.
- **Hands on:** themes, sounds and movement can be changed there and then.
- **Out:** Skip or Escape at any point. Reduce motion (or Geemo movement set to Still) replaces hops with a plain change of place.
- **Approaches considered:** full-window slides (rejected: not dynamic), a chat card on the library page (easy to miss), a live tour (chosen).
- **Parts:** the script is plain data in `Core/GeemoTour`; `TourView` draws it; `MainWindow.Tour` opens pages and applies choices; `Data/tour-seen.txt` remembers it was shown.
