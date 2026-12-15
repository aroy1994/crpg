# Batch 10: story fixes, "The Night Before", audio, creatures and effects, characters, town map, rules content, build 0.1.4

**Written by the PM, 2026-12-14. Owner (17:42): merge old Batches 10 and 11 and the audio into one batch, and don't wait for the owner's playtest.** Runs straight after Batch 9 (AA-4 `[x]` or `[!]`). Tasks BB-1 to BB-9, in order. **About 25–35 hours (two to three nights, running straight through).** The new art style is **Batch 11** and is not in this batch: keep the current look everywhere.

**Run rules:** the "Overnight rules" in `docs/systems/overnight-1.md`: no waiting for an OK, no stopping to ask, "Questions for the owner" in each Result, push after every task, `[!]` and move on if blocked. **Batch 9's playtest rules still apply:** never write to `C:\Users\antho\CRPG-Playtest\` or the owner's saves, portraits, options or logs; built-player tests use their own data folder; close only processes you started; measure fps only when no other `Crpg.exe` is running. If you run long, finish the current task, push, and carry on; BB-7 (rules content) is the one to cut short if time runs out.

**Owner decisions this builds (Core - Decisions Log, 2026-12-14):** "Story review decisions" 1–4, 12, 13; "W19" items 2 and 13; "Audio for 1.0" (free only, no voice acting except the opt-in test); "AI voice test"; Batch 8's and Batch 9's "Questions for the owner" keep their built defaults unless listed below. **Owner playtest notes go to a later fix batch.**

**Texts:** all new letters and notes are in `docs/world/readables.md` (R19–R22). Use them word for word. `{player}` is the player character's name. The Prisoner's true name never appears.

---

## BB-1 Story fixes for release 1

1. **Blackwood's voice** (Readables R19–R21):
   - **R19** `readable.blackwood-purse-letter` comes with Sir Garrick Vane's coin in M4 (whether or not the player takes the coin, the letter is offered; it lands in the Library).
   - **R20a–d** `readable.blackwood-council-*`: read aloud at the M7 council, the version matching the proof choice; for proof strength 0–1 add the "forgeries" line to a, b and c as the text says. Show it as a readable card, then continue the council.
   - **R21** `readable.blackwood-last-card`: the end screen's last card, before the epilogue dream, every ending.
2. **The end screen** gains two lines:
   - **The grant of Lowmere** from whoever got the proof. **Lowmere is one of Lady Thorne's manors, burned in 783 and empty since, and pledged against her debts, so every patron grants it through her paper** (world-building default, awaiting the owner's yes; build it): Lady Thorne grants it outright for service; the Church, having bought her paper, grants it as Church tenancy for a tithe; House Fennimore, holding the pledge, grants it on a mortgage; Blackwood, having bought her paper through Vane, grants it for the Raven's due. Set `flag.lowmere-granted` (true) and keep `flag.proof-given-to`. Write one short line per ending in the end screen's existing voice. Keep these four lines in one data file so the wording can change without code.
   - **Lady Thorne's debts:** Thorne: the rallied lords cover them for a year · the Bishop: the Church buys her paper · the bank: Fennimore holds it and calls it fair · Blackwood: he holds her paper now. One line each.
3. **The Crowned Circle note (R22, version A)** `readable.circle-note`: appears in the player's pack after the first completed rest in Silverdell once M6 is done; a one-time toast "Something has been left in your pack." A Religion check (DC by the level table) or asking Father Tobin names the sign as St. Morwen's; nothing more. If `book.unsigned-note` is placed anywhere, remove the placement.
4. **Point of no return:** before the M7 council starts, a dialog lists unfinished side and companion quests and, for each, what it would add (for example "Proof: +1 if finished"). Choices: "Go to the council" or "Not yet". Autosave before it.
5. **After the end screen:** check whether play can continue. If it can't, add "Return to Silverdell" after the end screen: the player wakes in Silverdell the next morning with every M7 result in place; C1 and unfinished side quests can still be finished; nothing undoes the ending. Add a test.
6. **Small W19 fixes:** S1's dialogue and `readable.powder-bill` (R11) must agree with "Pratt, a licensed Compact seller, sold four kegs of war-surplus army powder off the books to Jem Tarrow" (R11's text in `readables.md` is the source; only change Yarn lines that contradict it). `merchant.chapel-stores`: the keeper is "an unnamed lay sister", not Sister Maud. Rename the shop item "Giant Centipede Venom" to "Rubble Crawler Venom" (display name only; keep the ID). `book.saints-primer`'s reward is +1 Recall Knowledge about ward-wraiths (check Z-5 built it that way).

