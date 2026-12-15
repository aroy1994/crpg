# Props — Blender-2 section 3 (new props for release 1)

33 new pieces in five groups, plus a "use" list of existing pieces that already are a section-3 item.
Built 2026-12-14 with one Blender process at a time (the Mine/Figures worker ran alongside).

## How it is built
- `build.py` + `common.py` + `pieces_lore.py`, `pieces_story.py`, `pieces_night.py`, `pieces_town.py`: the 14 Dec
  prop pipeline (`../_props/props.py` exec chain and `../_lib`), each piece baked from a high poly to its own maps:
  `maps/T_<piece>_BaseColor / Normal / Mask (R metal, G AO, B detail, A smoothness) / ORM` and `_Emission` on the two
  torch pieces only. `newbuild.py` is a copy of `_props/propbuild.py` without the old-bounds fitting (these are new
  pieces), with close-up panels for pieces under 0.8 m and a night panel for lit pieces.
- `Breach/build.py`: the two mended ward stones, built on the Elder set's own code (imports `../../Elder/elderlib.py`,
  `shapes.py`, `pieces.py`), so they share its slots (`elder_stone`, `elder_detail`, `elder_glow`, `elder_frost`),
  metric UVs, `wear` colours, atlas and FBX axes. No GLB (as Elder).
- Run: `./run.sh [piece ...] [--g=lore|story|night|town] [--norender]`, `./run.sh breach [piece ...]` (logs in `log/`).
- Output: `fbx/<piece>.fbx` (Y up, 1 unit = 1 m, LOD0 and `_LOD1` when LOD0 > 2k tris), `glb/<piece>.glb` (baked
  pieces), `previews/<piece>.png` (three-quarter at the game camera's ~50°, front, side, 1.8 m figure; close-ups for
  small pieces; a night panel for torches and the stones), `report/<piece>.json`, `blend/`.
- Front faces -Y. Pivot on the base centre, except: hanging shop signs (pivot at the hinge, the board hangs below it,
  same as Life's `hanging_sign_board`), `door_brace` (the door's inside face at floor level, middle of the door),
  `notice_sheet(s)` (bottom centre of the sheet, standing on a board face at y = 0).
- No text or legible marks anywhere: letters, notes, notices, signposts and the gate board are blank or carry
  scribble rows only; Unity adds words where needed.

## Pieces
Sizes are Unity order: x wide, y tall, z deep (m). Tris LOD0 / LOD1. Maps are per-piece bakes unless noted.

### Lore books and notes (`--g=lore`)
| Piece | What | Size | Tris | Maps |
|---|---|---|---|---|
| letter_seal_thorne | folded letter, green wax, House Thorne's three white thorns (R1-style folded order) | 0.16 × 0.009 × 0.105 | 244 | 512 |
| letter_seal_raven | folded letter, black wax, House Blackwood's silver raven | 0.16 × 0.009 × 0.105 | 244 | 512 |
| letter_seal_ray | folded letter, gold-brown wax, the Church's Sevenfold Ray | 0.16 × 0.009 × 0.105 | 244 | 512 |
| letter_seal_collegium | folded letter tied with blue ribbon, blue wax, open book with a key | 0.16 × 0.009 × 0.133 | 488 | 512 |
| lore_book_open | open book on its back, one page turning, ribbon marker | 0.456 × 0.116 × 0.358 | 464 | 512 |
| note_loose | a loose sheet with scribble rows | 0.15 × 0.007 × 0.11 | 108 | 256 |
| rubbing_cloth | charcoal rubbing on cloth (an Elder inscription, rows of pale strokes on black) | 0.56 × 0.014 × 0.42 | 248 | 512 |
| notice_sheet | one notice-board sheet, pinned, standing | 0.20 × 0.27 × 0.007 | 192 | 256 |
| notice_sheets | five overlapping sheets for a notice board | 0.68 × 0.448 × 0.011 | 960 | 512 |

