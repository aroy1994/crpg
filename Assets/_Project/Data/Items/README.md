# Items
Content data assets for Items. Every item has a permanent unique ID; never change or reuse one.

Rules numbers come from Player Core, Player Core 2 (alchemical items) and GM Core (magic items, runes), checked
against the Archives of Nethys. Descriptions are written in our own words.

## Fields every item has
- `itemType`: weapon, armor, shield, gear, consumable, rune or magicItem.
- `level`, `priceCopper` (1 gp = 100 cp), `bulk` ("-" negligible, "L" light, or a whole number).
- `gridWidth` / `gridHeight`: size in the grid inventory. The owner's anchors: dagger 1x2, longsword 1x3,
  greatsword 2x4, full plate 2x3, potion 1x1. Other items follow the same table by shape, hands and Bulk.
- `needsEngineSupport`: true when the description has rules the engine doesn't run yet (activations, special
  abilities). Base weapons, armor, shields, fundamental runes and basic magic weapons/armor are fully supported.

## Per type
- Weapons: `category`, `group`, `damage`, `damageType`, `hands`, `rangeFeet`, `reload`, `ammunition` (item ID).
- Armor: `acBonus`, `dexCap`, `checkPenalty`, `speedPenalty`, `strength` (removes the check penalty).
- Runes: `runeKind` (fundamental/property), `appliesTo`; potency has `itemBonus` and `propertyRuneSlots`,
  striking has `strikingDice` (1-3 extra dice), resilient has `saveBonus`.
- Consumables: `consumableType`, `activation` (action cost; absent for ammunition and the like), `healing`,
  `spellRank` (scrolls: one item per rank, the spell is chosen on each copy).
- Magic items: `category` (worn, held, staff, wand, weapon, armor, shield, cursed), `usage`, `runes` (rune IDs a
  basic magic weapon or armor comes with), `spellRank` (wands: one item per rank).

## Selling
- `sellsAtFullPrice` (optional): art objects, gems and raw materials sell for their full Price; everything else sells
  for half (GM Core pg. 61). Set on the precious-material chunks, ingots, branches and lumber.
