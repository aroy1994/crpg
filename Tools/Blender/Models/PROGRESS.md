# Blender models: progress

Shared settings are in [UNITY-NOTES.md](UNITY-NOTES.md).

## 2026-12-13: setup

- Wrote UNITY-NOTES.md.
- Added `Tools/Blender/Models/` binary rules to `.gitignore`.
- Branch: `art/blender-models`.

**The inputs don't match the brief yet:**
- There's no `docs/art/concepts/<scope>/blender/<item>/` folder, so there are no per-item NOTES.md files with dimensions, colour hexes, grid, pivot or triangle budget.
- There's no `docs/art-direction.md` and no `docs/art/concepts/blender-queue.md`.

**What exists:**
- One multi-view PNG sheet per set (no text, so no dimensions on them).
- NOTES.md only for `skarn/` and `creatures/`.
- Snapping and size specs in the old kits' NOTES under `Tools/Blender/Imported/` (size guides only).
- Closest art-direction docs: `docs/world/elder-age-look.md` and `docs/world/heraldry-and-symbols.md`.

## Concept sets found

| Set | Sheet | Scope | NOTES.md |
|---|---|---|---|
| ravenhold-wall-kit | ravenhold/ravenhold-wall-kit-01.png | Ravenhold | none (old kit NOTES has the 4 m snap spec) |
| ravenhold-gatehouse | ravenhold/ravenhold-gatehouse-01.png | Ravenhold | none |
| raven-tower-top | ravenhold/raven-tower-top-01.png | Ravenhold | none |
| moor-farmstead | ravenhold/moor-farmstead-01.png | Ravenhold | none |
| blackwood-hall-furniture | ravenhold/blackwood-hall-furniture-01.png | Ravenhold | none |
| moor-and-slate-props | ravenhold/moor-and-slate-props-01.png | Ravenhold | none |
| elder-stair-and-bridge | elder-age/elder-stair-and-bridge-01.png | Elder | none |
| elder-vault-door | elder-age/elder-vault-door-01.png | Elder | none |
| elder-reliquary-plinth | elder-age/elder-reliquary-plinth-01.png | Elder | none |
| regalia-crown-of-rings | elder-age/regalia-crown-of-rings-01.png | Elder | none |
| regalia-hand-of-ash-and-shadow-glass | elder-age/regalia-hand-of-ash-and-shadow-glass-01.png | Elder | none |
| regalia-voice-stone | elder-age/regalia-voice-stone-01.png | Elder | none |
| skarn-hall | skarn/skarn-hall-01.png | Skarn | skarn/NOTES.md (QA notes only) |
| skarn-longship | skarn/skarn-longship-01.png | Skarn | skarn/NOTES.md |
| skarn-props | skarn/skarn-props-02.png (the -01 sheet failed the W17 audit) | Skarn | skarn/NOTES.md |
| barrow-no-one-enters | skarn/barrow-no-one-enters-02.png (the -01 sheet failed the W17 audit) | Skarn | skarn/NOTES.md |
| Weapons: wren-longsword, wren-shield, hollow-banner-archer-bow, hollow-banner-cutthroat-knife, blackwood-man-at-arms-spear | world/meshy-refs/<item>/ (front, side, back and 3/4 PNGs) | World | none |
| Props: barrel, crate, handcart, market-stall, old-dell-house | world/meshy-refs/<item>/ | World | none |

**Left out:** `creatures/` and the character refs in `world/meshy-refs/`. CLAUDE.md keeps Blender off faces, bodies and character animation; they go through the Meshy pipeline.

## Proposed order

The brief's order is kit pieces, then weapons, then props.

1. **Kit pieces:**
   1. ravenhold-wall-kit
   2. ravenhold-gatehouse
   3. raven-tower-top
   4. elder-stair-and-bridge
   5. elder-vault-door
   6. skarn-hall
   7. moor-farmstead
   8. barrow-no-one-enters
2. **Weapons:**
   1. wren-longsword
   2. wren-shield
   3. blackwood-man-at-arms-spear
   4. hollow-banner-archer-bow
   5. hollow-banner-cutthroat-knife
3. **Props and clutter:**
   1. elder-reliquary-plinth
   2. regalia-voice-stone
   3. regalia-crown-of-rings
   4. regalia-hand-of-ash-and-shadow-glass
   5. blackwood-hall-furniture
   6. moor-and-slate-props
   7. skarn-props
   8. skarn-longship
   9. old-dell-house
   10. market-stall
   11. handcart
   12. barrel
   13. crate

## Log

| Date | Item | State | Notes |
|---|---|---|---|
| 2026-12-13 | (setup) | done | UNITY-NOTES.md, .gitignore, this file. Modelling waits on the owner's answer about the missing specs. |

