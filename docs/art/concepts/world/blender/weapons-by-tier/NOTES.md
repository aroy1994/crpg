Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Weapons by tier (C1) - concept sheets for Claude Code (NOTES)

Status: APPROVED 2026-12-14 (Anthony, relayed by Wesley). Concept sheets, not a model. Made 2026-12-13 by Graphic Design (Blender lane 2) from the Track C plan. Nothing is posted or sent.

## Sheets (each 2048 x 2048 PNG, 4 panels: front/side, 3/4 or top, detail callout)
- `weapons-by-tier-01-swords.png`: arming sword and great sword, 4 tiers each, top and 3/4 views, hilt detail
- `weapons-by-tier-02-axes-maces-hammers.png`: battle axe and war mace in 4 tiers; hand axe, warhammer, maul; axe-head and mace-head detail
- `weapons-by-tier-03-reach-ranged.png`: spear in 4 tiers; halberd and glaive; short bow, long bow, light and heavy crossbow; crossbow lock and spearhead detail
- `weapons-by-tier-04-daggers-shortsword-scabbard.png`: dagger and short sword in 4 tiers; short sword with its scabbard (drawn, empty, sheathed); scabbard fittings detail
- `weapons-by-tier-05-variants-arrows-quivers.png`: Blackwood crossbow, Hollow Banner mace (with base versions), four arrow types, quiver fill set (empty, 6, 12, 24), faction-mark detail

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box points at the detail panel. Labels exist only on the sheet; no object carries text or a logo, except the fictional faction crests (see Fix list).

## Dimensions (metres, design targets)

| Item | Length | Notes |
|---|---|---|
| Dagger | 0.30 | blade about 0.18 |
| Short sword (drawn) | 0.60 | scabbard 0.68, sheathed length 0.68 |
| Arming sword | 0.95 | one-handed |
| Great sword | 1.45 | two-handed |
| Hand axe / battle axe / great axe (great axe not drawn; scale up from battle axe) | 0.45 / 0.80 / 1.50 | |
| War mace / warhammer / maul | 0.65 / 0.70 / 1.20 | |
| Spear / halberd / glaive | 1.90 / 2.10 / 2.00 | |
| Short bow / long bow | 1.10 / 1.80 | |
| Light crossbow / heavy crossbow | 0.65 / 0.85 | |
| Arrow / crossbow bolt | 0.75 / 0.40 | |
| Quiver | 0.55 tall | fill states: empty, 6, 12, 24 arrows |

## Tiers (recipe, shared parts)

- crude: lumpy forged iron, uneven chipped edge, cord-wrapped grip, lump pommel, no decoration.
- common: clean iron, wood or leather grip, simple rounded pommel, plain fuller.
- fine: steel with fuller, bronze fittings, shaped grip, light decoration.
- masterwork: polished steel, engraved border relief, gold inlay bands, stitched leather, refined profile.
- Pommels, guards and head profiles are plain solid shapes; no ring pommels or wheel motifs. The crossbow stirrup and string are functional parts only.

## Materials and colour hexes (base colours; paint value shifts around them)

| Material | Hex |
|---|---|
| crude iron | #4A4640 |
| common iron | #6E6B66 |
| fine steel | #A4A8A8 |
| masterwork steel | #C0C2C0 |
| bronze | #8C6A3A |
| gold inlay | #C9A227 |
| leather | #5A3A24 |
| scabbard leather | #4A2F20 |
| ash / oak haft | #7A5634 |
| arrow fletching (grey goose) | #8A8A84 |
| cord wrap | #8A7A5A |
| Blackwood paint | #151515 |
| Blackwood silver raven | #C0C4C8 |
| Blackwood red border | #8B1E1E |
| Hollow Banner old paint (brown / red) | #5A3F2E / #7A3A2A |
| Hollow Banner grip cloth | #8B3A32 |
- The shared sheet /workspace/crpg/models/_shared/trim-sheets/metal-sheet (Lane 1) already has crude/common/fine/engraved steel, bronze, gold, leather, cord, ash/oak/yew wood and Blackwood and Hollow Banner iron strips; use it where it fits.

