# Blender 2: rebuild the old-style models for the new look, and new release-1 props

**Written by the PM, 2026-12-14. Owner: "anything else that needs making in Blender? As much as possible."** A **side session** on the laptop that runs **while Batches 9–10 run**. It uses Blender only and **never opens Unity** (one Unity editor at a time). Batch 11 (the art switch) imports what it makes.

**Why:** the 481 pieces made on 14 December have full BaseColor, Normal and Mask maps. But about **130 older pieces** made before that (Batches 4–7) are flat palette colours with no maps, and they are the core of every scene: Silverdell's buildings, the Breach's Elder kit, trees and rocks, and the dressing. They would look wrong in the new look.

**Rules:**
- **Work only in `C:\Users\antho\CRPG-blender-out\`** (create it). Read anything in `C:\Users\antho\CRPG`, but **don't change, commit or pull there**. Batch 11 copies your scripts into `Tools/Blender/` and commits them.
- Blender 5.3.1 in the background, from scripts (CLAUDE.md "Art tools"). **Render and check every model**: three-quarter view from the game camera (about 50° down), front and side, with the 1.8 m figure block; two or three fix rounds.
- **Look: `docs/art/art-direction.md`** (repo; the live target from Batch 11). Semi-realistic painterly: real shapes and construction, a painted feel in the base colour, worn and used, no outlines, no photo textures, no visible tiling, no plastic shine. Scale 1 unit = 1 m. Elder Age rules (W17): seamless dark stone, rings, blue-white light and violet frost only for the Elder Age, the Vigil and the Touched.
- **Every model:** UVs, **BaseColor, Normal and Mask maps** in the same packing as Y-1's sets (`docs/art/blender-models.md`), Emission only for fire, lamps, ward-light and the Mark. LODs on anything over 2k triangles. Budgets: buildings use shared 2K tileable textures and trim sheets; props 512–1K.
- **Replacements keep the old piece's name, size and pivot** so scenes keep working. Read each old piece's size from its FBX in `Assets/_Project/Art/Generated/<Set>/` before you rebuild it.
- Lore and looks: `docs/world/` (Silverdell Life, Starting Town and First Dungeon, Elder Age Look, Heraldry and Symbols, Readables), and Graphic Design's sheets in `docs/art/concepts/` where one fits.
- Output per set: `C:\Users\antho\CRPG-blender-out\<set>\` with the FBX files, maps, the build script, previews (`previews\<model>.png`) and `NOTES.md` (what each piece replaces, size, triangles, anything off). Finish with `C:\Users\antho\CRPG-blender-out\SUMMARY.md`.

## Order (stop at any point; each finished set is usable)

### 1. Ground and surface material library (Batch 11 needs this first)
Tileable 2K painterly materials, baked from procedural shaders in Blender (BaseColor, Normal, Mask; seamless): cobbles, packed mud, wet mud, grass, gravel, rough limestone, river-stone wall, slate roof, thatch, oak timber (new and weathered), plaster (clean, stained, cracked), mine rock, wet mine rock, Elder stone (Elder Age only), iron (worn), brass, wool, linen, leather. One preview sphere and one 2×2 m tile render each.

### 2. Rebuild the old-style sets, most visible first
Check `docs/art/blender-models.md` first: where a 14 December set already replaces an old piece (for example the new mine kit), skip it and say so.
1. **Town** (20: houses, the chapel of St. Wendel exterior, the guildhall, the counting house, the assay house, the Lucky Strike, the mill and wheel, chimneys, porches): Old Dell timber framing, ochre plaster, slate and thatch.
2. **Boomtown** (8): the Diggings' raw pale timber, canvas and tar paper.
3. **Market** (4): the two-row market's stalls and awnings.
4. **Elder** (19): the Breach in seamless green-black Elder stone, ring channels with ward-light emission, the scraped cartouches.
5. **Nature** (14): trees (oak, birch, pine), bushes, rocks, grass and fern clumps, reeds. Autumn colours for the road.
6. **Dressing, Life, Story** (34): clutter, townsfolk working props, story objects.
7. **Mine** (24, only pieces the new mine kit doesn't cover) and **Figures** (9: the Vigil warden, ward-frame, stood-up, Touched horror, ward-wraith and the rest; constructs and ghosts only, no bodies or faces).

### 3. New props for release 1
- **Lore books and notes:** closed book, open book, rolled scroll, folded letter with a wax seal (green three-thorns, black silver-raven, Church ray, Collegium book-and-key), a loose note, a charcoal rubbing on cloth, notice-board sheets.
- **Story:** the evidence chest, Blackwood's purse folded in a letter, a dropped silver-raven badge, Penn's ledger, Vettel's charcoal note, Coombs's greasy notebook.
- **"The Night Before":** barricades, an overturned cart, a door brace, scattered torches.
- **The Breach:** the ward stone in three states (whole, cracked, broken) and mended, the sealed door, a warden's alcove.
- **Town:** readable signposts (blank boards; text is added in Unity), the "Going in alone?" gate board, hanging shop signs for each shop (no text, a picture each: anvil, bottle, sheaf, coin, bed, ray); **the Lucky Strike's sign is a pick striking a star** (owner-approved lore, 2026-12-14).

### 4. Stretch: release-2 groundwork kits (only after 1–3)
Same rules; output in `C:\Users\antho\CRPG-blender-out\r2\`. Nothing here goes into release 1; Batch 11 leaves it alone. Read `docs/world/` first; if a place isn't described there, skip it and list it in `SUMMARY.md` rather than inventing it.
- **Lowmere** (the burned manor village and holding): burned and rebuilt versions of a cottage, barn, mill and manor hall; palisade, gate and watchtower; holding buildings in stages (ruin, then three upgrade steps).
- **The Thornvale road:** crowned-stag milestones, a wayside shrine, carts and wagons, a waystation, a soldiers' camp (tents, fire pit, weapon rack), the Burnt Mill exterior if not already built.
- **Generic kits:** a stone keep piece set (walls, towers, gatehouse), a small abbey or priory set, a farmhouse set, field fences and hedges, a river bridge and ford.

**Done when:** sets 1 and 2.1–2.4 at least are finished and checked, and `SUMMARY.md` lists every set, what it replaces, triangles and anything still off. Sets 1–3 take an estimated 15–25 hours, the stretch set another 10–15; it slows the main batches a little while both run.