7. **W20 fixes (owner, 2026-12-14, 18:49):**
   - **Hollowling text:** in `creature.touched-hollowling`, cut the last sentence of "Whispered Bargain" ("If the target dies within that hour, its soul is forfeit."). Soul-taking starts in release 2 (W19 item 11). Text only; stats unchanged.
   - **Bestiary facts to match the stats:** update the `loreFacts` of the creatures below to the approved Bestiary entries (repo `docs/world/bestiary-lore.md` once the PM syncs it; if it isn't synced yet, use "Lore - PM Review of World Drafts 2026-12-14", Part A items 17–18): sump slime, Mags Vettel, Edwin Harrow, hollowling, sluggard, the Stood-Up, the ward-frame. **Touched rat** (round-2 review, owner 20:06): facts become (1) "Cold doesn't hurt them." (2) "Their bite can carry a wasting fever; see a healer after." (3) unchanged. Display names stay as built ("Sump Slime", "Ward-Frame", "Stood-Up").

**Tests:** each letter appears in the right place; the end-screen lines for all four endings; the note after the right rest; the point-of-no-return list; returning to Silverdell after the end.

## BB-2 "The Night Before" (set-piece fight)

The night before the M7 council, Captain Edwin Harrow's men come for the evidence and the witnesses.
- **Where:** Silverdell at night, round the place where the evidence and witnesses are kept (Lady Thorne's manor yard, or the chapel if the manor has no fightable space; pick what the scene supports and say which).
- **Trigger:** the first rest in Silverdell after the player has the evidence (end of M5 or M6, whichever the flags use) and before the council; a short scene first ("Riders on the Ravensmoor road. No lanterns."), then the fight. Autosave before.
- **Enemies: unbadged hirelings, not Blackwood soldiers** (so Blackwood keeps his deniability; an open raid by his men would give the Free Lords a war). Harrow (`creature.edwin-harrow`) in a plain coat, with Hollow Banner thugs and archers and hired swords using the man-at-arms stat block **without** the raven livery. **The tell:** after the fight one of them has dropped a silver-raven badge (a small readable/loot item, `item.dropped-raven-badge`); Wren or Lady Thorne remarks on it. Enemies are **severe** for a level-3 party (GM Core XP budget), adjusted down for each ally group present.
- **Allies, each only if earned** (side `ally`, AI-run, no XP): the Grey Company (S4 done well, or Captain Hale Friendly or better), Compact miners (at least one trapped miner saved in M3), the town watch under Sergeant Ada Moss (Lady Thorne Friendly or better), Bea Holloway's band (recruited in S4).
- **Witnesses:** each witness the player has secured (Vettel alive and in custody, Tobs if he's to testify, a saved miner, Jem Tarrow if confessed, Bea Holloway if recruited) stands in the fight as a non-combatant. **One lost witness = one point of proof strength lost.** The evidence chest is a target too: if Harrow's men carry it off, Penn's ledger point is lost.
- **Harrow:** if he is reduced to low HP he flees (he must survive for C1 and M7). If Wren is in the party she gets one bark when she sees him.
- **"Sell to Blackwood" path:** if the player has already agreed to sell the proof (or chooses to at the scene's start), a choice: open the door to Harrow's men (no fight; the witnesses are taken; Wren reacts per the existing rules) or change their mind at the door (the fight runs as above, and the sale is off).
- Flags: `flag.night-before-fought`, `flag.night-before-witnesses-lost` (count).

**Tests:** ally groups appear only when earned; losing a witness lowers proof strength by one; Harrow survives; the sell path's two branches.

## BB-3 Audio (from the former Batch 9b)

**How audio works** (`docs/audio/needs.md`): every sound is a cue (`Assets/_Project/Data/Audio/audio.*.json`) with a list of clips. 38 cues; 8 filled (music), **30 silent**. Volumes go through `GameMixer.mixer` (Master, Music, Effects, Voice, Ambient).

**Sources:**
1. `C:\Users\antho\CRPG-audio-incoming\` (a side session downloaded these on 2026-12-14; each subfolder has `SOURCE.txt`): Kenney RPG Audio, artisticdude's RPG Sound Pack, yd's Dungeon Ambience, Paul Wortmann's Dark Cavern Ambient, kindland's Forgotten tomb ambience. Re-check each is CC0. If missing, download from: https://kenney.nl/assets/rpg-audio, https://opengameart.org/content/rpg-sound-pack, https://opengameart.org/content/dungeon-ambience, https://opengameart.org/content/dark-cavern-ambient, https://opengameart.org/node/22230.
2. Two free Asset Store packs the owner added to My Assets: **FREE Fantasy Medieval Combat** (music) and **Medieval Archery Combat - Crossbow, Bow and Arrow Sounds**. Import through the Package Manager if batch mode allows; if not, list them for the owner and use the CC0 packs.
3. More **CC0** sounds from OpenGameArt or Kenney where a cue has nothing that fits. CC0 only.

**Do:**
- Copy what you use into `Assets/ThirdParty/Audio/<pack>/` (pack files unedited); processed copies into `Assets/_Project/Audio/Processed/`. Every source goes in `docs/third-party-assets.md` and the Credits screen.
- **Fill every silent cue** from the descriptions in `docs/audio/needs.md`, 2–4 variants per effect where possible. `audio.music.breach`: Dark Cavern Ambient (continuous loop) plus Forgotten tomb ambience. `audio.music.dream`: Forgotten tomb ambience processed to feel unreal (slower, filtered, reverb). `audio.sfx.mark-whisper`: if no CC0 whisper fits, make one from a breath or wind sound, reversed, low-passed, long cold reverb; no words.
- **Loudness:** ffmpeg `loudnorm` per kind (music about −18 LUFS, ambience −24, effects −16; peaks below −1 dBTP).
- Add **random variant pick and ±5 % pitch** for effects if the cue system lacks them.
- **New cues** (data, `audio.*`), filled from the same sources; empty stays silent: footsteps by surface (stone, wood, dirt and mud; quieter for townsfolk); 3D place sounds (forge, fires and torches, river and the Silverrun, market, the Lucky Strike's door, the Breach's ward stones); creatures (rat, rubble crawler, ooze, ghosts and ward-wraiths as cold breath, the Touched as frost crackle, human grunts on hit; no gore sounds); game events (quest updated and done, level up, hero point, loot, book and page for the Library, chest, lock, trap found, rest and morning, a real door); UI (hover tick, panel open and close, error buzz).
- **The Kokoro voice test (opt-in):** use `C:\Users\antho\CRPG-audio-incoming\kokoro\samples\` (five lines with `samples.txt`); if missing, install Kokoro (Apache 2.0, https://github.com/hexgrad/kokoro) in a virtual environment there and generate one narration line and one line each from Wren, Tobs, Vance and Rook, word for word from the Yarn, never a line with the player's name or the Prisoner's true name. Add an **Options toggle "Voiced lines (experimental)", off by default**; when on, those five lines play through the Voice group as they appear, looked up by Yarn line ID. Write `Tools/Voice/README.md` (how to regenerate and add lines; the two naming rules). **Voice nothing else.**
- Update `docs/audio/needs.md`.

**Tests:** no cue silent (or listed with a reason); three footstep cues fire on stone, wood and mud; the voice toggle on and off; `MusicSceneTests` pass.

## BB-4 Creatures and effects

Rules from the Decisions Log ("Non-humanoid animation", "Meshy scope"): humanoids use the shared Mixamo controller (Z-6); **animals and vermin get Generic rigs** with at least idle, move, attack, hit and death; **constructs and bodiless things are never rigged** (rigid parts moved by code, plus effects). Teen: no gore, no open wounds.
1. **Vermin and animals:** the tunnel rat (its Meshy quadruped rig and clips, if a rigged rat FBX is in `Tools\Meshy\_incoming\`), the rubble crawler, the giant bat, the hunting spider. Where no rigged model exists, use **code-driven motion** on the best available model (bob, scuttle, lunge, a hit flinch, a death collapse) or keep the placeholder, and list each in `docs/art/needs.md`.
2. **The Touched:** violet frost and stillness as a shader/effect layer over the base creature (Touched rat, sluggard, wretch, hollowling); **the Touched horror** as a knot of frost, shadow and stolen ward-light around a crawler's shell.
3. **The Vigil:** wardens and ward-wraiths as tall robed, eyeless-masked figures in a translucent blue-white ghost shader (never a face, never what's behind the mask), drifting motion by code; Vigil armor and constructs as rigid parts moved by code.
4. **Spell effects:** bolts, rays, cones and bursts per damage type (fire, cold, electricity, acid, force, mental, poison, sonic, vitality, void) from the imported Hovl free effects plus particle systems, matching each spell's area. Grounded and readable; never hide the battlefield.
5. **Hit and death feedback:** hit flash, a small knockback nudge, a shield-block spark, a miss whiff, a death slump or fade, camera shake on crits (Options toggle), with the BB-3 sounds.
6. **Elder and Mark colour rules hold** (W17): blue-white for the Vigil and wards, violet for the Touched and the Mark only.

**Done when:** every creature placed in a story encounter moves when it acts and shows hit and death; screenshots `docs/screenshots/BB-4-<n>.jpg` of a mine fight, a Breach fight with the Vigil, and a spell.

## BB-5 Characters: the elf herbalist, the hero in character creation, portraits

1. **The elf herbalist** (Meshy's rig failed on her long dress): if an unrigged `elf-herbalist*` or "Elven Village Elder" FBX/GLB is in `Tools\Meshy\_incoming\`, rig her in Blender with the Mixamo bone names and a skirt that follows the hips softly, two render rounds, then import as townsfolk. If not, skip and list.
   - **She is Goodwife Agna Pike** (W20): give the model to `individual.agna-pike` (Pike's Remedies, S3), not to generic townsfolk, and re-render `portrait.agna-pike`. She is an elf who looks middle-aged; keep "greying at the temples".
   - **Barnaby Crook** (the Lucky Strike's keeper) is a halfling (W20), as the "Jovial Innkeeper" model already makes him; nothing to change unless AA-1 used another model.
2. **The hero's look in character creation:** replace the appearance presets' stand-in bodies with the imported Meshy humanoids where they fit the ancestry (human, dwarf, elf, halfling; tint variants for clothes and hair only). At least two bodies per ancestry if the models allow; list gaps. The chosen look is the hero's in-game model.
3. **Portraits:** re-render portraits for every changed character; painted portraits in the override folder still win.

**Done when:** a new hero of each ancestry shows a real model in creation and in game; screenshot `docs/screenshots/BB-5-1.jpg`.

## BB-6 Town map and objective marker

- **Map (M):** a painted-style map of Silverdell (Old Dell, the Diggings, the Outskirts, the road south to the Grey Company camp and the Burnt Mill, Reed's Hollow south-west at the woods' edge), rendered top-down from the scene and styled (parchment, ink). Named places from the hover names; the party's position; tracked quest objectives as pins; click a pin to set it as tracked.
- **Objective marker:** the tracked objective shows on the compass and as a small marker at the screen edge when off-screen. Option to turn markers off.
- One map per area that has one (Silverdell, the road, the mine levels as simple floor plans).

**Done when:** M opens the map in every story area; screenshot `docs/screenshots/BB-6-1.jpg`.

## BB-7 Rules content for levels 1–3 (cut this short if time runs out)

From `docs/M4-status.md` and `docs/4-11-status.md`: make the remaining flagged spells, feats and items that a level 1–3 party can use work, in this order: (1) anything on a Quick Start or companion sheet; (2) spells a level 1–3 cleric, sorcerer or wizard can pick; (3) level 1–3 feats; (4) level 0–4 items in shops. Fact-check every number on the Archives of Nethys (Remaster); no copied text. Anything left stays hidden (Z-3's rule) and listed with a reason.

**Done when:** counts before and after in the Result; tests at level 1 and 20 for each rule touched.

## BB-8 Small owner items

- **Mythic seeds (owner-approved story direction; light):** if not already present, add the two counters `flag.mark-offers-accepted` and `flag.mark-offers-refused`, counted at every existing Mark offer (accept or refuse). Old saves start at 0.
- **Batch 8 questions:** keep every built default. Exception: Z-2 #7 is done in BB-1 (the venom rename).
- **Batch 9 questions:** keep every built default unless the owner changes one before this task runs (check the Decisions Log).

## BB-9 Build 0.1.4 and summary

- Build **0.1.4** to `C:\Users\antho\CRPG\Builds\` (zip, README, licences, Credits). **Never** into the playtest folder.
- Smoke test and all built-player tests on a test data folder, including a new game to the end screen and "Return to Silverdell".
- `docs/batch-10-summary.md`: what changed by task; what fills each audio cue; creature list (rigged, code-driven or placeholder); the voice test (how to try it: Options → Voiced lines); fps per scene; counts from BB-7; every "Questions for the owner".

**Done when:** 0.1.4 builds, tests pass, the summary is pushed, and every BB task is `[x]` or `[!]`.