## Triangle budget (PLAN section 4)

| Class | Budget (tris) |
|---|---|
| Dagger | 400-900 |
| Sword / axe / mace / hammer | 900-2000 / 800-1800 / 700-1500 / 800-1800 |
| Spear / polearm | 500-1200 / 1200-2500 |
| Bow / crossbow | 700-1500 / 1500-3000 |
| Quiver (sack class) | 300-800, plus arrows |
| Arrow / bolt (proposal, not in PLAN) | 60-150 each |
| Magic version | base plus up to 30 percent |
- LOD1 (about 50 percent) for anything over 2k tris. Texel density for held items: 1024 px per metre (PLAN section 5); 1K maps per piece or the shared metal sheet.

## Pivot and orientation (proposal, confirm against the Unity hand socket)

- One mesh per piece at the world origin. Held weapons: pivot at the grip centre (where the hand closes), long axis along +Y in Blender (tip or head toward +Y), blade flat faces toward +/-Z. 1 BU = 1 m, Z up in Blender, exports Y up.
- Bows: pivot at the grip. Crossbows: pivot at the fore-grip below the lock. Quivers: bottom centre. Arrows: pivot at the nock end. Scabbard: pivot at the locket (mouth) centre.

## Guardrails (all of them apply)
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- Warm colours (gold, ember orange, green, amber, red) as painted inlay only; no emissive and no glow on the models (any glow is a later Unity VFX); never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers or writing-like runes on any object, and no real logos (the fictional faction crests are the exception). Marks are plain straight engraved lines and simple geometric shapes (diamonds, dots, bands, open curves); nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.

## Flags and open questions

- Faction marks are the one 'emblem' on objects: the Blackwood raven is a flat raised silver silhouette (wings spread, heavy straight beak, shaggy throat feathers, wedge tail; a corvid, not an eagle; remodel it from this written description) on matte black #151515 with a thin red #8B1E1E border. The Hollow Banner mark is absent: a clean chisel-cut ragged empty square patch of bare wood with stray nail or stitch holes, and a grip wrapped in dull red cloth. These are fictional faction crests, not logos (Anthony, 12/14); keep both marks.
- Plan scope question 15 (Blackwood: world vs Ravenhold) defaults to world. If it becomes Ravenhold, change the Scope line.
- Great axe (1.50 m) and magic versions are not drawn here; magic versions are in C3.
- The sheets are AI-painted concept art for Claude Code's reference, not engineering drawings: lengths in the picture are not exactly to scale.

## Fix round (Dec 13)
- Raven fix (Dec 13 fix round): the Blackwood raven on sheet 5 (the Blackwood crossbow stock and the faction mark detail) is drawn as a raven, not an eagle. It is a flat raised silver (#C0C4C8) silhouette. Per Anthony 12/14, Claude Code remodels it from the written description (heavy straight beak, shaggy throat feathers, wedge tail), not from the sheet art. The older eagle-like version is kept in _old/ (*-eagle-v1).

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\world\blender\weapons-by-tier\ (copied from /workspace/crpg/blender-concepts/weapons-by-tier/)

## Review decisions (12/14, Anthony via Wesley)
- C1 is APPROVED as of 12/14. The "Draft, not approved." text is removed from the footer of all 5 sheets (art unchanged).
- Faction crests (Anthony, 12/14): the Blackwood raven and the Hollow Banner mark are fictional faction crests, not logos. Keep them. The no-logos rule does not apply to them.
- Raven (Anthony, 12/14): Claude Code remodels the raven from this written description, not from the sheet art: heavy straight beak, shaggy throat feathers, wedge tail; flat raised silver silhouette, wings spread, head in profile. Applies to the Blackwood shields and the Blackwood crossbow stock.