## 2026-12-13: B1 mine kit — built

The queue (`docs/art/concepts/blender-queue.md`) and the first NOTES-backed concept folder arrived, so the notes above about missing inputs no longer apply to B1.

- **Item:** B1 mine kit, Scope: world. 29 pieces in [mine-kit/](mine-kit/README.md): 7 tunnel cells, 2 roof caps, 6 timber pieces, 5 rail pieces, 4 carts, ladder, 3 crate props, windlass.
- **Pipeline:** shared library `_lib/mk.py` (low mesh + scripted high mesh, Cycles bakes for normal, AO, curvature, colour, roughness, metal; BaseColor, Normal, Mask, ORM out; LOD1; FBX + GLB; three preview renders). `kit3.py` was not used.
- **Review rounds:** three. Round 1 (six test pieces): plain timber, floating ore, striped rope, dark crate ends. Round 2 (all 29): the walls read as laid masonry and the roof as crazy paving, both against the NOTES, so the rock was rebuilt as continuous broken facets with pick scallops, and the closed-cell cracks became open wandering lines. Round 3: softened the edge highlights on rock, fixed the crate ends, assembled the demo level.
- **Still weak:** rock texel density (175–300 px per m), no shared trim sheets, switch over its triangle budget. All listed in the README.
- **Not done:** nothing imported into `Assets/`; not checked in Unity (needs the owner's say-so).

## 2026-12-13: B2 Silverdell house interior — built

- **Item:** B2, Scope: world. 27 pieces in [house-interior/](house-interior/README.md): walls (plain 2 m and 4 m, doorway, window, brick and wattle infill, low cutaways), corner post, floors, ceiling, two stairs, five roof pieces, gable end, chimney, door leaf, shutters, casement window, hearth.
- **New in the library:** `_lib/surf.py` (flat surfaces with baked patterns: coursed stone, slates, planks, plaster, wattle, leaded panes, and their materials) and `_lib/assemble.py` (kit blend + demo render from a `demo.py`).
- **Review rounds:** two. Round 1: stone too regular and one tone, plaster flat, slates too pale. Round 2: slates and flagstones too large; hearth had an open gap. Fixed, then checked assembled as a room and a roofed house.
- **Departures:** listed in the README (flags not crazy-paving, no hearth arch, opaque glass, no trim sheets).

## 2026-12-13: B3 chapel interior — built

- **Item:** B3, Scope: world. 22 pieces in [chapel-interior/](chapel-interior/README.md): plain walls (4 m, 2 m, low), lancet wall, arcade bay, doorway (and low), pointed door, apse and its roof, buttress, floor, roof truss bay, bell turret, pew, font, offering table, altar, lectern, candle stand, Sun relief.
- **New in the library:** pointed-arch wall faces and dressed stone surrounds (in the kit's `common.py`), `surf.prism` (many-sided solids of flat faces) and `surf.cloth`.
- **Review rounds:** two. Round 1 found the font lid's boards forming concentric rings (against the W17 guardrail) and a moiré on plaster and linen; both fixed. Then checked assembled as a nave with apse and a roofed bay.
- **Guardrails checked:** Sun relief is a solid disc with exactly 7 rays, no ring; no rose window, no crosses; candles unlit; no text on the book.

## 2026-12-13: B4 guild hall interior — built

- **Item:** B4, Scope: world. 19 pieces in [guild-interior/](guild-interior/README.md): plain walls (4 m, 2 m, low), long-window wall, door wall (and low), door leaf, column with brackets, king-post truss, roof bay, plank floor, gallery, dais, stairs, long hearth, trestle table, bench, master chair.
- **Review rounds:** two. Round 1 found the window glass and wall braces buried under the plaster, and the column and gallery brackets bowing the wrong way so that they read as circles; all fixed. Checked assembled as a 6 x 12 m hall and a roofed bay.
- **Also fixed in B3:** the chapel truss's arch braces bowed sideways out of the truss plane; they now curve in it.

## 2026-12-13: B5 fences — built

- **Item:** B5, Scope: world. 10 pieces in [fences/](fences/README.md): picket, rail and wattle panels; single and double gates; line, round, corner, end and gate posts.
- **Review rounds:** two. Round 1 found the wattle reading as flat reeds; the weave was rebuilt so rods pass in front of and behind the stakes on alternate rows. Checked assembled as two runs with a corner and both gates.

## 2026-12-13: B6 bridges — built

- **Item:** B6, Scope: world. 8 pieces in [bridges/](bridges/README.md): footbridge deck, rail, pier and abutment; log bridge; trestle bridge; stone arch bridge and its approach ramp.
- **Review rounds:** two. Round 1 found the arch bridge failing to build (a bad LOD option) and the footbridge abutment open at the back; both fixed. Checked assembled over a sunk demo ground.
- **Decision for the owner:** pivots are at walking-surface height, not the underside (see the README).

## 2026-12-13: B7 docks — built

- **Item:** B7, Scope: world. 8 pieces in [docks/](docks/README.md): deck section, tall and short piles, steps, mooring bollard, small crane, boat berth, rowing boat.
- **Review rounds:** two. Round 1 found the boat hull baking black (faces wound the wrong way) and the bollard rope reading as cloth; both fixed. Checked assembled as a 6 m pier with steps, crane and bollards beside the berth and boat.
- **Track B is complete** (B1 to B7). Next: Track C, starting with C1 weapons by tier.

## 2026-12-13: C1 weapons by tier — built

- **Item:** C1, Scope: world. 51 pieces in [weapons-by-tier/](weapons-by-tier/README.md): dagger, short sword, arming sword, great sword, battle axe, war mace and spear in four tiers; halberd and glaive (common, masterwork); hand axe, great axe, warhammer, maul, two bows, two crossbows; Blackwood crossbow, Hollow Banner mace; scabbard, three arrows, bolt, quiver in four fill states.
- **Review rounds:** three. Found and fixed: axe blades straddling the haft (mirrored sweep), a faceted scabbard, leather reading as wood grain, quiver arrows leaning out sideways, a zig-zag crude dagger.
- **Library:** `mk.sweep` can now scale a profile's width and thickness apart; previews gained top, side and facing views.
- **For the owner:** the sheets are still "Draft, not approved"; the faction-mark ("no logos") question is open; triangle counts are under the NOTES' ranges.

## 2026-12-14: C2 shields — built

- **Item:** C2, Scope: world. 22 pieces in [shields/](shields/README.md): round, heater, kite and buckler in four tiers; Blackwood and Hollow Banner versions of round, heater and kite.
- **Review rounds:** two. Round 1 found rims and the red border baking black (tubes built inside out), the Hollow Banner patch facing backwards, an oversized blocky raven, and a tangled shoulder strap; all fixed.
- **For the owner:** round shields use upright boards, not radial (see the README); faction marks wait on the "no logos" question.

## 2026-12-14: C2b barrow guardian arms — built

- **Item:** C2b, Scope: Skarn. 2 pieces in [barrow-guardian-arms/](barrow-guardian-arms/README.md): notched bronze sword (1.15 m) and round plank shield (0.95 m). No carving on either, as the NOTES require.
- **Review rounds:** three. The first sword read as a saw with wood-grain bronze; chips now bite only the edge and the bronze is evenly pitted. The boss was too orange and its shading banded; both fixed.
- **For the owner:** no moss or peat staining yet; upright boards, not radial.

## 2026-12-14: C3 magic weapons — built

- **Item:** C3, Scope: world. 12 pieces in [weapons-magic/](weapons-magic/README.md): two arming swords, great sword, dagger, battle axe, mace, warhammer, maul, spear, halberd, long bow, crossbow, each with one accent colour (gold, ember, green, amber or red) as an inlaid line and a gem.
- **Review rounds:** two. Round 1 found the warhammer's gem and line merging into arrow-like shapes; the line now stops either side of the gem.
- **Library:** the bake can write a coloured Emission map (each glowing part keeps its own colour); strength is 1.0 for this kit.
- **For the owner:** emissive on or off is still an open question in the NOTES; the mask is there either way.

## 2026-12-14: C4 staves and wands — built

- **Item:** C4, Scope: world. 11 pieces in [staves-and-wands/](staves-and-wands/README.md): walking, shod, forked, wrapped, carved and ornate staves; bone, wood, brass-capped, gem-tipped and ornate wands.
- **Review rounds:** four. Fixed carving too fine to read, leather wraps sunk into the shaft, dark bake patches on the gems, and prongs that baked black (rebuilt as bent tubes). Removed small gold marks on the ornate staff that read like a letter.
- **For the owner:** the ornate staff and wand fittings are plainer than the sheet; gem glow is optional.

## 2026-12-14: C5 sun shrine and guild sign — built

- **Item:** C5, Scope: world. 9 pieces in [sun-shrine-and-guild-sign/](sun-shrine-and-guild-sign/README.md): small and large Sun shrines, Sun-plaque post, Sun emblem, wall and post guild signs (with emblem and blank), emblem plate.
- **Review rounds:** three. Fixed a dark ridge block, iron that read as wood, and added the large shrine's side walls. From the game camera the large shrine's roof hid the emblem, so the roof is shorter at the front and a small emblem plaque sits on the truss.
- **For the owner:** check the extra truss emblem and the shortened roof; guild emblem is still the placeholder.

## 2026-12-14: C6 sun artifacts — built

- **Item:** C6, Scope: world. 6 pieces in [sun-artifacts/](sun-artifacts/README.md): pendant, reliquary casket, hand censer, chalice, staff finial, standing plaque, each with the seven-ray Sun.
- **Review rounds:** three. Fixed pocked gold (new pit-free gold), emblems invisible on gold (brighter emblem gold), and ragged or black-tipped rays (rays rebuilt as exact shapes, larger maps).
- **Library:** `mat_iron` has a `pitting` option; older kits are unaffected.
- **For the owner:** pendant chain links and collar engraving were left off; see the README list.

## 2026-12-14: C7 Skarn artifacts and wayside stones — built

- **Item:** C7, Scope: Skarn. 8 pieces in [skarn-artifacts-and-wayside-stones/](skarn-artifacts-and-wayside-stones/README.md): wayside stones A (open spiral, plait band) and B (open triskele, twist band), drinking horn, knotwork axe head, bone comb, carved stave head, triskele amulet, story-stone.
- **Review rounds:** four on the stones (cobbled surface, stepped carving, holes at the broken top, too much moss), three on the artifacts (faint plait, flat-looking stave strands, horn rim baking as horn). Stone B's triskele reads as three open arms in the front render.
- **Library:** no `_lib` change. Found that `mk.sweep` can leave side faces and end caps facing opposite ways; this kit wraps it with an outward-facing fix (`pieces_skarn.py`). Sweeps with unit-sized profiles waste the texture on the end caps; use real-size profiles.
- **For the owner:** the amulet has a small hidden brace behind the hub; the stave head is slimmer than drawn; see the README list.

## 2026-12-14: C8 jewels and jewelry — built

- **Item:** C8, Scope: world. 82 pieces in [jewels-and-jewelry/](jewels-and-jewelry/README.md): 56 loose stones (seven cuts in eight colours), 6 rings, 6 amulets, 5 brooches, 4 circlets, 5 crowns.
- **Review rounds:** three on the stones (too pale and flat, faceted cabochon domes, a sunburst baked onto the loose cabochons from overlapping UVs), two on rings and amulets (needle-like claws, pearl too small, teardrop too round), three on circlets and crowns (angular scrolls, stubby leaves, the arched crown rebuilt so the arches meet under the knob).
- **Library:** `_lib/mk.py` preview camera now focuses on millimetre-sized objects and has a `drop` close-up view for pendants. No change to older kits' output.
- **For the owner:** stones are painted and opaque by design; the silver chain is a plain strand; the filigree is simpler than the sheet. See the README list.

## 2026-12-14: C9 clutter — built

- **Item:** C9, Scope: world. 151 pieces in [clutter/](clutter/README.md) from six sheets: tableware, food and cookware (27); books, scrolls and lights (22); tools, sacks and containers (27); coins, potions and bottles (27); alchemy gear, ingredients and workshop furniture (24); smithy props, tools, stock and goods (24). All lights, coals and liquids are unlit; nothing carries text or marks.
- **Review rounds:** two to three per sheet. Fixed soft lumps that baked black (low and high meshes disagreed), a black ring inside shallow dishes, a flat cut-out fish, thin box ends and book covers that baked black, black specks on wide boards (the face-orientation fix was misjudging tilted faces), blue-white glass (now grey-green), herb bundles that read as green lumps, cone-shaped punches and a scattered coal heap.
- **Library:** no `_lib` change. `clutter/common.py` adds `mat_paint`, `vessel`, `solid`, `blob`, `strap`, `slab` and an `outward` fix for `mk.box_part` and `mk.sweep` parts whose faces come out inside out.
- **For the owner:** each piece has its own small texture set rather than shared atlases; glass and potion liquid are painted, not see-through; the horn lantern was dropped; herb bundles and the bellows are the weakest pieces. See the README list.

## 2026-12-14: C9b brood-mother egg cluster — built

- **Item:** C9b, Scope: world. 4 pieces in [brood-egg-cluster/](brood-egg-cluster/README.md): a loose sac and clusters of 5, 12 (default) and 30 sacs on cave rock. Opaque, smooth, unlit; nothing inside.
- **Review rounds:** three. Fixed a smooth blob of a rock (now faceted, with the low and high meshes sharing one shape), pointed sacs (now plump ovoids), dark crescents where sacs overlapped, sacs too small on the large cluster, and trimmed the small and medium clusters to budget.
- **For the owner:** sacs on the 5 and 12 clusters are a little smaller than the single-sac size in the notes so that twelve fit on a 0.95 m rock; the large cluster uses a 2K map.
