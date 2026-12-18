# Batch 15 "Every hero" (spec)

**From the PM, 2026-12-17. Owner approved 17:44.** Runs after Batch 14 (0.1.8). It makes **every class, ancestry, versatile heritage and background a player choice**, and replaces the preset appearance screen with a **full character model generator** like other big RPGs. Build **0.1.9**. **1.0 becomes Batch 16.**

**Size, honestly:** about **12–18 overnight runs**. It is built in five stages, with a build after each one, so a stage that runs long never blocks the others. Tasks HH-0 to HH-14.

## Rules for this batch
- **Rules accuracy:** CLAUDE.md "Rules accuracy" applies to every number. Use the Archives of Nethys (Remaster pages). Write every description in your own words.
- **Data and effects:**
  - Each new class gets full **1–20 data**: progression, every class feat, focus spells, and its spell list or other casting.
  - Working **effects are built for levels 1–3**, the release-1 band, exactly as for the current five classes (Decisions 4-3-2). Higher levels' effects come with their releases.
  - Hide what isn't built, as now (unbuilt feats and spells hidden at creation and level-up).
- **Licences (HH-0 decides):**
  - Build every class, ancestry and background the Archives shows under the **ORC**.
  - Anything shown only under the **OGL** (for example a class not yet remastered) is listed in HH-0 and built **last**. **The owner approved using it (2026-12-17, 17:50)**: add `LICENSES/OGL-NOTICE.md` beside the ORC notice, naming each OGL work used.
- **World fit:** the world-building chat is writing "who they are in Westerland" for every class, and setting names for ancestries and backgrounds. If its doc is in `docs/world/` when a task starts, use it. If not, draft per TASKS.md rule 4 and list every drafted name and line for review.
  - Known renames: aiuvarin is half-elf; dromaar is half-orc; kholo is gnollkin; leshy is sprigling; tripkee is reedfolk.
  - Occult casters fall under the heresy law, like an occult sorcerer bloodline.
  - **No Paizo setting names in game text** (no deities, places or organisations). Saints replace deities everywhere: champions, oracles' mysteries where a deity is named, and cleric-like options.
- **Firearms:** the owner has decided firearms will come to the world (amending W2 "no firearms"); the world-building chat is writing how. Build them **behind `settings.firearms`, off by default**, until that lore is approved. **The gunslinger may land after 1.0: if its stage runs long, stop it and move on.**
- **Teen and no romance** in every new line. The Prisoner's name never appears.
- **One Unity editor at a time.** Never touch `CRPG-Playtest` or the owner's saves.
- **Tests:** a level-1 and a level-20 test character for every class, as CLAUDE.md asks.

