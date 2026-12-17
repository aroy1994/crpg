# Holdings H-A (DD-12): summary

Engine only, for release 2. Spec: `docs/systems/holdings-ha.md`. Nothing in release 1 changes: no scenes, prefabs, UI, Yarn, art, ProjectSettings or build settings. The holdings content lives in a new pack, `pack.release2`, which is **off by default** in play mode and in builds.

## What was built

**HA-1: content types and data**
- Eight new content types, each with a loader, validation and a registry entry: `holding.*`, `tenure.*`, `seat.*`, `structure.*` (exactly three levels), `site.*`, `matter.*`, `project.*` (2 to 4 Reckonings) and `errand.*`. The schema classes are in `Code/Data/Schemas/HoldingsData.cs`, because the content loader lives in `Crpg.Data`. The engine is in `Code/Game/Holdings/` (`Crpg.Game.Holdings`, no UnityEngine).
- `settings.holdings` holds every number from the design. The `income` block is a placeholder by Claude Code (see below).
- Optional `seatCandidate` fields on companions and individuals (best seats, perk tag, trouble tag, and a seat build for individuals). They are set only through `pack.release2` overrides of Wren, Aurelian, Tobs and Captain Hale. The base files are unchanged.
- `pack.release2` (`Assets/_Project/Packs/Release2/Data`) holds the sample: one holding (Lowmere), four tenures (Thorne, the Bishop, the bank, Blackwood), six seats, eight structures, nine matters, two projects, two errands, two sites and three sample individuals. Sample IDs start with `sample-`.
- Editor switches: **CRPG → Content Packs → Include Release 2 (holdings sample) in Play Mode** and **… in Builds**. Both are off by default. The test-DLC switch never turns them on.

**HA-2: state and the Reckoning**
- `HoldingState` covers plots, seats, the court, works, projects, errands, resting followers, sites, liens and the clerk, wardship, the Raven's shadow, steward mode and the open Reckoning with its seed.
- `HoldingService` runs the Reckoning steps in order: Ledger, Court, Works, Errands and Summary (`Reckoning` is the player-facing session). It handles:
  - the 7-day gap, with banking capped at 4 weeks of income
  - dues for each tenure
  - the lord's share
  - Strain bands, crisis and wardship
  - liens and the clerk's seat
  - tier 2 and sites
  - holding checks: d20 + the advisor's skill (from the rules engine) + stat ÷ 3 + approval, against the level-based DC plus a DC step, with the usual degrees of success. Each check rolls from the stored seed and its own key, so reloading gives the same roll.
- Standing and flags are written only through `PlayerStanding` and `StoryFlags`, behind small interfaces (`IHoldingStanding`, `IHoldingFlags`, `IHoldingSkills`) so tests can use doubles.

**HA-3: saves**
- The save has a new `holdings` section. It is written only when there is a holding, so release-1 saves are byte-for-byte unchanged and the save version stays 2 (the same approach as Library in Z-5).
- If the holdings content isn't loaded (for example, `pack.release2` was removed), the section is kept raw, written back unchanged, and listed in `Missing`. It plays again once the pack is back.
- New fixture: `Tests/EditMode/Fixtures/save-holding-v2.json`. It has a structure being built, an errand out, a lien, Strain 5 and the Raven's shadow at 2.

**HA-4: balance**
- `HoldingsBalanceTests` simulates 4 tenures × 3 styles × 20 Reckonings, plus a 20-Reckoning careful recovery after each run, steward mode for every run, the Blackwood start, harsh rule at the Barony, and the tier-2 conditions.

## Tests

- New EditMode tests: **65**. That is 15 data, 35 Reckoning, 8 save and 7 balance tests (test cases counted one by one), all passing offline.
- Full offline EditMode run: **1838 passed, 54 failed**. All 54 failures are the same tests that failed before the change. They need Unity APIs (`Application.dataPath`, `Resources`) and only pass inside Unity.
- These changed tests still need a Unity run:
  - `ContentPackTests.Discovery_FindsTheBasePackTheTestDlcAndRelease2`, which now expects `pack.release2`
  - the PlayMode `ContentPackSceneTests`, which now exclude `pack.release2`
  - the editor menu toggles

## Simulation numbers (sample content, level-1 party, advisors +6, lord +5)

Columns: Reckoning number, Hearth/Purse/Wall/Word, Strain, crisis result, Crowns.

