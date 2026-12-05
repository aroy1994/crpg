# System Spec: M3 Character Creation, Character Sheet, Leveling and Inventory

One milestone (owner decision). Builds on the content data (4-3a–f), the rules engine (4-2) and the M2 combat scene. Owner decisions CG-1 to CG-6 and the inventory decisions are in the CRPG Decisions Log. Follow CLAUDE.md: logic in plain C# (`Crpg.Game`), UI in `Crpg.UI`, MonoBehaviours only as glue.

## UI framework
- Build M3's screens with **Unity UI Toolkit** (built into Unity; no extra package). M2's IMGUI combat HUD can stay for now; it gets replaced later.
- Placeholder look: clean, readable panels; stylized art comes later. Keep layouts in UXML/USS so the art pass can restyle them without code changes.

## 1. Character creation (CG-1 to CG-6)
- **New scene `CharacterCreation`** reached from a simple main menu (New Game → Character Creation; also "Quick Start").
- **Step-by-step flow (CG-1):** Ancestry → Heritage → Background → Class (and subclass: racket, doctrine, bloodline, school/thesis; saint for Clerics) → Attribute boosts → Skills → Starting feats → Starting spells (casters; list only, spellcasting comes in M4) → Appearance → Portrait → Name → Review.
  - Each step shows options with their rules summary, and only **player-selectable** content (`playerSelectableFrom` ≤ current release; hide `legacy: true` items like Observant Halfling).
  - A **running character sheet** beside every step updates live (HP, AC, saves, Perception, skills, attributes, speed).
  - **Back/Next** with validation: you can't continue with an invalid choice; you can go back and change anything.
- **Attribute boosts:** PF2e Remaster method (ancestry boosts/flaws incl. the two-free-boosts option, background, class key attribute, four free boosts; no attribute above +4 at level 1). Fact-check.
- **Skills:** trained skills from class + background + Intelligence, with Lore skills.
- **Feats:** ancestry feat, class feat (if level 1 grants one), skill feat from background (auto), plus any extra from heritage/ancestry (e.g. versatile human general feat). Prerequisites checked by the engine.
- **Appearance (CG-2):** presets only: choose body (2–3), head (several), hair (several), and colors (skin, hair, eyes, clothing). For now the "model" is the placeholder capsule with colored parts; the preset IDs are saved so real models drop in later.
- **Portraits (CG-3):** a portrait picker with placeholder portraits (simple generated silhouettes/colored frames, labeled), plus **"Use my own image"** (load a PNG/JPG from disk, cropped to the portrait frame).
- **Morality (CG-4):** starts True Neutral, hidden; nothing to choose.
- **Quick start (CG-5):** 4 pre-built level-1 characters, one per player class (Fighter, Rogue, Cleric, Sorcerer), selectable from the main menu; they use the same build data type as M2's test builds.
- **Respec (CG-6):** add a "Respec" service in the engine (rebuild a character from scratch, keeping level and XP, for a gold fee scaling with level). The Silverdell trainer comes later with the town; for now expose it in a debug/test menu.
- On finish: the created character replaces "Hero" as the main character in the test scene, with Wren, Tobs and Vance as companions.

## 2. Character sheet
- Opens with **C** (or a button) in or out of combat (read-only in combat).
- Tabs: **Summary** (portrait, name, ancestry/heritage/background/class, level, XP bar, HP, AC, saves, Perception, speed, attributes, morality label), **Skills**, **Feats & Features** (by level), **Spells** (list only until M4), **Conditions**.
- Every number shows its **breakdown on hover** (using the engine's modifier breakdowns).

## 3. Leveling up (levels 1–3 playable; engine supports 1–20)
- When XP reaches 1,000, a **Level Up** button appears on the portrait/sheet.
- Level-up screen walks through what the class gains at the new level: HP, class features, feats (class/skill/general/ancestry per the class data), skill increases, attribute boosts (at 5/10/15/20), new spells (list only).
- Companions level up the same way (player chooses).

## 4. Inventory (owner decisions)
- **Diablo-style grid** per character, using each item's `gridWidth`/`gridHeight`; drag and drop, rotate is not needed.
- **Equipment slots:** armor, main hand, off hand / shield, worn items (simple slot list for now), with two-handed weapons blocking the off hand.
- **Bulk encumbrance on:** show carried Bulk vs encumbered and maximum limits; apply encumbered/overloaded through the engine.
- **Per-character inventories + a shared party stash:** the stash is reachable out of combat (in the test scene, from a stash chest; later at camp/town).
- **Gold:** party gold in copper/silver/gold/platinum display.
- **Test shop:** a merchant object in the test scene to buy and sell from the item data (simple price rules: buy at price, sell at half; fact-check the PF2e selling rule).
- **Loot:** defeated enemies drop their gear into a loot window.
- Equipping updates the character sheet immediately (runes, armor, shields).

## 5. Saving the character (temporary)
- Saves aren't built until 4-4. For now, keep the created party in memory for the session; add a simple "export character to JSON" debug button using the IDs (this becomes part of the save system later).

## Tests
- EditMode: attribute boost rules (including no attribute above +4 at level 1), skill count, feat prerequisite checks in creation, level-up gains for levels 2 and 3 of each class, grid placement and overlap, Bulk totals and encumbrance, buy/sell math.
- PlayMode: complete character creation with scripted choices; open the sheet; level up once; move an item in the grid and equip it.

## Screenshots (TASKS.md rule 5)
Character creation (a mid-flow step with the live sheet), the character sheet, and the inventory grid.

## Done when
The owner can start a new game, build a character step by step (or quick-start), play the test fight with them, level up, manage the inventory grid and stash, buy and sell, and see every number's breakdown. All tests pass; committed and pushed.
