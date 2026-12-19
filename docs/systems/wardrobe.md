# Wardrobe and armour for UMA (spec, task WA-1)

**From the PM, 2026-12-19. Owner approved 10:43–10:45:** "We need to get clothing/armour options in game that work with all the models and UMA." Batch 15 finished overnight, so it is queued as WA-1, the first task after Batch 15 and before the Batch 16 polish. About 3–5 nights; most of that is Blender modelling.

## Who wears what
1. **UMA bodies for everyone who changes clothes or equipment:**
   - the player's hero;
   - **the companions** (Wren, Tobs, Vance; later ones too). Their Meshy models become references: rebuild each as a UMA recipe matching their approved look (face, build, hair, colours, signature clothes). The painted portraits stay.
   - **townsfolk, miners, guards, children, crowds and the Hollow Banners**, generated from UMA DNA and wardrobe recipes.
2. **These stay as Meshy models** (fixed outfits, never re-dressed): named non-party NPCs with portraits (Lady Thorne, Rook, Father Tobin, Brunna, Vane, Harrow and so on), bosses, creatures, animals and the statue. They may move to UMA later, case by case.
3. **The second Meshy month** (owner) goes to animals, creatures, bosses, the statue, and props UMA can't do.

## The wardrobe
- **Built in Blender from scripts** (CLAUDE.md "Art tools" rules: render-and-check, two or three rounds), as UMA wardrobe slots and overlays, to Art Direction (semi-realistic painterly; worn, mended, dirty; Teen: no revealing cuts).
- **Every piece fits every ancestry and body type through UMA**: human, dwarf, elf, halfling and the Batch 15 ancestries, both body types, children and the elderly. Where a shape is too different (tails, digitigrade legs, wings), the piece adapts or the slot is hidden: a tail slot in trousers, wraps or foot-cloths instead of boots.
- **Layers:** underlayer (shirt or shift) → body (tunic, kirtle, doublet, gown) → outer (surcoat, tabard, coat, cloak) → armour → accessories. Hidden layers don't render, to save triangles.
- **Clothing set (about 30–40 pieces):**
  - shirts and shifts, tunics, a kirtle with an apron, doublets, a gambeson;
  - working trousers and hose, skirts;
  - a smith's leather apron, a miner's smock and helmet-cap, a washerwoman's sleeves rolled;
  - a priest's undyed white with the gold ray, Ashen grey with a red border, a Grey Company coat with its white stripe;
  - hoods, caps, wimples, a cloak, a travelling coat;
  - belts and pouches;
  - gloves: work, leather, and fine (**all gloves hide the Mark**, 2026-12-06);
  - boots, shoes, wraps.
- **Colours and wear** come from data (dye palette per faction and class, dirt and wear amount), so one mesh makes many outfits.
- **Heraldry** is a texture overlay (Thorne's three thorns, the Raven, the Grey Company stripe, the Ashen sword), never a separate mesh.

## Armour and weapons (every item in the data)
- **Every armour in the item data has its own look:** padded, leather, studded leather, hide, chain shirt, scale, chain mail, breastplate, splint, half plate, full plate, and any others in the data. Each has its own pieces (chest, arms, legs, gauntlets, boots). Rune or quality grades change the finish, never the model.
- **Shields:** buckler, wooden, steel, tower, with heraldry overlays.
- **Helmets:** cap, kettle hat, bascinet, great helm. "Hide helmet" is an option.
- **Weapons** show in the hand socket and are sheathed or slung when not in use. This uses the existing weapon props; any that are missing get made in Blender.
- **Equipment is data-driven:** an item's `visual` field names its wardrobe recipe, so new items need no code.

## In game
- What's equipped is what you see, in the world, the inventory paper-doll, the portrait render and cutscenes.
- **Appearance options:** hide helmet, hide cloak, and dye colours at a tailor (Dorcas Heron) for a small fee.
- Townsfolk outfits follow their data (P01–P63 in `docs/world/dell-valley.md`: role, wealth, mourning black armbands) and change with weather (hoods and cloaks in rain) and events (best clothes on Hildesday).

## Performance and tests
- UMA atlases and combines meshes per character. Stay within 60 fps on Medium at 1080p with 40 generated people on screen in Silverdell. Use LODs and lower-detail wardrobes beyond 30 m.
- **Tests:**
  - every armour item has a visual;
  - every clothing piece builds on every ancestry and body type without errors;
  - 200 random NPCs;
  - a save and load keeps every outfit;
  - the companions' UMA versions are checked against their portraits (renders in `docs/screenshots/hh-16-*.png`).

**Done when:** you can strip, dress and armour your hero and each companion in any equipment and see it on them; Silverdell's townsfolk wear the right clothes for who they are; and nothing clips badly at the game camera.
