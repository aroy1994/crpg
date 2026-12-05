# Feats
Content data for feats (ancestry, class, general and skill). One JSON file per item, named after its permanent ID.

Task 4-3d filled this folder from the Player Core lists: every Fighter, Rogue, Cleric and Wizard feat (levels 1–20),
the Sorcerer feats (whose Remaster list is in Player Core 2), the Human, Dwarf, Elf and Halfling ancestry feats plus the
half-elf and half-orc feats (levels 1–17), and all general and skill feats. Dedication and archetype feats come later.
Numbers were checked against the Archives of Nethys (Remaster); every description is our own wording.

Fields beyond the basics:
- `prerequisites`: a list, all required. Each entry sets exactly one of `feat`, `proficiency` + `rank`,
  `attribute` + `minimum`, `classFeature`, `heritage`, `subclass`, `anyOf` (a list where one is enough) or `text`
  (for things the engine can't check yet, like a saint's favored weapon). The validator checks every ID.
- `effects`: rules the engine applies by itself: `modifier` (value, bonusType, targets), `proficiency` (key, rank),
  `hitPoints` (value, perLevel) and `speed` (value).
- `needsEngineSupport`: true when the description holds rules the engine doesn't apply yet. Search for it to find
  feats to implement.
- `repeatable`: the feat can be taken more than once.
- `actions` can be a range ("1-3") for feats with a variable cost.
- Class feats keep every class trait AoN lists (even for classes we haven't built), so later classes can share them.
- Our setting has saints, not deities: the text says "saint" where the rules say deity.
