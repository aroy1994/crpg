# Batch 10 summary: story fixes, The Night Before, audio, creatures and effects, hero models, town map, rules content, build 0.1.4

Written 2026-12-14, end of Batch 10 (BB-1 to BB-9). Every BB task is `[x]`. One part of BB-5 was skipped (the elf herbalist: no model file arrived).

## In short

- **Build 0.1.4** is in `C:\Users\antho\CRPG\Builds\` (folder and zip, 805 MB zipped) with README, licences and Credits.
- **Playtest copy:** `C:\Users\antho\CRPG-Playtest\0.1.4\`, with a new desktop shortcut **"CRPG 0.1.4 playtest"**. The 0.1.2 and 0.1.3 folders and shortcuts were not touched. A `PLAYTEST.txt` in the folder says what is new and what to look at.
- **Tests:** EditMode 1,933 passed, 0 failed. PlayMode in the editor 232: 158 passed, 0 failed, 74 skipped (they need a screen or the built player). Built player: smoke test passed; 23 of 23 built-player tests passed.
- **fps was not measured for 0.1.4.** The owner's 0.1.3 playtest window was open the whole time (since 21:01), and the rule is to measure only when no other copy runs. The 0.1.3 numbers are the last valid ones (`docs/batch-9-summary.md`). To measure later: run `Crpg.exe -perftest <file> -screen-width 1920 -screen-height 1080 -saveRoot <test folder>` on the unzipped build.
- **Nobody has listened to the audio or watched the new motion and effects play.** They were checked by tests, measurements and still pictures only.

## What changed, by task

| Task | What it did |
|---|---|
| BB-1 Story fixes | The council warns before the choice; Blackwood's letter; the unsigned note left in the pack after a rest; the last card and "Return to Silverdell"; eight end-screen lines; Religion checks named in dialogue. |
| BB-2 The Night Before | A night raid on the witnesses and the evidence chest in Lady Thorne's yard, on the first rest after the Breach. Allies and witnesses stand there only if earned. Raiders drag witnesses off rather than kill; each one lost costs proof at the council. The player can sell out at the door instead. |
| BB-3 Audio | Every sound cue filled (142 clips, CC0 sources): footsteps by surface, place sounds, creature sounds, spell sounds by element, event chimes, button sounds, two new music mixes, and the five-line voice test. |
| BB-4 Creatures and effects | Unrigged creatures move by code (six styles); vermin got simple stand-in bodies; spell effects are chosen from the spell's shape and damage type. |
| BB-5 Characters | The hero can use a Meshy model as their body (12 bodies over four ancestries), with clothes tints; portraits follow. Elf herbalist skipped. |
| BB-6 Town map | The map (M) in every story area, with places, exits, the party and objective pins; an objective marker on the compass and at the screen edge. |
| BB-7 Rules content | 4 spells and 14 feats made to work; reaction spells, Aid, and two bug fixes (heal against undead, harm against the living). |
| BB-8 Small items | Counters for Mark offers accepted and refused. |
| BB-9 Build | 0.1.4, checks, this summary, the playtest copy. |

The details, and what was and wasn't checked, are in each task's Result in `TASKS.md`.

## Build 0.1.4: checks

- **Smoke test** (on a test data folder, never the owner's): content loads (3,108 items), Quick Start, arrival in Silverdell, developer switch off, walk to the mine, a fight won, quicksave, back to the menu, Continue loads the save. Passed.
- **Built-player tests: 23 of 23 passed.** The usual playtest fixtures (15), the two new map tests (M key, clicking a pin), the four night-raid tests, and the two BB-1 story tests. One of those plays the council to the end screen, the last card and "Return to Silverdell" (the dream, then morning in town).
- **Not literally "a new game to the end screen" in one run.** No test plays the whole story from New Game in the built player; the council test starts from a prepared party just before the council. The home-made-character journey test plays a new character from creation to the chapel with saves on the way.
- Scenes were rebuilt and the maps re-baked after the last scene change (0 unresolved objective links; 922 KB of pictures).

## fps per scene

Not measured for 0.1.4 (see "In short"). What changed that could cost frames: twelve hero models are now referenced by every story scene (their textures load everywhere), more particle effects in fights, and about 30 looping place sounds in town. The 0.1.3 figures on Medium were 174 fps or more in every scene.

## Audio: what fills each cue

The full table, one row per cue with its source and measured loudness, is in `docs/audio/needs.md`. By family:

| Family | Cues | Filled from |
|---|---|---|
| Music: title, town day and dusk, Lucky Strike, mine, combat, severe combat, victory | 8 | The owner's Asset Store packs (unchanged) |
| Music: the Breach, the dream | 2 | New mixes of CC0 ambient tracks (Paul Wortmann, kindland) |
| Ambience: town, tavern, road, mine, chapel, Breach | 6 | CC0 field recordings and script-made wind and tones |
| Place sounds: fire, forge, market, river, tavern door, torch, ward stone | 7 | CC0 loops (PagDev, pro-sensory, Kenney) and script-made hum |
| Footsteps: stone, wood, dirt | 3 (15 clips) | Kenney Impact Sounds |
| Weapons and bodies: hit, critical, miss, shield block, bow shot, body fall | 6 | artisticdude RPG Sound Pack, Kenney |
| Spells: cast, and one cue per damage type (acid, cold, electricity, fire, force, mental, poison, sonic, vitality, void), heal | 12 | artisticdude, rubberduck, Kenney, PagDev |
| Creatures: rat, crawler, ooze, ghost, Touched, human | 6 | rubberduck creature pack, qubodup, Kenney |
| World and events: door, door open, lock, chest, loot, coins, trap found, quest updated, quest done, level up, hero point, library add, rest, morning, the Mark's whisper | 15 | Kenney RPG Audio, rubberduck, artisticdude |
| Interface: click, hover, open, close, error | 5 | Kenney Interface and Impact Sounds |
| Voice test | 5 | Kokoro-82M text-to-speech (Apache 2.0) |

Stand-ins a better source would improve: the bow shot, the rat, and the missing crowd murmur in the market and the tavern. Two free Asset Store packs would help ("FREE Fantasy Medieval Combat", "Medieval Archery Combat"); only the owner can import them.

## The voice test: how to try it

1. Start the game, open **Options > Audio**, and tick **"Voiced lines (experimental)"**. It is off by default.
2. Start a **new game**: the opening narration ("The track to the Deepdelve climbs…") is spoken.
3. The other four lines: Wren in her quest (C1, "Forty-one names…"), Tobs and Vance in banter (in the Deep Works and the Breach), and Inquisitor Rook in M2 ("I've seen a great many burns…").

The voice is Kokoro-82M, a free text-to-speech model. Lines are matched by speaker and exact words, so rewording one silences it.

## Creatures: rigged, code-driven or placeholder

| Creature | Body | Movement |
|---|---|---|
| Every human enemy and ally (Hollow Banners, Blackwood men, Grey Company, watch, miners, Harrow's raiders, Vettel) | Meshy model, rigged | Real animation |
| Captain Edwin Harrow | Grey stand-in figure | Real animation on a placeholder: **needs a model** |
| Stood-Up, Touched Horror, Sump Slime | Blender figure | Code: lurch, scuttle, ooze |
| Vigil Warden, Sentinel, Ward-Wraith | Blender figure, ghost look | Code: drift, fades on death |
| Ward-Frame, The Hands | Blender figure (one piece) | Code: rigid; "falls apart" is faked |
| Tunnel Rat, Touched Rat | **Placeholder** built from simple shapes | Code: scuttle |
| Rubble Crawler, Touched Crawler, Sluggard | **Placeholder** | Code: scuttle |
| Gallery Bat, Hollowling | **Placeholder** | Code: flutter |
| Shaft Spider | **Placeholder** | Code: scuttle |

## Rules content (BB-7): counts

Data files still marked "needs engine support":

| | Before | After | Of |
|---|---|---|---|
| Spells | 316 | 312 | 495 |
| Feats | 461 | 447 | 532 |
| Items | 718 | 718 | 1,010 |

In the level 1 to 3 scope: spells not modelled 34 -> 30 of 210; feats working 62 -> 76 of 188. Every number was checked on the Archives of Nethys (Remaster).

## The hero's bodies (BB-5)

| Ancestry | Bodies | Missing |
|---|---|---|
| Human | 7 (four men, three women) | Nobody dressed for adventure |
| Dwarf | 2 (men) | A dwarf woman |
| Elf | 1 (a man) | More elves, an elf woman |
| Halfling | 2 (men) | A halfling woman |

The hero's hands are empty, and hair cannot be tinted.

## Things to know

- **Saves.** Format version unchanged. A save made in 0.1.4 carries one new optional field, so it may not open in 0.1.3 or 0.1.2. Older saves open in 0.1.4.
- **Git LFS:** by my count roughly 35 MB of the free 1 GB is left (please check on GitHub). Batch 11's new textures stay out of Git as before, but screenshots and baked maps still count.
- A new folder outside the project, `C:\Users\antho\CRPG-audio-extra\` (about 37 MB), holds the original CC0 audio downloads.
- The council's choices-and-flags document (`docs/story/choices-and-flags.md`) was not regenerated after BB-2.
- Playtest findings were not fixed in this batch, as instructed.

## Questions for the owner

What is built is in brackets after each question.

### BB-1 Story fixes for release 1
**Questions for the owner (default built):**
1. Where does the "forgeries" line sit in R20a–c? (Its own paragraph after the first.)
  2. Which places count as "a rest in Silverdell"? (The Lucky Strike and the Grey Company camp.)
  3. Should the note open by itself after the rest, or only sit in the pack with the toast? (Opens by itself, once.)
  4. Should Father Tobin raise the note on each visit until the sign is named? (Yes.)
  5. Religion DC: the plain level DC with no rarity adjustment? (Yes.)
  6. The affliction is still called "Giant Centipede Venom" where a creature's bite shows it; only the shop item was renamed, as the spec said. Rename that too?
  7. Should "Return to Silverdell" move the party, for example to the inn? (No: they wake on the green.)
  8. The eight end lines, the nine "what it adds" notes, the warning's wording and the morning hint are mine. Change any?
  9. The dream now plays after the end screen, not before it, as the spec says. OK?
  10. A player with autosave switched off who leaves to the menu from the end screen has no save of the ending. Force a save there anyway? (No: with autosave off nothing is saved there.)

### BB-2 "The Night Before" set piece
1. Does "S4 done well" mean recruited or scattered? [Either brings the Grey Company.]
2. Should the raid wait for the Breach to be finished? [Yes.]
3. Allies make the fight easier by sending raiders away, 120/100/80 XP. [Built.] Or should the raid stay Severe and the allies just help?
4. Wren's reaction: one line that night, her full reaction at the council. [Built.]
5. After changing your mind at the door you can still sell at the council. [Built.]
6. The door sale pays for the proof as it stood; the penalties come at the council. [Built.]
7. A hired captain leads if Harrow is already gone. [Built.]
8. Tobs is a witness only if he waits at the camp; if taken he is found at dawn and won't testify. [Built.]
9. Ada Moss uses the Watch Officer block (level 3). [Built.]
10. The unsigned note (BB-1) is now left after the raid, not on the raid night. [Built.]
11. Harrow needs a model (plain coat, no colours).

### BB-3 Audio
1. Import "FREE Fantasy Medieval Combat" and "Medieval Archery Combat" from the Asset Store for sword and bow sounds? [CC0 stand-ins for now.]
2. Add `#line` tags to voiced lines so rewording doesn't silence them? [No.]
3. Is a market with no crowd voices all right for now? [Yes.]
4. Touched rats and crawlers use the frost crackle, not the animal sound. [Built.]
5. Forge and market are silent at night. [Built.]
6. Enemy footsteps at 0.8, animals silent. [Built.]
7. A hover tick on every button, quiet (0.35). [Built.] Too busy?
8. Keep `CRPG-audio-extra` as a separate folder, or move it into `CRPG-audio-incoming`? [Separate.]