| Tenure / style | #1 | #5 | #10 | #15 | #20 |
|---|---|---|---|---|---|
| Thorne / careful | 3/1/1/2, S0, 25 | 4/1/1/3, S0, 13 | 4/2/2/3, S0, 26 | 5/2/2/4, S0, 10 | 5/3/2/5, S0, 21 |
| Thorne / neglectful | 2/1/1/2, S4, 40 | S5 crisis, 86 | S5 crisis, 121 | S5 crisis, 156 | S5 crisis, 191 |
| Thorne / harsh | 2/1/1/2, S6, 47 | 3/2/2/2, S5 crisis, 76 | 5/3/2/2, S5 crisis, 139 | S5 crisis, 263 | 5/3/2/3, S5 crisis, 379 |
| Bishop / careful | 3/1/1/3, S0, 15 | 4/1/2/3, S0, 28 | 4/2/2/3, S0, 19 | 4/2/2/4, S0, 39 | 5/2/2/5, S0, 41 |
| Bishop / neglectful | 2/1/1/3, S3, 30 | S5 crisis, 73 | S5 crisis, 108 | S5 crisis, 143 | S5 crisis, 178 |
| Bishop / harsh | 2/1/1/3, S5, 37 | 3/2/2/3, wardship, 77 | 4/3/2/4, S9, 72 | S5 crisis, 185 | 5/3/2/5, S9, 244 |
| Bank / careful | 3/2/1/1, S1, 28 | 5/2/1/1, S0, 30 | 5/2/2/1, S0, 15 | S0, 25 | 5/2/2/1, S0, 30 |
| Bank / neglectful | 2/2/1/1, S4, 48 | S5 crisis, 60 | S5 crisis, 45 | S5 crisis, 30 | S5 crisis, 15 |
| Bank / harsh | 2/2/1/1, S5, 38 | 3/3/2/1, S9, 39 | 5/4/2/1, S5 crisis, 63 | S9, 116 | 5/4/2/2, S5 crisis, 193 |
| Blackwood / careful | 1/2/3/1, S2, 21 | 3/2/4/1, S0, 11 | 3/2/4/1, S0, 16 | 3/3/4/1, S0, 13 | 4/3/4/2, S0, 28 |
| Blackwood / neglectful | 0/2/3/1, S6, 44 | S5 crisis, 72 | S5 crisis, 87 | S5 crisis, 102 | S5 crisis, 117 |
| Blackwood / harsh | 0/2/3/1, S7, 36 | 0/3/4/1, S5 crisis, 87 | S5 crisis, 183 | S5 crisis, 266 | 0/3/4/1, S5 crisis, 365 |

- **Careful** play never reaches a crisis under any tenure. Every stat stays at 5 or below (the Manor cap).
- **After 20 more careful Reckonings**, every run settles back to Strain 0 and starts building again: 1 to 12 works per run, and every wardship ends once the recovery flag is set. No tenure dead-ends.
- **Steward mode** never reaches a crisis in any of the 12 runs.
- **Blackwood** (Hearth 0, Strain 3) recovers under careful play: Strain 0 by Reckoning 3 and Hearth 4 by Reckoning 20. It is the slowest tenure; see below.
- **Harsh rule at the Barony**, with Wall 10 and Strain 8: the crisis is held back by the Wall for 20 Reckonings, and Strain stays at 10 the whole time. When the Wall drops to 7, the crisis fires at the next Reckoning.
- **Tier 2:** with the two story flags set, the Bishop's careful run gets every stat to 4 at Reckoning 32 and rises at the next one, not before. Without the flags, it stays a Manor for 40 Reckonings.

## Defaults and sample numbers that look wrong (reported, not changed)

1. **Ruling by fear can never hold off a crisis at the Manor.** Wall is capped at 5 there and a crisis comes at Strain 10, so "Wall ≥ Strain" can only happen at the Barony. If fear rule is meant to work at the Manor, either the comparison or the cap needs to change.
2. **A neglected or harshly ruled holding has a crisis every Reckoning.** After a crisis, Strain resets to 5. Each matter that is left adds Strain equal to the number of times it has been left (the "worse each time" rule), and harsh rulings add +2 each, so Strain is back to 10 within a week. The crisis flag fires again every week while it is still set. The design may want a cooldown, or the "times left" growth capped.
3. **The design gives no income numbers.** The `income` block in `settings.holdings` is mine: crowns 10 + 4 per Purse, stores 4, labour 2 + 1 per Hearth, upkeep 1 store per Hearth, and +1 Strain each for a shortage or a missed due. During HA-4 I added `storesBase: 4`, because without it the Stores ran dry by the fifth week and careful play could build nothing that needs Stores.
4. **The Blackwood sample was too tight at first.** With a Raven's due of 10 and a 8-crown "send coin" levy, careful play made about +1 crown a week and stopped building. I lowered the sample due to 6 and the levy to 5. Even so, careful Blackwood builds about one structure every few weeks. All of these are sample numbers, not design defaults.
5. **Hearth makes the holding hungrier.** Upkeep grows with Hearth, so a holding at Hearth 5 needs a farmstead just to break even on Stores. That may be intended, but it shapes every run.
6. **`courtMin` (2) isn't used.** The court hears up to `courtMax` (3) of whatever is waiting and never pads to a minimum. The spec doesn't say what should fill the court when fewer matters are waiting.

## Questions for the owner

1. What stats do the Envoy and the Loremaster (Barony seats) use? The sample uses Word for the Envoy and no stat for the Loremaster.
2. Should Troubled keep Grumbling's −1 to holding checks? The settings, read literally, give Troubled 0.
3. While an advisor is Disillusioned and has been warned, does any check modifier apply? The sample uses 0, then the advisor gives up the seat at the next Reckoning.
4. Seated individuals with no seat build get no skill of their own (0). Should each individual get a skill value in data instead?
5. Liens: the sample takes 1 plot per missed payment, at most 1 plot, and seats the clerk after the 2nd missed payment. Is "at most 1 plot" right, or should liens keep growing up to everything except the hall?
6. Wardship starts when a second crisis comes while the first is still unresolved (the crisis flag is still set). Is that the intended trigger?
7. Should ruling by fear (finding 1) be possible at the Manor?
8. Can the Barony be reached while the hall is still at level 1? The engine allows it, but the 9-plot limit for a level-1 hall then still applies until the hall is upgraded.
