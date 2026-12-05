# System Spec: Content Data (task 4-3)

How game content is stored, loaded and checked, and what content goes in for the first release. Follows CLAUDE.md's architecture rules. Owner decisions are in the CRPG Decisions Log (4-3-1 to 4-3-6).

## Decisions this spec follows
- **4-3-1 Format: JSON text files.** Content lives as `.json` files under `Assets/_Project/Data/` (by type). The rules engine loads them without Unity. An in-editor viewer can come later.
- **4-3-2 Scope: everything for levels 1–20** for the 5 classes built in the first release (Fighter, Rogue, Cleric, Sorcerer, Wizard): full class progressions, **all** their class feats, **all** spells their traditions can use (ranks 1–10 plus cantrips and focus spells), and all ancestry, general and skill feats for the 4 first-release ancestries. Player-facing availability still follows each release's level band.
- **4-3-3 Who writes it:** Claude Code, describing every rule **in its own words** (ORC license). Never paste rulebook text. The owner spot-checks numbers against the books.
- **4-3-4 Backgrounds:** about 10, reskinned to the setting: miner, Succession War veteran, acolyte, farmhand, guard, scholar, street urchin, merchant, minor noble, hunter.
- **4-3-5 Creatures:** PF2e creature stats under the ORC license with our names and lore, plus original creatures where the story needs them (the Vigil's ghosts; things twisted by Vaelthas).
- **4-3-6 Equipment:** the full standard list of weapons, armor, shields, gear, consumables and runes **at every item level (0–20+)**, with the rune system (potency, striking, resilient, property runes) working throughout.

## Format rules
- **One file per content item** (e.g. `Data/Classes/class.fighter.json`), so changes are easy to review.
- **Every item has a permanent `id`** (`class.fighter`, `feat.power-attack`, `spell.heal`, `item.longsword`, `creature.hollow-banner-cutthroat`, `condition.frightened`). IDs are lowercase, dot-prefixed by type, hyphenated. Never change or reuse one.
- **Every file has `schemaVersion`**, so formats can evolve with migrations.
- **Each item has a `pack`** field (`base` for the first release) so DLC packs can add content later (ties into 4-10).
- **Classes and ancestries** have `playerSelectableFrom` (a release number, or null for NPC-only).
- **Names and descriptions** are separate from IDs, so text can be rewritten without breaking saves.
- **Traits** (agile, finesse, fire, divine and so on) are IDs too.

## Engine pieces
1. **JSON schemas** (C# data classes in `Crpg.Rules` or a new `Crpg.Data` assembly with no UnityEngine) for every content type.
2. **Loader** that reads JSON from a folder path, with no Unity dependency.
3. **ID registry** that refuses duplicate IDs, finds any item by ID, and reports broken references (e.g. a class feat pointing at a missing trait).
4. **Validator test** that loads all content and fails on duplicates, broken references, missing required fields or wrong `schemaVersion`.
5. **Move the condition catalog** from 4-2's code into JSON data, with no engine changes.
6. **`LICENSES/ORC-NOTICE.md`**: attribution for Pathfinder mechanics used under the ORC license. Draft it; the owner confirms the wording.

## Build order (each is one TASKS.md task)
- **4-3a Format and loader:** schemas, loader, ID registry, validator test, conditions moved to JSON, ORC notice draft. Plus one sample of each content type to prove the format.
- **4-3b Classes:** Fighter, Rogue, Cleric, Sorcerer (all bloodlines), Wizard (all arcane schools): full 1–20 progression (features, proficiency increases, feat slots, spell slots).
- **4-3c Ancestries, heritages and backgrounds:** Human, Dwarf, Elf, Halfling with all heritages; the 10 backgrounds; versatile heritages if needed by the 4 ancestries.
- **4-3d Feats:** all ancestry feats (4 ancestries), general and skill feats, and class feats for the 5 classes, levels 1–20. May be split into several sessions.
- **4-3e Spells:** cantrips, ranks 1–10, and focus spells for the divine, arcane and occult/primal lists the 5 classes can reach (Sorcerer bloodlines can use any tradition). May be split by rank.
- **4-3f Equipment:** weapons, armor, shields, adventuring gear, consumables and runes at every item level.
- **4-3g Saints, factions, companions and first creatures:** the 8 saints as deities; the 13 factions; Wren, Tobs and Vance as companion data; the first-release creature roster for Silverdell and the Deepdelve mine.

4-3a must come first. 4-3b–4-3g can run alongside the milestones (M1 onward), since content keeps loading through the same format.

## Done for all of 4-3
- All content loads with zero validator errors.
- No UnityEngine reference in the loader or schemas.
- No rulebook text pasted; descriptions are original.
- Owner has spot-checked a sample from each content type.
