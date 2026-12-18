# Batch 13 summary (FF-0 to FF-18)

Spec: `docs/systems/batch-13.md`. One line per task as it lands; the build section is added in FF-18.

## FF-0 The Dell valley
- Silverdell is one 210 × 165 m valley (about 3.6 times the old outdoor area): the Silverrun with three bridges, the graveyard, the Dellwood with Reed's Hollow, the fields and orchard, the south road, and the mine hill with its spoil heaps and ponds. No loading screen.
- Sections draw by camera distance (`ValleyStreamer`). Silverdell on Medium: 216 fps average, 117 at the 1% low (unchanged).
- Questions: the walk is 242 m end to end (about 1–1.5 min, not 4–6); the river goes round the north and west; the shrine and lychgate are placeholders.

## FF-1 Nature that lives
- Autumn trees (green, gold, rust), leaf litter, falling leaves, morning mist and late frost.
- The sun's path, cloud shadows, moonlight by phase, and windows lit house by house.
- One wind for grass, trees, cloth and smoke.
- Eight new Blender animals that keep their hours and react to the party.
- Fixed FF-0's buried home rooms; old saves made inside one still load there.
- Silverdell on Medium: 185 fps average, 95 at the 1% low.
- Questions: the full moon date (day 5); frost from day 18; reference pictures for heron and owl. Missing models: fox, deer, dog, cat, horse, goat.

## FF-2: People with lives
- 76 people as data (`person.*`). No nameless townsfolk are left: the 42 extras are named valley people with days of their own.
- Each person has a home, work, household, 2–3 ties and 1–3 traits.
- Schedules change by weekday. Needs and nature (drink, prayer, graves, food, company) shape free time.
- Neighbours talk by tie and rivals argue. The watch sends drunks home, a body makes people step back, and a fight sends everyone indoors.
- Greetings and prices follow standing, memories, the Mark and the sale to Blackwood. Memories are saved.
- The journal's People tab lists everyone you've met.
- New IDs:
  - `person.*` ×76 and `schedule.*` ×42 (one per new person: the ids match the person slugs).
  - New schedule activity "away".
  - Memories: helped, saved-kin, stole, rude.
  - Yarn command `remember`.
- New text (all draft): tie words, greeting lines, meeting lines, journal lines, and the four new names Kit Varley, Dunstan Pole, Wenna Hollis and Ezra Coyle.
- Silverdell on Medium: 225 fps average, 62 at the 1% low.
- Version: Batch 13 builds 0.1.8, as `docs/systems/animations.md` says.

## FF-A: Animations for life (stand-ins until the Mixamo clips arrive)
- 87 life clips listed with stand-ins, and 15 kinds of use spot with enter, idle and exit clips.
- 155 use spots found from the furniture in 7 scenes, each on the NavMesh and facing the right way.
- Townsfolk take a free spot near where their day sends them, turn into it smoothly and play its clip. No two share a spot. Durgan works his anvil.
- New IDs:
  - `usespots.*` ×7 and `use.<scene>.<kind>-<n>` ×155.
  - `individual.hester-coombs`, `individual.gerta-stone`, `individual.old-hamm`.
  - `flag.mark-seen` and `bark.silverdell-mark-seen`.
- New text (all draft): the Mark-seen bark lines, the three individuals' descriptions, and the poses' "doing" phrases.
- FF-17 must wire the real Mixamo clips and remove the strike stand-in for hammering.
- Silverdell on Medium: 222 fps average, 67 at the 1% low.

