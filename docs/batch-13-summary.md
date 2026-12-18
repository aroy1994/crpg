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