### Story (`--g=story`)
| Piece | What | Size | Tris | Maps |
|---|---|---|---|---|
| evidence_chest_open | the evidence chest opened (strongbox size): lid back, open padlock, ledger, sheets, tied bundle, two raven-sealed letters | 0.737 × 0.877 × 0.736 | 2140 / 1070 | 1K |
| purse_letter | Blackwood's purse folded in a letter (R19): cream paper parcel, black raven seal, the purse's tied neck out of one end | 0.17 × 0.049 × 0.156 | 1512 | 512 |
| raven_badge | the dropped silver-raven badge (`item.dropped-raven-badge`): silver heater shield, red border, black field, silver raven, pin | 0.049 × 0.01 × 0.054 | 260 | 256 |
| penn_ledger | Osric Penn's ledger: Fennimore purple, gold tooled border and scales, gilt edges, brass clasp (distinct from Story's plain `ledger`) | 0.208 × 0.049 × 0.27 | 440 | 512 |
| vettel_note | Vettel's charcoal note: creased greasy paper, three charcoal scrawls | 0.13 × 0.008 × 0.085 | 656 | 256 |
| coombs_notebook | Coombs's greasy notebook: leather wrap, thong tie, pencil stub | 0.12 × 0.033 × 0.154 | 744 | 512 |

### The Night Before (`--g=night`)
| Piece | What | Size | Tris | Maps |
|---|---|---|---|---|
| barricade_trestle | two sawhorses, three planks across the front, one leaning | 2.405 × 1.074 × 1.182 | 760 | 1K |
| barricade_heap | the Dressing outdoor table tipped on its side, two barrels, a crate, three grain sacks | 2.79 × 0.899 × 2.059 | 3140 / 1570 | 1K |
| cart_overturned | Dressing's handcart (same parts and scale) on its side, bed as a wall to -Y, a loose sideboard, two spilled sacks | 3.151 × 1.392 × 2.594 | 2640 / 1320 | 1K |
| door_brace | oak bar in two iron brackets at 1 m, two raking shores wedged under it, floor cleat (no door: it braces the scene's door) | 2.001 × 1.1 × 1.321 | 696 | 1K |
| torch_dropped_lit | a dropped torch still burning; the flame (`flame_torch`, orange to red) is the only emissive part | 0.545 × 0.255 × 0.112 | 820 | 512 + Emission |
| torch_dropped_out | a burnt-out dropped torch, charred head, ash | 0.542 × 0.087 × 0.107 | 248 | 512 |
| torches_scattered | three dropped torches, one lit | 1.084 × 0.255 × 0.853 | 1316 | 1K + Emission |

### Town (`--g=town`)
| Piece | What | Size | Tris | Maps |
|---|---|---|---|---|
| shop_sign_anvil | Ironvein Smithy: steel anvil and hammer on dark red | 0.90 × 0.83 × 0.072 | 1092 | 1K |
| shop_sign_bottle | Pike's Remedies: green flask, cork and leaf on cream | same | 1092 | 1K |
| shop_sign_sheaf | Hesketh's Wares: bound wheat sheaf on green | same | 1092 | 1K |
| shop_sign_coin | Counting-House: gold coins, Fennimore scales on the coin, on purple | same | 1092 | 1K |
| shop_sign_bed | rooms (the Lucky Strike's lodging or any inn): bed and red blanket on blue | same | 1092 | 1K |
| shop_sign_ray | chapel stores: the Sevenfold Ray in gold on white | same | 1092 | 1K |
| shop_sign_lucky_strike | the Lucky Strike: gold pick striking a pale star, three sparks, on dark green | same | 1092 | 1K |
| signpost_fingerpost | oak post with three blank lime-washed pointing arms, stones at the foot | 1.483 × 2.53 × 1.035 | 1184 | 1K |
| gate_board | the mine gate's "Going in alone?" board, blank, on two posts under a pent roof | 1.809 × 2.087 × 0.476 | 820 | 1K |

All shop signs: Life's `hanging_sign_board` remade (0.90 × 0.82 board, two chains 0.6 m apart, picture on both faces,
reading the right way round from each side); they hang from Life's `hanging_sign_frame` arm.

### The Breach (`./run.sh breach`)
| Piece | What | Size | Tris | Maps |
|---|---|---|---|---|
| ward_stone_mended | ward_stone_shattered's halves set back together: channels lit, closed ring whole, a jagged dark seam with a ward-light thread down front and back and round the shoulder, two small fading frost patches | 1.445 × 1.83 × 1.175 (frost patches widen the box; the stone is Elder's 1.1 m foot) | 3668 / 1940 | Elder library + `elder_detail` atlas (polish pass: Elder's reshaped stone, worn channels, new seal; see `../Elder/NOTES.md`) |
| ward_stone_hero_mended | the M6 stone after M6_Mend: the dais rings lit again, the 1.5× stone whole with its seams showing | 3.4 × 2.745 × 3.4 | 5588 / 2900 | same |

## Use existing pieces (no new model)
- Closed book: `clutter` `book_clasped` / `book_plain` (Tools/Blender/Models/clutter).
- Rolled scroll: `clutter` `scroll_tied` / `scroll_roll`; a sealed roll: Story `sealed_order`.
- Plain parchment sheet: `clutter` `parchment_sheet` (note_loose is the scribbled one).
- Evidence chest, closed: Story `strongbox`. Evidence letters (plain black seals): Story `letters`.
- Paymaster's / neutral ledger: Story `ledger` (Penn's is `penn_ledger`).
- Hollow Banner badge: Story `banner_badge`.
- Upright handcart: Dressing `cart`. Barrels, crates, sacks loose: `clutter` / Dressing.
- Unlit torch on a wall or in a hand: `clutter` `torch_unlit`.
- Hanging sign bracket: Life `hanging_sign_frame`; the old pick-and-shovel board: Life `hanging_sign_board`.
- Ward stones whole / cracked / broken: Elder `ward_stone_whole`, `ward_stone_cracked`, `ward_stone_shattered`; the
  hero stone: Elder `ward_stone_hero` (never broken) and `ward_stone_hero_broken`.