### BB-4 Creatures and effects
1. Stand-in bodies for vermin instead of capsules until real models come? [Yes.]
2. The Sluggard as a fat crawler, the Hollowling as a small bat with a sting? [Built that way from the lore lines.]
3. Colours: void = shadow, mental = rose, force = silver; cold and electricity are both icy blue. Is blue also reserved for wards?
4. Spirits that are not Touched get ward motes. [Built.]
5. Single-target spells with a save show a thin beam. [Built.]
6. Ward-Frame and The Hands are single meshes, so "falls apart" is faked; real parts need a Blender re-export. Worth doing?
7. No rigged rat: make one with Meshy's four-legged rig?

### BB-5 Characters: elf herbalist, hero models in creation, portraits
1. The halfling "innkeeper" body is also Barnaby Crook, and the dwarf "smith" is the man in the Ironvein Smithy: a hero can meet their double. [Offered, or halflings and dwarves would have one body each.]
2. Should the four Quick Start heroes get model bodies? [No.]
3. With models available, should the old Slender/Average/Broad figure still be offered? [No.]
4. Should choosing a model body switch the portrait to "from your appearance" by itself? [No.]
5. Weapons in the hero's hands need a small prop system at run time. Build it? [Not built.]
6. Send an elf herbalist model for Agna Pike, and women for dwarf, elf and halfling heroes?

