# Shields (queue item C2)

**Scope: world.** Round, heater, kite and buckler shields in four quality tiers, plus Blackwood Company and Hollow Banner versions of the round, heater and kite. No Elder Age or Skarn motifs, no glow, no text. Base shields carry no emblem. Each boss is one plain low dome with no flange, steps or rings; the rim is a plain edge band.

Concept: `docs/art/concepts/world/blender/shields/` (sheets 1 to 3, NOTES.md). The sheets are marked "Draft, not approved"; the queue lists the item as ready. Built 2026-12-13/14.

## What is here

Same layout as the other kits: `shields.blend`, `blend/`, `fbx/`, `glb/`, `textures/`, `renders/` (per piece: three-quarter, front, back, beside the 1.8 m figure; plus `_level.png` and `_close.png`), `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`.

## Tiers and variants

| Look | Face | Rim | Boss (round, buckler) | Studs |
|---|---|---|---|---|
| crude | rough uneven boards | lashed cord | lumpy dark iron | none |
| common | oak boards | iron, nailed | iron dome | none |
| fine | leather | steel | steel dome | bronze |
| masterwork | green paint (round, buckler); red-brown with a cream band across the top (heater, kite) | bright steel | bright steel dome | gold |
| blackwood | matte black, thin red border line, flat raised silver raven | iron | iron dome | none |
| hollow_banner | old red paint peeling off brown boards; on heater and kite a pale bare patch where the badge was cut away | dark iron | lumpy dark iron | none |

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| shield_buckler_common | 736 / 368 | 1024 | 0.32 x 0.11 x 0.32 | 1649 |
| shield_buckler_crude | 708 / 354 | 1024 | 0.33 x 0.10 x 0.33 | 1574 |
| shield_buckler_fine | 736 / 368 | 1024 | 0.32 x 0.11 x 0.32 | 1648 |
| shield_buckler_masterwork | 736 / 368 | 1024 | 0.32 x 0.11 x 0.32 | 1648 |
| shield_heater_blackwood | 956 / 478 | 1024 | 0.58 x 0.07 x 0.72 | 874 |
| shield_heater_common | 932 / 465 | 1024 | 0.58 x 0.07 x 0.72 | 891 |
| shield_heater_crude | 932 / 466 | 1024 | 0.58 x 0.07 x 0.72 | 881 |
| shield_heater_fine | 932 / 466 | 1024 | 0.58 x 0.07 x 0.72 | 891 |
| shield_heater_hollow_banner | 932 / 466 | 1024 | 0.58 x 0.07 x 0.72 | 891 |
| shield_heater_masterwork | 980 / 489 | 1024 | 0.58 x 0.07 x 0.72 | 891 |
| shield_kite_blackwood | 1064 / 531 | 1024 | 0.53 x 0.10 x 1.01 | 806 |
| shield_kite_common | 1040 / 520 | 1024 | 0.53 x 0.10 x 1.01 | 813 |
| shield_kite_crude | 1040 / 520 | 1024 | 0.53 x 0.10 x 1.01 | 805 |
| shield_kite_fine | 1040 / 519 | 1024 | 0.53 x 0.10 x 1.01 | 813 |
| shield_kite_hollow_banner | 1040 / 520 | 1024 | 0.53 x 0.10 x 1.01 | 813 |
| shield_kite_masterwork | 1085 / 541 | 1024 | 0.53 x 0.10 x 1.01 | 814 |
| shield_round_blackwood | 1040 / 520 | 1024 | 0.78 x 0.12 x 0.78 | 725 |
| shield_round_common | 1016 / 508 | 1024 | 0.78 x 0.12 x 0.78 | 730 |
| shield_round_crude | 988 / 494 | 1024 | 0.79 x 0.12 x 0.79 | 715 |
| shield_round_fine | 1016 / 508 | 1024 | 0.78 x 0.12 x 0.78 | 730 |
| shield_round_hollow_banner | 988 / 494 | 1024 | 0.78 x 0.12 x 0.78 | 722 |
| shield_round_masterwork | 1016 / 508 | 1024 | 0.78 x 0.12 x 0.78 | 730 |

## Sizes, pivots and orientation

- Round 0.75 m; heater 0.55 × 0.70 m, curved 3.5 cm; kite 0.50 × 1.00 m, curved 5 cm; buckler 0.30 m. Boards are 2 cm thick; with the rim the edge is about 3 to 3.5 cm.
- The front faces +Y, the top is toward +Z. Pivot at the grip centre on the back: the middle of the iron grip bar on the round and buckler, and 3 cm behind the boards at the centre on the heater and kite.
- Backs: round has an iron grip bar and two arm straps; buckler has the grip bar only; heater has a forearm strap, a hand strap and a brace strap; kite adds a long shoulder strap.

## Departures from the concept and the brief

1. **Round shields have upright boards, not radial ones.** Radial boards meet at a point and their joints draw a wheel; upright boards match sheet 2's detail panel.
2. **Edges are thinner than the NOTES' 4 to 5 cm** (about 3 to 3.5 cm), which reads better at this size.
3. **The raven is built from flat angular shapes**: perched, in profile, heavy beak, wedge tail. It is plainer than sheet 3's feathered bird. It is my own shape; an approved vector silhouette would replace it.
4. **The Hollow Banner patch is a plain ragged-edged area of bare wood** standing slightly proud of the paint, not a cut-through hole (sheet 3 shows both). The round Hollow Banner shield has no patch, as on the sheet.
5. **Triangle counts are under the 1000 to 2500 range**; no LOD2. No trim sheets; scripted, baked detail.
6. **Studs and rivets are baked into the textures**, not modelled.
7. **Faction marks wait on the "no logos" question** the NOTES flag.

## What a reference would have improved

- The Unity shield socket (forearm position and angle) to confirm the pivot.
- A vector raven silhouette, and a ruling on cut-through versus bare-patch for the Hollow Banner mark.