## FF-3: Conversations with depth
- Every named Silverdell townsperson has an Ask-about menu: 57 people, 240 topics (31 people with 4–8 topics). Topics unlock as the story moves and as people warm to you.
- People open with what they think of you, from your reputation, what they remember and who is with you. Wren, Tobs and Vance sometimes chip in.
- 20 small favours, listed in a new **Errands** journal tab. Each pays a little and is remembered: people who were helped charge less and are warmer.
- Shopkeepers have a Talk button. Story people offer "Ask about something else" after their own talk.
- New IDs:
  - `topics.*` ×57, `topic.*` ×240.
  - `quest.favour-*` ×20 (the spec's `favour.*` IDs, renamed because quest IDs must start with `quest.`).
  - 41 `flag.*`.
  - `item.curio-lamp-tally`, `item.curio-brannoc-pick`, `item.food-cider-jug`.
- New text (all draft): every topic answer, aside, rumour, opinion and favour line.
- Gaps: no kitchen girl; no Ask-about for the story visitors or companions; the kind-errands notice is left for FF-10; the new speakers use the generic townsfolk portrait.

## FF-4: Things to do
- 35 activity spots in Silverdell and the chapel: herb patches, game runs, four fishing waters, the spoil-heap stones, seven shrines, candles, the bell, the memorial, the job board, Pike's counter, and the Lucky Strike's bar, dice, arm-wrestling and fiddler.
- Each spot opens a short talk with PF2e checks. Most can be used once a day.
- Old Bishop, the Deep Pool's great trout, can be hooked on a natural 20 and landed once.
- The memorial grows with the story: cairn, painted board, cut stone, and a last line that follows the ending.
- No activity pays better than the story (tested).
- New IDs and text: see FF-4's Result in TASKS.md. All text is draft.
- Gaps: jobs are narrated, not played (except the rat fight); the Avel isn't in the valley scene.

## FF-5: Living in the world
- Meals at the Lucky Strike, Sybil's pie stall and the Grey Company's cooking fire. A square meal gives temporary HP equal to level until the next rest.
- A bed at the Lucky Strike or a camp bunk gives +1 Perception until the next rest. Sleeping rough gives nothing.
- In the rain, anyone without a cloak looks soaked, and companions grumble. Dorcas Heron sells a hooded cloak.
- Shops keep hours, the chapel is barred at night, and a shift horn sounds at 6 and 14.
- Nothing is required. New IDs and text: see FF-5's Result in TASKS.md.


## FF-6: A world you can touch
- The notice board follows the story (the doc's 21 notices, by stage and by the party's deeds).
- The party can:
  - sit on benches and steps, lean at rails, and warm up at fires, where companions banter;
  - put out and relight street lamps;
  - push gates;
  - feed a stray dog, which then follows for a while;
  - drink at the well;
  - ring shop bells;
  - knock on doors. Homes are barred at night, and someone answers by their schedule.
- Shutters close in the rain. Three new books sit on the home shelves.
- Everything shows under Alt. New IDs and text: see FF-6's Result in TASKS.md.

## FF-7: The world remembers
- Silverdell changes with the story and the calendar (town states), remembers deeds (households, thanks, word of a thief), and the companions have 38 lines for places and pastimes, each said once.

### Reactivity map
| State or reaction | What you see or hear | Triggered by |
|---|---|---|
| `townstate.silverdell.mourning` | candles at the lychgate, chapel steps, memorial and Brannoc's cairn | stages A–B (until M4 starts) |
| `townstate.silverdell.funeral` | six mourners at the new graves, candles at each grave | day 2–8, Marasday, 10:00–15:00 (the first Marasday, day 8) |
| `townstate.silverdell.graves-flowered` | flowers between the graves | from day 9 |
| `townstate.silverdell.rook-posters` | the Ashen's boards at the chapel steps and the well | stages B–C, `flag.rook-arrived` |
| `townstate.silverdell.blackwood-diggings` | two Blackwood men-at-arms in Shack Lane | `flag.m4-vane-visited`, not `flag.m7-done`, 7:00–20:00 |
| `townstate.silverdell.night-before-company` | four Grey Company soldiers in the market lane | `flag.night-before-started`, not `flag.night-before-done` |
| `townstate.silverdell.after-council-glad` | the Lady's banners, a table of food, three glad townsfolk | stage E, `flag.m7-sale-cancelled` |
| `townstate.silverdell.after-council-sullen` | the tinker's pitch gone | stage E, not `flag.m7-sale-cancelled` |
| `townstate.silverdell.blackwood-sold` | Blackwood men at the guildhall and the market | stage E, `flag.m7-proof-blackwood` |
| `townstate.silverdell.frost` | hoarfrost patches on the green, graveyard and fields | from day 18, 5:00–9:00 |
| `townstate.silverdell.corvins-night` | candles on every new grave, the lychgate and the chapel steps | day 29 (1 Frostfall), 17:00–24:00 |
| The memorial (FF-4) | cairn, painted board, cut stone, a new line | story stage and gifts |
| Household doors | warm welcome / barred at any hour | the household's memories add up to +2 / −2 |
| Greetings | a person's own words for the deed they remember | memories with lines (saved, helped, stolen from, favours) |
| Word of a thief | wary greetings and street talk | `flag.theft-seen-day`, for 7 days |
| Dace Hollin, Durgan | thanks | `flag.m1-miner-saved`, `flag.m3-miners-saved` (int) |
| Companion lines (38) | Wren, Tobs or Vance remarks, once | the party near the line's place (and hours, flags) |
| Dice table | Wren refuses, then remarks on a big win; Tobs delights, mocks a caught cheat; Vance watches | `act.silverdell.dice`, `flag.dice-won-big`, `flag.dice-caught` |

New IDs: content type `TownStates` (11 `townstate.silverdell.*`), 38 `bark.wren.*` / `bark.tobs.*` / `bark.vance.*`, `bark.silverdell-thief-word`, `flag.dice-won-big`, memory `saved-them`, greeting `Wary`, wear kind `frost`. New text (draft): the states' reasons, the companion lines (from the doc), thief barks and wary lines, deed lines, household welcome and shut lines.

## FF-8: Presentation, closer to the people
- In conversation the camera eases in and leans toward the speaker (zoom and pan only, never turning) and eases back after.
- Passing lines are small bubbles over heads, up to 4 at once, never overlapping, cleared in conversation.
- Standing figures look about, shift their weight, hunch in rain, and warm their hands at fires (layered over the clip; no new clips).
- Faint footprints in wet ground and frost, fading.
- New IDs: none. New settings: `animation.idle` in settings.world-life. New asset: `Art/Resources/Prints/Footprint.mat`.

## FF-9: Sound and music with depth
- Five new ambience loops (town by night, fields, woods, riverside, mine hillside) built from sources already on the laptop; areas use them by place and by night.
- Night music is quieter; the graveyard has none on purpose.
- A wordless crowd murmur swells with the people near.
- Music, ambience and the crowd step back while someone speaks.
- New IDs: `audio.ambience.town-night`, `audio.ambience.fields`, `audio.ambience.woods`, `audio.ambience.riverside`, `audio.ambience.mine-hill`, `audio.place.crowd`, `settings.soundscape`. New area fields `ambienceNight`, `musicNight`.


## FF-10: Found stories
- Ten small stories in the valley with no quest marker, each a few props and one thing to click: the overturned flour cart, the snare line and hidden camp, Lark's den (only after she tells of it), the offerings at the Hoar Stone, Copley's slate in the fallen adit, the Banner lookout, the first-shift carving on a beech, Tinker the lost dog at the mine gate, the fox's earth, the surveyor's stakes. Listed with their ties in `docs/world-objects.md`.
- Each ties to a readable, a person's memory or topic, a reputation (Greenwardens), or an old FF flag (`flag.lost-dog-found` takes down the LOST notice).
- New type: found stories (`Data/FoundStories`, prefix `found.`; a kind of town state). New IDs: `found.overturned-cart`, `found.snare-line`, `found.lark-den`, `found.hoar-stone`, `found.gully-adit`, `found.banner-lookout`, `found.first-shift-beech`, `found.lost-dog`, `found.fox-earth`, `found.survey-stakes`; books `book.merrow-miller-letter`, `book.lark-letters`, `book.copley-slate`, `book.lookout-tally`; flags `flag.found-overturned-cart`, `flag.found-snare-line`, `flag.snares-reported`, `flag.found-lark-den-seen`, `flag.found-hoar-stone`, `flag.hoar-offering-left`, `flag.found-copley-slate`, `flag.copley-slate-given`, `flag.found-banner-lookout`, `flag.found-first-shift-beech`, `flag.found-fox-earth`, `flag.geese-cleared`, `flag.found-survey-stakes`; 12 topics (`topic.nicolas.the-cart`, `topic.nicolas.the-fox`, `topic.quince.the-fox`, `topic.rafe.your-snares`, `topic.ada.snares`, `topic.hamm.copley-slate`, `topic.tobin.copley-slate`, `topic.bodvar.the-beech`, `topic.hester.the-beech`, `topic.will.the-stakes`, `topic.thorne.the-stakes`, `topic.kell.hoar-stone`); barks `bark.wren.banner-lookout`, `bark.tobs.banner-lookout` (FF-7's two missing lines); memory kind `robbed` (-3); 8 talk unlock tags.
- New text (draft): `Dialogue/Town/Found.yarn`, the four books, ten examine lines, the topics.

## FF-11: Companions with their own lives
- Companions waiting at camp live in Silverdell on their own schedules (Wren at the camp and the graveyard, Tobs at the Diggings, the market and the dice table, Vance at the chapel records, the hillside and the inn); click to talk or bring them along on the spot.
- Low approval keeps a companion away from the party; Tobs hides while Rook is in town; companions out in the valley who see a theft react through approval.
- New IDs: `settings.companion-lives`; Yarn nodes `World_Wren`, `World_Tobs`, `World_Vance`; Yarn command `join_from_world`.
- New text (draft): `Dialogue/Companions/World.yarn`, the schedule "where" words.

## FF-12: Camp and rest scenes
- "Rest 8 hours" now opens a short camp scene first. The party gathers at the nearest fire and sits in a ring facing it: the Grey Company's fire, the Lucky Strike's hearth, or, out in the field, a fire they light themselves. A short Yarn scene follows:
  - cook what's in the pot (the meal is eaten hot on waking, so being well fed lasts the next day);
  - choose who takes the first watch (the companion you trust gets +1 approval);
  - tend wounds first (the usual Treat Wounds by your best healer);
  - then one camp conversation, if one is due.
- "Just sleep" skips the evening. After the scene the usual rest fade, clock and dreams follow.
- 24 camp conversations in data. They unlock by story step (first night out, after the Deep Works, before the council), by approval (a talk with Wren only at Loyal, a strained one when approval falls to Uneasy) and by what happened that day (a fight won, a theft seen). Pairs test each other (Wren and Tobs, Wren and Vance, Tobs and Vance, all three). Every talk has choices that move approval. There is no romance.
- New IDs:
  - `settings.camp`, `flag.fought-day`, and 24 `banter.camp-*`.
  - Banter trigger `camp`, with new banter fields `todayFlags` and `maxApproval`.
  - Yarn nodes `Camp_Scene`, `Camp_Sleep` and 24 `Camp_*` talks.
  - Yarn commands `camp_cook`, `camp_watch`, `camp_tend`, `camp_talk_played`, `camp_sleep`; functions `camp_kind`, `camp_talk`.
- New text (draft): `Dialogue/Camp/Camp.yarn`.
- Placeholder: until real sitting clips arrive, the party kneels at the fire.

## FF-13: Who you are matters
- Dialogue options now depend on who the player character is: ancestry, background, class, saint, or how far the Mark shows.
  - In Yarn, the condition is `pc_is("<id>")` and the option is tagged `#pc:<id>`. The game shows a small tag before the option, made from the item's own name ("[Dwarf]", "[Miner]", "[Cleric]", "[The Mark]").
  - Townsfolk topics take a new `identity` field, so a topic opens only for that character.
- 59 tagged options in all. Every background, release ancestry and player class has at least 3. There are 2 for clerics of St. Wendel and 2 for the Mark at stage 2.
  - 53 are townsfolk topics. Examples: a dwarf talks Compact business with Brunna; a miner hears from Hester Coombs where Jory kept his spare lamp; a cleric blesses Lettice Ashworth's sons; a sorcerer hears about the Collegium licence from Brother Kell; a scholar reads the assay with Master Brack.
  - 6 are on the main quest (M2): a veteran or a fighter gets Captain Hale's escort for ten crowns; a street urchin or a merchant gets Hettie's gossip with no check; a minor noble or a merchant opens Penn with no check.
  - Effects: a check skipped, a price lowered, information, a story flag, or a memory that warms the person.
- Fixed in passing: FF-10's 12 found-story topics were in the data but missing from `AskAbout.yarn`, so they never showed in game. The FF-13 generator now adds every missing topic, and a test checks that every topic can be asked.
- New IDs: Yarn function `pc_is`; 53 `topic.*` identity topics; 9 flags `flag.ff13-*` (coombs-lamp, assay-read, powder-mixed, drain-known, raven-badge, herb-names, raven-ring, grey-horse, dowsing).
- New text (draft): the identity topic lines in `Data/Topics`, and 6 options in `M2.yarn` (line IDs `ff13_*`).
- Not done: the world-building chat's identity doc hasn't arrived, so all of this is drafted per rule 4. Heritages are supported but have no options yet. Favour options are left for that doc.

## FF-14: Every shop and key building enterable
- The party can now walk into 16 rooms:
  - shops: the smithy, Hesketh's Wares, the back rooms of Pratt's and Pike's stalls, the assay house, the mill bakehouse
  - halls: the Compact hall, the guardhouse, the chapel vestry and stores
  - the manor: hall, study and kitchen. The study and kitchen open from the hall. Lady Thorne's private rooms are a locked door.
  - the Lucky Strike's rooms upstairs, and the Larch and Thatcher homes
- Rooms are data (`Data/Interiors/interiors.silverdell.json`, new content type "Interiors"), with:
  - door, keeper, hours and closed line
  - walls, floor and heat
  - furnishings by DD-7 rules (the reasons are in `docs/world-objects.md`)
- `GreyboxBuilder.PlaceInteriors` (menu Crpg/World/Place Interiors) builds the rooms off to the east, like DD-10's homes, then bakes the NavMesh again. Batch12Rebuild now runs it too.
- Shut doors say why: out of hours (the closed line), or locked for good. Each room counts as the district outside its door, so the HUD and resting match the street.
- Owned things (DD-5): Agna's tincture box, the Compact strongbox, Lady Thorne's writing box, the vestry alms box.
- New IDs: content type `interiors`; `interiors.silverdell`; 17 `room.*` IDs; 4 `wo.silverdell.*` containers; routine spots `room.<id>.inside`.
- New text (draft): the room names and closed lines.
- Models: none made. Every piece is from the existing sets, and there are no placeholders.
- Not done:
  - Nobody's schedule brings them indoors yet; the spots are ready.
  - Rooms load with the town, not as additive scenes. They cost nothing to enter, but they always count toward the town's draw budget (checked in the FF-18 perf run).

## FF-15: Market day and town events
- New content type "Events" (`Data/Events`, `TownEventData`). An event is a town state plus five things:
  - **gatherings:** who goes where. Who is "all", a person ID, `tag:<trait>` or `role:<word>`. A gathering only takes free time, unless it is `overWork`.
  - **music** near it
  - a **food price** factor
  - **barks** (bark sets that require the event's on-flag)
  - an optional **pickpocket**
- The town state director keeps each event's on-flag in step and hands the events to the townsfolk's day (`TownPeople.Now`).
- The 7 events:
  - market day: Wendelsday, 7:00–16:00
  - the burying: day 8, 11:00–14:00
  - dice night: Isoldesday, 19:00–24:00
  - Grey Company drill: Aldricsday, 8:00–11:00
  - Compact moot: Corvinsday, 18:00–21:00
  - wedding feast: day 13, 14:00–22:00
  - Wendel's Day: day 348, so it never comes in the first release
- The pickpocket uses PF2e Steal: Thievery +7 against the Perception DC of the easiest mark in the party, checked on AoN Remaster. On a success he takes 10% of the purse (at most 300 copper). On a failure he's caught and keeps away.
- New IDs:
  - 7 `event.silverdell.*`
  - 7 `flag.event-*`, plus `flag.pickpocket-day` and `flag.pickpocket-caught`
  - 7 `bark.event-*`
  - vignettes `vignette.event.*`
- New text (draft): the event names, descriptions and whys; the barks; the pickpocket's two lines.
- Changed: miners' schedules still say they work on Wendelsday, so the market-day gathering takes them off work (the calendar says it's their day off).
- Assumptions for the owner: dice night, drill and moot are on draft weekdays. The wedding is between two unnamed Diggings families. Wendel's Day's party day assumes 30-day months.

## FF-16: Weather, light and the world in combat
- New settings section `combatWorld` (`settings.combat-world`): weather distances, the wind penalty and threshold, torch rules, sheltered areas, and 6 kinds of things (barrel, cart, lamp, brazier, stall, sluice).
- New content type "CombatProps" (`Data/CombatProps`, `CombatPropSetData`): 13 things in Silverdell, Road_BurntMill, Mine_UpperWorkings and Mine_DeepWorks.
- Fog conceals beyond 30 ft, a downpour beyond 60 ft; strong wind −2 to ranged weapon attacks; rain and wind put out a torch in hand. None of it in the mine, indoors or under a roof.
- Hover preview for every thing; the AI uses barrels, lanterns and braziers when it catches the party and not its own.
- New IDs: `settings.combat-world`; `combatprops.silverdell`, `combatprops.road-burnt-mill`, `combatprops.mine-upper-workings`, `combatprops.mine-deep-works`; 13 `prop.*` (e.g. `prop.silverdell.duel-lamp`, `prop.mine-deep.gallery-sluice`); action IDs `action.prop:<prop id>`.
- New text (draft): the 6 action names, the 13 thing names and their whys, the weather lines in the log ("The weather: fog: anyone farther than 30 ft is concealed"), the torch lines ("The rain puts out X's torch."), the preview and result lines.
- Placeholder: `PH_sluice_gate` (MQ-10). Queued: fallen states for stall, lantern and brazier (MQ-11).
- Rulings for the owner (no numbers on AoN): the concealment distances, the wind penalty, and the push-a-thing action (built from Shove; no rule covers pushing an object into a creature).


## FF-17: Performance and polish pass
### fps (1920×1080, vsync off, D3D11, RTX 4050 laptop; Medium; three hours and rain)
| Place | 08:00 avg / 1% low | 14:00 | 21:00 | Rain 14:00 |
|---|---|---|---|---|
| The Deepdelve Gate | 279 / 89 | 266 / 86 | 266 / 72 | 267 / 87 |
| The Deepdelve Gate: The Deep Gallery | 292 / 177 | 276 / 162 | 278 / 165 | 278 / 164 |
| The Chapel of St. Wendel | 348 / 143 | 339 / 135 | 339 / 131 | 343 / 134 |
| Silverdell | 192 / 92 | 193 / 93 | 202 / 95 | 189 / 89 |
| Silverdell: Old Dell's Fields | 196 / 98 | 194 / 96 | 202 / 104 | 193 / 94 |
| Silverdell: The Dellwood | 204 / 49 | 194 / 42 | 202 / 47 | 201 / 48 |
| Silverdell: The Mine Hill | 249 / 101 | 234 / 95 | 232 / 89 | 247 / 99 |
| Silverdell: The Diggings | 133 / 74 | 130 / 74 | 165 / 64 | 131 / 71 |
| Silverdell: Old Dell | 219 / 106 | 215 / 105 | 224 / 122 | 208 / 89 |
| Silverdell: The Silverrun | 226 / 122 | 224 / 125 | 225 / 119 | 222 / 110 |
| The Upper Workings | 271 / 161 | 267 / 161 | 300 / 73 | 269 / 156 |
| The Deep Works | 283 / 176 | 316 / 89 | 316 / 82 | 282 / 177 |
| The Breach | 278 / 170 | 296 / 57 | 299 / 55 | 280 / 170 |
| The Burnt Mill | 261 / 116 | 252 / 56 | 250 / 56 | 254 / 116 |

Low and High are in `docs/perf/ff17-fps.md`. Fixed: a once-a-second hitch in Silverdell (the registry sorted everything on every settings lookup; every townsperson thought on the same frame); 1% lows there rose by about 40 fps. Left: one 150 ms frame when the probe switches from High to Medium in three places (the switch, not play).

### Soak (2 hours, Silverdell)
0 errors, 7 quicksaves, 5 game days, weather cycling every 5 minutes. Memory from minute 10 to the end: managed +8.6% (35 → 38 MB), Unity total −0.1% (about 1,020 MB). Passes the 10% limit. `docs/perf/ff17-soak.md`.

### Other
- Grounding: set dressing and world objects 0 problems; 3 small floaters settled in the valley; the check no longer calls posts set into the ground "floating".
- New: `-perfhours`, `-perfareas`, `-perfquick` for the probe; `-soaktest [minutes] [path]`; people settings `checkSecondsNear` 1, `checkSecondsFar` 3, `nearMetres` 40.
- Fixed from FF-15: 8 flags' bool defaults; the audio test allows the silent graveyard.
- Not done: Mixamo clips (`_incoming` empty).

