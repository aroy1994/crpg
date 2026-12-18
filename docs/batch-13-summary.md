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
