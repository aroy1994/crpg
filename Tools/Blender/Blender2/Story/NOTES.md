# Section 2.6: Story (12 old pieces: 9 rebuilt, 3 covered by Market)

The old Story objects (`Tools/Blender/build_kit.py`, "Story props") rebuilt from the docs: `docs/world` (Readables,
Heraldry and Symbols, Starting Town and First Dungeon) and `docs/story` (the quest outline). Each keeps its **name,
size (props exact: fitted to the old bounding box; the barn within 2 %) and pivot**. Props are built like the 14
December clutter kit (low mesh + high mesh baked into per-piece maps); the tithe barn is a building on the shared
library like the Town set (metric UVs, library slot names, `wear` colours). **No text anywhere**: letters, ledger
and order are blank paper or closed.

## Skipped: the three Story market stalls

`market_stall_cloth`, `market_stall_produce` and `market_stall_tools` are not rebuilt: section 2.3 (Market) already
rebuilt the market's stalls, and the Story ones were the same stalls under story names. Batch 11 should point them at
the Market pieces:

| Old Story piece | Use instead | Old size | New size | Change |
|---|---|---|---|---|
| market_stall_cloth | `Market/fbx/stall_cloth.fbx` | 2.70 × 2.50 × 1.59, centre z -0.09 | 3.10 × 2.54 × 1.85, centre z 0.09 | +15 % wide, +2 % tall, +16 % deep |
| market_stall_produce | `Market/fbx/stall_produce.fbx` | 2.70 × 2.50 × 1.59, centre z -0.09 | 3.10 × 2.54 × 1.92, centre z 0.12 | +15 % wide, +2 % tall, +21 % deep |
| market_stall_tools | `Market/fbx/stall_tools.fbx` | 2.70 × 2.50 × 1.59, centre z -0.09 | 3.10 × 2.54 × 1.85, centre z 0.09 | +15 % wide, +2 % tall, +16 % deep |

They are bigger than the old Story stalls: check the scenes that place them (about 0.2 m more each side and 0.2–0.3 m
more depth, the counter now nearer the old centre line), or scale them 0.87 in x and z if a tight spot needs the old
footprint. None of the 14 December sets replaces any other Story piece (`clutter` strongbox_iron is 0.51 m and
`guild-interior` has no chest, cot, ledger, letters or badge at these sizes).

## Files

```
Story/
  common.py, pieces.py, build.py, run.sh   the 8 baked props (as Dressing; ./run.sh [piece ...])
  barn.py          the tithe barn, on the building library
  build_barn.py    builds it (LOD0, LOD1, FBX, previews, report)       ./run.sh barn [--lod1]
  townlib.py, parts.py, detail.py   copies of ../Town's (townlib reads the town_detail atlas from ../Town/maps)
  fbx/  glb/ (props only)  maps/ (props only)  blend/  previews/  review/  report/
```

## Pieces

Size is x wide × y tall × z deep in Unity metres.

| Piece | Old size | New size | Tris old → LOD0 / LOD1 | Maps | What it is (source) |
|---|---|---|---|---|---|
| sealed_order | 0.33 × 0.13 × 0.13 | same | 52 → 352 | 512 | Lady Thorne's order (R1): a parchment roll tied with green ribbon, the green wax seal with three thorns standing against it. |
| letters | 0.39 × 0.07 × 0.41 | same | 60 → 888 | 512 | Evidence-room papers (R8, R9): fanned loose sheets, two folded letters sealed in black wax, a bundle of folded letters tied with cord. Blank. |
| ledger | 0.31 × 0.07 × 0.40 | same | 24 → 268 | 512 | A closed account book: worn leather boards, rounded spine, brass corners, a tan strap and buckle. No title, no house mark. |
| banner_badge | 0.10 × 0.02 × 0.12 | same | 64 → 300 | 256 | A Hollow Banner badge (the M3 clue): rough-cut tin, the ragged empty square, crumpled, pin underneath. |
| candle_cluster | 0.34 × 0.39 × 0.36 | same | 148 → 1,632 | 512 + Emission | Chapel candles: five tallow candles on an iron tray, drips and a pooled skin of wax, lit. The flames are the only emissive part (warm). |
| chapel_cot | 0.80 × 0.70 × 2.00 | same | 84 → 780 | 1K | Infirmary cot: oak frame and slats, a linen straw tick, a pillow at +y (the head), a grey wool blanket folded at the foot. |
| strongbox | 0.72 × 0.54 × 0.52 | same | 60 → 2,100 / 1,050 | 512 | Oak strongbox: boarded body and lid, iron corners, two straps over the lid, hasp and padlock at the front, drop handles at the ends. |
| silver_chest | 1.44 × 0.71 × 1.35 | same | 256 → 2,674 / 1,336 | 1K | Blackwood silver in the evidence room: a black-stained iron-bound chest, lid thrown back, heaped with silver coin and four bars, coins spilled to its +x side; a small silver raven (wings spread) on the lock plate. |
| tithe_barn | 16.60 × 8.00 × 8.80 | 16.65 × 8.00 × 8.96 (+0.3 %, 0, +1.8 %) | 96 → 2,408 / 1,804 | library | Old Dell's tithe barn (S6, Church land): rubble walls with dressed quoins, three buttresses each long side, tall slits, a small side door (-y), stone gables with owl holes, deep thatch; the big boarded cart doors in the -x gable under a timber lintel and relieving stones, the Church's seven-rayed sun plaque above them. |

