# After Batch 12: EE-1 to EE-3 and build 0.1.7

*(Being written task by task; the 0.1.7 build finishes it.)*

## EE-1 Free travel between visited areas

- The World tab's Thornvale level is the travel map: markers under each place, a list per place with greyed-out areas and their reasons, and a one-line confirm with the road time.
- The time is the miles at a tenth of the slowest member's Speed in miles an hour (Player Core), plus depth down the mine, at least 10 minutes. It passes on the clock.
- Locks are data (`travel` in `area.*.json`): the prologue is closed for good, and the mine levels and the Burnt Mill open with the story flags that already gate their exits.
- Exits: all 9 already go both ways, and a test walks each one. Leaving is refused in a fight, a conversation or a playing scene.
- Saves keep visited areas. Older saves count the areas their flags show.
- Shift-click on any exit opens the travel map. The developer switch can unlock every area except the prologue.
- Tests: 18 EditMode, 4 PlayMode (all pass).
- Screenshots: `docs/screenshots/EE-1-1..3.jpg`.
