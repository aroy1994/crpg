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

## EE-2 Ground cover in every outdoor scene

- 12 Blender clumps: grass in three kinds, three wildflowers, fern, weeds, moss, reeds, wheat and kale.
- A wind-swayed, distance-faded shader draws them instanced from a per-scene bake: Silverdell 28k clumps, the Burnt Mill 6k, the Deepdelve Gate 7k.
- The cover follows the painted ground: bare on paths, reeds by water, weeds at walls, ferns under trees, crops in Silverdell's fields.
- Quality sets the share drawn and how far: Low 40% / 30 m, Medium 70% / 45 m, High all / 60 m.
- Medium in the outdoor scenes: 221–290 fps clear, 217–280 fps with rain forced on.
- Tests: 3 EditMode, 3 PlayMode (all pass).
- Screenshots: `docs/screenshots/EE-2-*-before/after.jpg`.

## EE-3 Full daily lives for named townsfolk

- 30 schedules, one for each named person in Silverdell: wake, work at their own post (shops open 7–19), a meal, the tavern or a walk, home, and sleep out of sight.
- They walk between places when the party can see, and on loading a scene they start where the hour puts them.
- Rain sends people to shelter, a lantern comes out after dusk, story flags pin people to their posts, and folk are wary after a seen theft. They greet the party with a word for the hour.
- Townsfolk greet each other in passing, shoppers haggle at stalls, and children run at play.
- The journal has a new People tab: where each person usually is at this hour.
- Tests: 12 EditMode, 3 PlayMode (all pass).
- Screenshots: `docs/screenshots/EE-3-1..4.jpg`.
