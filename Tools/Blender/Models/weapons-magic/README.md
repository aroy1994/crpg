# Magic weapons (queue item C3)

**Scope: world.** Twelve magic weapons: each is a C1 weapon plus an inlay-and-gem pack in one warm accent colour and gold. No Elder Age or Skarn motifs. No runes or letters: inlays are straight lines, gems sit in plain bezels, and the only other marks are small gold lozenges. No glow meshes, halos or bloom; no blue-white or violet; no amethyst, diamond or sapphire.

Concept: `docs/art/concepts/world/blender/weapons-magic/` (sheets 1 and 2, NOTES.md). The sheets are marked "Draft, not approved"; the queue lists the item as ready. Built 2026-12-14.

## What is here

`weapons-magic.blend`, `blend/`, `fbx/`, `glb/`, `textures/` (BaseColor, Normal, ORM and **Emission** per piece), `renders/`, `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`. The scripts reuse the builders in `../weapons-by-tier/`, so that folder must be present.

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| axe_battle_magic_green | 814 / 406 | 1024 | 0.20 x 0.83 x 0.06 | 2053 |
| bow_long_magic_amber | 678 / 338 | 2048 | 0.23 x 1.80 x 0.04 | 3856 |
| crossbow_magic_green | 736 / 368 | 2048 | 0.80 x 0.90 x 0.09 | 3077 |
| dagger_magic_green | 808 / 404 | 1024 | 0.09 x 0.30 x 0.04 | 4570 |
| halberd_magic_green | 874 / 436 | 2048 | 0.30 x 2.11 x 0.05 | 2892 |
| mace_magic_red | 750 / 374 | 1024 | 0.16 x 0.70 x 0.12 | 2257 |
| maul_magic_amber | 678 / 338 | 2048 | 0.25 x 1.22 x 0.12 | 2594 |
| spear_magic_gold | 706 / 352 | 2048 | 0.05 x 1.91 x 0.05 | 3606 |
| sword_arming_magic_amber | 652 / 326 | 1024 | 0.19 x 0.95 x 0.04 | 2513 |
| sword_arming_magic_gold | 808 / 404 | 1024 | 0.19 x 0.95 x 0.06 | 2474 |
| sword_great_magic_ember | 808 / 404 | 2048 | 0.28 x 1.45 x 0.07 | 3733 |
| warhammer_magic_green | 742 / 370 | 1024 | 0.21 x 0.71 x 0.05 | 2205 |

| Piece | Base | Accent | Magic detail |
|---|---|---|---|
| sword_arming_magic_gold | masterwork arming sword | gold, amber | gold fuller line, amber pommel gem |
| sword_arming_magic_amber | masterwork arming sword | amber | amber fuller line, three gold lozenges on the guard |
| sword_great_magic_ember | masterwork great sword | ember orange | ember fuller line and pommel gem |
| dagger_magic_green | masterwork dagger | green | green fuller line and pommel gem |
| axe_battle_magic_green | masterwork battle axe, straight haft | green | gem on the eye, line down the haft, gold lozenges on the blade |
| mace_magic_red | new faceted, spiked steel head | red | red gem on each face of the head |
| warhammer_magic_green | common warhammer | green | line and gem on the head, gold haft bands |
| maul_magic_amber | common maul | amber | gem on the centre block, gold lines on the striking blocks |
| spear_magic_gold | masterwork spear | gold, amber | gold midrib line, amber gem on the socket |
| halberd_magic_green | masterwork halberd | green | gem and line on the socket |
| bow_long_magic_amber | long bow | amber | gold limb bands, gem on the grip |
| crossbow_magic_green | heavy crossbow, dark stock | green | line along the bolt channel, gem on each lock plate, gold stock bands |

## Emissive

- The Emission map is black except on the coloured inlay lines and the gems, and carries each one's own colour (gold #C9A227, ember #E8742A, green #2E8B57, amber #E0A030, red #B8352A). Gold lozenges, bands and bezels are plain metal and do not emit.
- Material emission strength is set to 1.0, the NOTES' cap. Nothing else makes light.
- The NOTES flag that W17 ("no glow") and "subtle emissive" disagree. I followed the NOTES' reading (mask only). To switch it off, leave the Emission map unassigned in Unity; the base colour already shows the inlays.

## Pivots

Same as C1: grip centre at the origin, tip or head toward +Y, flats toward +Z and −Z; bow at the grip; crossbow at the fore-grip.

## Departures from the concept and the brief

1. **Plainer than the sheets.** The sheets show engraved lozenge borders on axe and hammer heads and inlaid plates on the bow; I kept to one line, one gem and a few lozenges per weapon.
2. **Inlay lines and lozenges are baked into the textures**; only gems and bezels add triangles (well inside the +30 percent allowance).
3. **Warhammer and maul use the common-tier base**, since C1 has no masterwork version of them.
4. **Triangle counts are below the NOTES' ranges**, as in C1. No trim sheets; no LOD2.
5. **Gems are six-sided cut stones**, the same cut on every weapon.

## What a reference would have improved

- A ruling on emissive (on or off) and the strength wanted in Unity's lighting.
- Which colour goes with which game item, if the pairings matter.