### BB-6 Town map and objective marker
**Questions for the owner (default built):**
1. North up, or turned to match the camera's view? (North up.)
  2. Should the marker show in combat? (No.)
  3. Follow the main quest when the player has chosen nothing? (Yes, then the newest quest.)
  4. Is "no map" right for the chapel? (Yes, with a one-line reason.)
  5. Should the opening have a map? (Yes, a floor plan.)
  6. Add named places to the mine levels and the Burnt Mill road? (None yet; that means adding hover names in the scene builders.)
  7. Should people or stalls show on the town map? (People hidden; buildings and stalls kept.)
  8. Fog of war or "discovered" places? (None; the whole map shows from the start.)

### BB-7 Rules content for levels 1–3 (cut short if time runs out)
1. Reaction spells cast themselves, no prompt. Protector's Sacrifice fires only when the hit is at least as big as what it would move, or would drop the ally, and the cleric can afford it; it spends a Focus Point. [Built.] Or ask each time?
2. Aid is a one-action button: ally within 30 ft, rolled at once against DC 15, uses your reaction, helps that ally's next attack roll only. [Built.] The tabletop rule has you prepare, then react.
3. Heal now gives undead a save on every version. [Built: the rule.]
4. Communal Healing picks the most wounded ally by itself. [Built.]
5. The three Lore feats give their two skills and the Lore; no replacement if already trained. [Built.]
6. Intimidating Prowess applies to every Intimidation check. [Built.]
7. Blood Vendetta's weakness lasts one minute (the rule ties it to the bleed). [Simplified.]

