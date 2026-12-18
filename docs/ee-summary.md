# After Batch 12: EE-1 to EE-3 and build 0.1.7

All three tasks are done and pushed, and build 0.1.7 is in `C:\Users\antho\CRPG-Playtest\0.1.7` (desktop shortcut "CRPG 0.1.7 playtest").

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

A fix found while measuring 0.1.7: the named people searched the scene for the party and for a fight every frame, about 60 searches a frame, which cost Silverdell 70 fps (221 → 151). Now each search runs once a frame and is shared, and Silverdell is back to 212.

## Build 0.1.7

- **Tests:** EditMode 2215 passed, 0 failed, 2 skipped. PlayMode 177 passed, 0 failed, 77 skipped (the Explicit fixture and shot runs). The built player passed 23 of 23 and the smoke test passed. Scene tests rerun after the fix: 31 of 31.
- **Frame rate** (RTX 4050 laptop, 1920×1080, vsync off; average / 1% low):

| Scene | Low | Medium | High | Medium in rain |
|---|---|---|---|---|
| Silverdell | 215 / 58 | 212 / 116 | 194 / 88 | 211 / 113 |
| The Burnt Mill | 327 / 83 | 281 / 169 | 250 / 119 | 275 / 161 |
| The Deepdelve Gate | 377 / 151 | 290 / 167 | 264 / 153 | n/a (rain is outdoors on the road and in town) |
| Chapel, mine levels, Breach | 374–404 | 332–364 | 295–345 | n/a |

  - Silverdell's tour is from the second run; the other rows are from the first run, which the fix doesn't affect.
  - 0 errors were logged in either tour.
  - The Low 1% low in Silverdell (58) matches 0.1.6: a hitch when the scene loads, not the ground cover.
- **Skipped or left rough:**
  - Named people live only in Silverdell. The Burnt Mill and the Deepdelve Gate have no named townsfolk to schedule.
  - There are no walk, sit or work clips, so people stand at the tavern rather than sit.
  - Shops are shut at night.
  - The travel map has no road encounters.
  - All new text is draft.

## Questions (with a recommendation each)

1. **Mine distance on the atlas.** The Upper Workings are about 1½ hours from Old Dell on GD's map, but a short walk through the gate in the scene. Recommend: keep the atlas distances and have GD move the mine marker to the Diggings.
2. **The Breach after M6.** Should it close once M6 is done? Recommend: yes, once there's a reason in the story to say no to it.
3. **Travel after the council.** Should all travel close at "Go to the council"? Recommend: yes, as the point of no return.
4. **The field crop.** Recommend: keep wheat and kale until GD's farm doc says otherwise.
5. **Grass shadows on High.** Recommend: no, they barely show at this camera distance.
6. **Shops at night.** Keep them shut while their keepers sleep? Recommend: keep; resting until morning is quick.
7. **Pip Coombs in the People tab.** Recommend: yes, as a small data change later.
8. **GD pass on the schedules.** Recommend: send `Data/Schedules` to GD so each person's home and habits match the world docs.
9. **The Lucky Strike at night.** It's crowded at 20:00. Recommend: fine as it is, as it's the only tavern.