## Stage 1: the ground (HH-0 to HH-2)
**HH-0 Lists and licences.**
1. From the Archives, list every class, ancestry, versatile heritage and background with its book and licence (ORC or OGL) and whether it's Remastered. Write the list to `docs/rules/content-licences.md`.
2. Expected (confirm, don't assume):
   - **Player Core:** bard, cleric, druid, fighter, ranger, rogue, witch, wizard.
   - **Player Core 2:** alchemist, barbarian, champion, investigator, monk, oracle, sorcerer, swashbuckler.
   - **Other books:** for example magus, summoner, psychic, thaumaturge, kineticist, inventor, gunslinger, exemplar, animist, commander and guardian.
   - **Ancestries:** the Player Core and Player Core 2 ancestries and versatile heritages, plus our dragonblood and duskwalker.
3. Mark each one **build now** (ORC) or **owner decision** (OGL only).

**HH-1 Engine gaps.** Audit the engine for systems the new classes need, and build any that are missing, as engine features driven by data:
- animal companions and familiars as party-controlled creatures (druid, ranger, witch);
- the eidolon, with its shared HP (summoner, if built);
- shapes (wild shape, battle forms);
- reactions with triggers (champion, guardian);
- daily resources (alchemist reagents, versatile vials);
- stances and states (panache, rage, flurry);
- impulses and overflow (kineticist);
- implements (thaumaturge);
- spellshapes and the arcane cascade (magus);
- tactics (commander);
- reload, misfire and kickback (firearms, behind the setting).
Each with tests. **Done when:** the audit is in `docs/rules/engine-gaps.md` and every gap needed for stages 2–4 is built and tested.

**HH-2 Ancestries, heritages and backgrounds.**
- Every "build now" ancestry and versatile heritage: data at 1–20 (ancestry feats) and effects at levels 1–3.
- Every Remaster background: data, with setting names from the world-building doc, plus our ten.
- Ancestry senses and sizes work in play (darkvision, low-light vision, Small size).
- **Done when:** each one can be picked in creation and a level-1 character of each passes a test.

## Stage 2: Player Core classes (HH-3)
Bard, druid, ranger, witch. Full 1–20 data, level 1–3 effects, focus spells, companion AI for each. **Done when:** a level-1 character of each finishes a scripted fight; level-1 and level-20 sheet tests pass. **Build 0.1.9-a.**

## Stage 3: Player Core 2 classes (HH-4)
Alchemist, barbarian, champion (with the saints as causes' patrons), investigator, monk, oracle (mysteries renamed for our world where they name Paizo gods), swashbuckler. As stage 2. **Build 0.1.9-b.**

## Stage 4: the other classes (HH-5 to HH-7)
- **HH-5:** every other ORC class from HH-0, in the order HH-0 gives, as stage 2.
- **HH-6:** OGL-only classes (approved), as stage 2, with the OGL notice.
- **HH-7: Firearms and the gunslinger.**
  - Firearms and ammunition data, the reload, misfire and kickback rules, and the gunslinger at levels 1–20 with effects at 1–3.
  - **All behind `settings.firearms` (off)** until the world-building chat's firearms lore is approved.
  - May finish after 1.0: if it isn't done when stage 5 is due, stop and note it.
- **Build 0.1.9-c** after HH-5.

## Stage 5: the character model generator and creation (HH-8 to HH-14)
**HH-8 The approach (look before building).** Make one human and one dwarf both ways, render them, and pick by: looks right under Art Direction, morphs cleanly, keeps 60 fps, and runs in our pipeline.
- **A. UMA** (Unity Multipurpose Avatar, free): **package approved by the owner (2026-12-17, 17:50)**. Install from the Asset Store or its official source, record its licence in `docs/third-party-assets.md`.
- **B. Our own:** a base body per ancestry and body type from Meshy (the PM generates and rigs them on the gaming PC; they arrive in `Tools\Meshy\_incoming\`), with face and body **shape keys made by Blender script**: vertex-group deformations of jaw, cheeks, brow, nose, eyes, mouth, ears, chin, neck, shoulders, chest, waist, hips, limbs and height.
  - This is a deliberate exception to CLAUDE.md's "no faces or bodies in Blender": we morph Meshy's sculpt, we don't model a face.
- Write the choice and the renders to `docs/art/character-generator.md`.

**HH-9 Bodies.** A rigged base for every "build now" ancestry in **two body types**, on the Mixamo skeleton so every animation works. Sizes from the ancestry data.

**HH-10 Morphs.** About 30 face sliders and 10 body sliders, grouped (Head, Eyes, Nose, Mouth, Jaw, Ears, Body). Each ancestry has its own slider ranges, so a dwarf can't get an elf's ears.

**HH-11 Looks.**
- Skin tones, plus each ancestry's colours (scales, fur, bark).
- Eye colour.
- At least 12 hairstyles and 8 beard styles (Blender hair cards or Meshy pieces; hair fits every head through the morphs).
- Brows.
- Scars, tattoos and paint, as decals.
- Age (young, adult, old), as skin and hair maps plus morphs.
- Voice set (the Kokoro test voices if voicing is on).
- The Mark can't be removed or hidden in creation.

**HH-12 The screen.**
- The appearance step becomes the generator: a lit 3D preview that turns and zooms, a close-up camera on the face, Randomise (whole or per group), Undo, and save and load presets.
- The rest of character creation shows every new class, ancestry, heritage and background with search and filters (class role, tradition).
- The game camera view of the hero is shown before confirming.
- Portraits: pick a painted portrait, use your own file, or **render one from your model** under the portrait lighting.

**HH-13 Saves and in-game.**
- Appearance is saved as data: an ancestry, body type and slider values, never a mesh. Older saves get a default look by ancestry and a migration.
- Every equipped armour and clothing piece fits every body type and ancestry (blend-shape-driven fitting or per-size variants).
- Barbers and mirrors: change your look later at Hesketh's mirror for a small fee.
- The Quick Start characters get generated looks.

**HH-14 Tests and build 0.1.9.**
- A walk-through test makes one character of every class and every ancestry.
- A random-character test makes 200 random characters with no errors.
- An fps check with 4 generated party members in Silverdell, on High.
- Screenshots of 12 varied heroes to `docs/screenshots/`.
- Build 0.1.9 to `CRPG-Playtest\0.1.9\`.

## Still needed from others
- **World-building chat:** each class in Westerland (who teaches it, how the law sees it); setting names for ancestries and backgrounds; firearms lore (a W2 amendment).
- **PM:** Meshy base bodies on the Wave 5 list (about 2 body types for each ancestry with no model yet); credits are checked before each wave, and work stops below 500.
- **Owner:** done (UMA approved; OGL-only classes approved, 17:50).