- Sealed door: Elder `elder_sealed_door` (and `elder_door_open`). Warden's alcove: Elder `warden_alcove`.

## Defaults chosen
- Seals: Thorne green wax with three white thorns; Blackwood black wax with a silver raven in relief; Church
  gold-brown wax with the Sevenfold Ray drawn as the heraldry doc's ring with seven short rays (the one ring motif
  allowed outside Elder pieces); Collegium blue wax with an open book and a key, blue ribbon.
- Sign-to-shop mapping: anvil = Ironvein Smithy, bottle = Pike's Remedies, sheaf = Hesketh's Wares, coin = the
  Counting-House (Fennimore purple), bed = rooms/inn, ray = chapel stores, Lucky Strike = its own sign. Ground colours
  chosen per shop; pictures outlined dark so they read from the game camera.
- The coin sign shows Fennimore's scales on the coin, not rings (rings are Elder-only).
- The mended stones keep the break visible as a lit seam ("mended and still open"), with only a little frost left.
- Night Before timber is Old Dell silvered oak like Dressing; barricades face -Y (the attackers' side).
- Torch flames use a new `flame_torch` material (warmer and redder than the candle `flame`), emission strength 1.2.

## Still off
- Small items read as shapes from the game camera; their detail is for close-ups and inventory. The raven badge's
  raven is slightly stepped at 256 px (raise to 512 if it is used as an inventory icon model).
- `lore_book_open`'s turned page is a little grey-white against the cream pages; `letter_seal_raven`'s raven is a
  bit busy at this scale.
- Fixed (polish pass, 14 Dec): `cart_overturned`, `door_brace` and `barricade_heap` used to dip 2–4 cm below z = 0 at chipped corners. `pieces_night.ground_trim()` now flattens every low and high vertex below z = 0 onto the ground before the bake, so all three rest exactly on z = 0 (lowest 0.000; heights 1.392, 1.1 and 0.899 m, which were 1.428, 1.133 and 0.92 including the dip). Re-rendered; nothing floats. None of them is meant to sit in mud: sink them in Unity if a scene wants that.
- `door_brace` has no door: it needs a door 1.6 m wide or more behind it (brackets at x = ±0.78).
- The mended seams on the stones are surface strips (no geometry split); the shoulder seam runs round the whole egg.
- Torch flames are static meshes; flicker and a point light are for Unity.
- Reference pictures that would have helped: the owner's idea of each shop sign, House Blackwood's badge, and how
  visible the mended ward stone's scar should be.