### BB-8 Small owner items
should the two rite choices (S3, M6) and Kell's "[The Mark]" line count as offers? [Kell's does, the rites don't.]

## For the Decisions Log

- **BB-1:** readables can take `{player}` and an alternate text on a flag; Yarn options can carry `#check:<skill>:level`; "left in your pack after a rest" notes are data (`settings.rest-notes.json`); quests carry a `beforeNoReturn` note; Yarn commands `before_council` and `autosave_now`.
- **BB-2:** encounter creatures can be weak or elite in data; witnesses are taken, never attacked; Harrow cannot die in this fight; the unsigned note follows the raid.
- **BB-3:** audio sources are CC0 or the owner's packs only; loudness targets -18/-24/-16 LUFS; voiced lines are an off-by-default experiment.
- **BB-4:** unrigged creatures are animated by code from a `motion` style; spell effects are chosen from data (shape and damage type), never per spell; violet stays reserved for the Mark.
- **BB-5:** new content type `Bodies`; body IDs `body.model.<slug>` are permanent; `appearance.clothingTint` added to builds and saves; painted hero portraits are named `portrait.body.model.<slug>`.
- **BB-6:** the map is north-up with the party arrow showing facing; the main quest is followed by default; the marker is hidden in combat; the chapel has no map.
- **BB-7:** reaction spells are automatic; Aid is a combat action; heal-versus-undead save fix; harm double-damage fix.
- **BB-8:** Mark offers are counted in two global flags; a Mark choice in Yarn must carry the "[The Mark]" label to be counted.