Pivots: as the old pieces (`sealed_order` and `letters` keep their off-centre old origins; `silver_chest` keeps its
centre at x 0.20, z 0.23 because the open lid and the spilled coins sit to the back and the right).

**Tithe barn materials** (FBX slot names = library names, one shared Unity material each, as Town):
`limestone_rough`, `thatch`, `trim_timber`, `trim_stone`, `iron_worn`, `town_detail` (the sun plaque and the owl-hole
soot). `wear` vertex colours as Town's (linear, the FBX's only colour layer; R damp at the wall foot, G grime under the
eaves and round the doors, B moss on the thatch, strongest on the north (-y) slope); the 4th preview panel shows it raw.

## Review rounds

1. First build: silver chest lid hinged the wrong way (it swung over the front), the hoard was a smooth silver egg, the
   ledger's spine sat beside the book; badge, order, candles, cot read well; letters had dark edge streaks.
2. Lid thrown back; a lower, wider hoard of separate coins and bars, coins less mirror-like; spine fixed; letters cage
   widened; the strongbox's straps stood off the box as fins (fixed with rounded strap paths that follow the faces) and
   its ends read as end grain (now boarded); the barn's side door moved off a buttress and the preview turned to show the
   cart doors.
3. Silver chest rebuilt with cheap coin meshes (the turned-solid helper made a hoard of millions of vertices); all
   re-checked from the game angle.

## Defaults and choices (no questions asked)

- `sealed_order`: R1 says *folded paper*; the old piece's size (0.33 × 0.13 × 0.13) is a roll, so it is a roll. A flat
  folded letter would be about 0.2 × 0.01 × 0.15 if the owner prefers the doc's wording (the scene would need moving).
- `banner_badge`: the old badge was a ring; the heraldry doc gives the Hollow Banner's mark as a ragged empty square, and
  rings and penannular shapes are out, so it is a tin square with its middle cut out.
- `letters`: R8's seals are black wax *with the silver raven*; at 3 cm across the raven would not read, so the seals
  are plain black (a decal or a larger seal can add it).
- `ledger`: neutral (no house colours), so the same model serves the paymaster's and Penn's books.
- `silver_chest`: the raven plate marks it as Blackwood's, as the evidence room needs.
- `tithe_barn`: thatch (as the old piece's roof shape), doors where the old ones were (-x gable); the plaque is the
  Church's seven-rayed sun because the barn is Church land (S6).

## Still off

- `silver_chest`: the heap is a mound with coins scattered on it (not every coin modelled); fine from the game camera,
  plain close up.
- `letters`: the black seals are plain (see above); dark lines along one edge of several folded packets (a bake artefact where the packets overlap); small at game distance.
- `strongbox` went just over 2k triangles (the rounded straps), so it has a LOD1 it hardly needs.
- `tithe_barn`: no interior (as the old one); doors are closed. The gable stone reads a little lighter than the long
  walls in full sun (same material; the long walls carry more damp in `wear`).

## FBX check

`"blender.exe" --background --factory-startup --python ../_props/check_fbx.py -- <set folder>` re-imports every FBX as
`old_sizes.md` was measured: every piece matches its old size, lowest point and centre (the tithe barn within 2 %,
see above); one UV layer each; no colour layer except the tithe barn's `wear`.
