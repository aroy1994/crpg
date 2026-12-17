Scope: Elder

# D10 Elder regalia - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Track D row D10, approved by Anthony via Wesley 2026-12-14 9:11 AM CT. Made by Graphic Design (Blender lane 2). Nothing is posted or sent.

Personal CRPG concept work (Anthony-approved exception), not City work, not canon. Source art and lore: /workspace/crpg/concepts/elder-age/ (sheets regalia-crown-of-rings-01.png, regalia-hand-of-ash-and-shadow-glass-01.png, regalia-voice-stone-01.png and its NOTES.md), /workspace/crpg/docs/art-direction.md. Dimensions follow the existing Blender kit notes where one exists (/workspace/crpg/models/regalia-crown-of-rings, regalia-hand-of-ash-and-shadow-glass and regalia-voice-stone (earlier kits, not rebuilt; do not reuse their Emission maps)).

## Sheets (each 2048 x 2048 PNG, 4 panels)
- `elder-regalia-01-crown-of-rings.png`: Crown of Rings, SIMPLIFIED (3 identical plain flat bands on a plain disc plinth): 3/4 view, front and side elevations, top plan, plain band detail, sizes, kit and colours
- `elder-regalia-02-hand-of-ash.png`: Hand of Ash: 3/4 view, front and side elevations, palm window detail (ash and gold strap), sizes, kit and colours
- `elder-regalia-03-shadow-glass.png`: Shadow-Glass mirror: 3/4 view, front and side elevations, frame and stand detail, sizes, kit and colours
- `elder-regalia-04-voice-stone.png`: Voice Stone on its slab: 3/4 view, front and side elevations, top plan, the three open arcs, sizes, kit and colours

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box marks a detail. Labels exist only beside the pictures; no object carries text or letter-like marks. There are no people or silhouettes in the art.

## Brief

- Three Elder Age regalia, shown on four sheets (one per object, the Hand and the Shadow-Glass on their own sheets). All are small hand-sized props. None is worn: no people, no head, no silhouettes in the art.
- **Crown of Rings: MUCH SIMPLER (owner-approved Track D fix 2, 12/14).** The concept was a low wide crown of interlocked thin rings on a carved plinth. It is now: three IDENTICAL plain flat pale-metal bands (one band mesh used three times, each turned 120 degrees and tilted 25 degrees from the next), no engraving, no jewels, no points, on a PLAIN round disc plinth with one chamfer (no arches, no hollow, no carved panels). If Claude Code needs it simpler still, a single flat band on the plinth is acceptable as a fallback; tell Graphic Design rather than adding detail.
- **Hand of Ash:** a pale-metal open hand raised palm-forward on a round turned stone foot; a round window in the palm holds flat matte grey ash (not shiny, not a mirror); crude uneven hammered gold bands wrap the wrist and one strap runs up to the window.
- **Shadow-Glass:** a round flat matte near-black glass in a plain stepped pale-metal ring frame on a dark Elder stone stand. The 'reflects a slightly different room' idea is a later Unity reflection job, not painted or modelled.
- **Voice Stone:** a smooth dark egg-shaped stone about the size of two fists on a flat cold grey slab, with THREE short open carved arcs on its front face.

## Sizes (metres, design targets; the Hand, Mirror and Voice Stone follow the earlier kit notes)

| Object / piece | Size |
|---|---|
| Crown: three bands | inner diameter 0.24, each band 14 mm wide x 5 mm thick, tilted 25 deg, turned 120 deg apart; crown about 0.26 x 0.26 x 0.11 |
| Crown plinth | plain disc 0.48 dia x 0.12 high, one chamfer |
| Hand of Ash | 0.177 W x 0.177 D x 0.339 H; palm faces -Y; round foot 0.177 dia x 0.07 high is the widest part; hand about 0.12 wide |
| Hand palm window | about 0.05 dia, ash 5 mm below the rim; wrist bands about 8 mm wide, 4 uneven tilted bands plus one strap |
| Shadow-Glass | 0.600 W x 0.311 D x 0.836 H; glass 0.49 dia; frame 0.60 outer dia, about 0.04 deep; stand 0.311 dia x about 0.24 high |
| Voice Stone | 0.131 W x 0.100 D x 0.180 H, sunk 2 mm into the slab |
| Voice Stone slab | 0.331 x 0.331 x 0.030, top at Z 0.030 |
| Voice Stone arcs | 3 separate open arcs about 100 deg each, 3 mm deep x 4 mm wide, about 12 mm apart, front face only |

## Modular kit breakdown

| Object | Pieces |
|---|---|
| Crown of Rings | 2: one band mesh (instanced 3 times) + plain plinth |
| Hand of Ash | 5: hand, stone foot, 4 wrist bands + 1 strap (gold), ash disc (flat, inset) |
| Shadow-Glass | 3: frame ring, glass disc, stone stand |
| Voice Stone | 2: stone, slab (the stone also exports alone) |
- Pivots at the ground centre of each base. 1 Blender unit = 1 m.

## Materials and colour hexes (plain base colour)

| Material | Hex |
|---|---|
| dull pale metal that never rusts (crown bands, hand, mirror frame) | #B9BCB4 |
| crude gold, matte hammered, hand only | #C9A44C |
| ash, flat matte grey | #8E8E8A |
| Elder stone, dark green-black, with visible joints and wear (plinth, foot, stand) | #26362F |
| worn lighter edges | #5C6B63 |
| mirror glass, matte near-black | #15181A |
| Voice Stone, dark green-grey with pale flecks #7C8A82 | #2B3532 |
| Voice Stone slab, cold light grey | #8C918C |
- Glass and metals are plain base colour; any shine is a later material setting, never emission.

## Triangle budget (proposal)

- Crown: band 400-600 each, plinth 300-500. Hand 5000-8000 total. Mirror 3000-4500. Voice Stone 1500-2500, slab 300-600. 1K textures are enough for all (props are small).

## LODs and colliders (Claude Code, build both)

- LODs, rough guide for every piece: LOD0 = full build above. LOD1 about 40 percent of LOD0 triangles (keep silhouettes: fingers as simple capsules, bands as simple tori, no bevel chips). LOD2 about 15 percent: crown = three flat tori on a cylinder; hand = a block palm with simple capsule fingers and a cylinder foot; mirror = a thin cylinder disc on a cylinder stand; Voice Stone = a low-poly egg on a box slab. These are small props, so a billboard or cull beyond LOD2 is fine. Suggested Unity LOD switches at about 40, 15 and 5 percent screen height (tune in the LOD group).
- Colliders: simple only, no mesh colliders. Crown: one cylinder or box over the plinth (bands need none). Hand: one box for the hand plus one cylinder for the foot, or a single convex hull. Mirror: one thin box or cylinder for the frame plus one cylinder for the stand. Voice Stone: one convex hull (or a capsule) for the stone, one box for the slab.

## W17 conflicts with the Elder Age concept, and how the sheets resolve them

- **Concentric rings.** The Crown of Rings is interlocking tilted rings, never nested concentric rings, and it is now just three identical plain bands. The Voice Stone concept had fine concentric ring carvings; they are REPLACED by three separate open arcs (not closed, not concentric). The Hand's palm window and the mirror frame are single rings (one round window, one stepped frame), not concentric patterns. FLAG for Wesley and Anthony: the Voice Stone carving changed from the concept.
- **Violet glow.** The Voice Stone concept has a faint violet glow inside (and the earlier kit bakes an Emission map at strength 0.9). REMOVED: no glow, no emissive, no violet. Do not reuse that Emission texture. Any glow is a later Unity VFX. FLAG.
- **Seamless dark stone.** Plinth, foot and stand keep the Elder dark green-black colour but show visible block joints, worn lighter edges and small chips. The Voice Stone is dark green-grey with pale flecks and a light-grey slab, not seamless black. FLAG.
- **Mirror star.** The concept has a tiny 4-point star on the frame (an allowed Elder motif); left out here, as in the earlier kit, so nothing reads as a mark or point.
- **Mirror reflection.** The dim stone room in the mirror is not drawn; use a Unity reflection or render texture later.
- **Crude gold.** Gold is allowed here as plain matte hammered colour (#C9A44C), no shine map that reads as glow.

## Guardrails (all of them apply, rules of 12/14)

- No text or letter-like marks on any object. Engraving is plain geometric only: straight lines, joints, bands, dots, open arcs. Carvings never show faces (Elder rule: hands, doors and stars only, none used here unless a sheet says so).
- No glow and no emissive anywhere: no emission maps, no emissive strength, no glow meshes, halo planes or baked bloom sprites. Any glow is a later Unity VFX. Colours are plain base-colour paint.
- W17: no concentric rings (see the conflict list above for what is kept and why), no seamless dark stone, no blue-white light, no violet or purple, no gore. Rating: Teen.
- Original designs only; do not copy Owlcat, Paizo, other games or any artist. Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no visible tiling. Elder Age stone is the one place dark green-black stone is allowed (art direction section 2), with visible joints per the conflict list.
- Never write to C:\Users\antho\CRPG\Assets and never open Unity: these are concept files only.

## Flags and open questions

- The Crown of Rings is deliberately very plain (Track D fix 2). Art views are AI-painted and approximate; where views differ, build to the numbers and the description above.
- Side views are approximate; the hand's side view is turned slightly toward the viewer.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\elder-age\blender\elder-regalia\ (copied from /workspace/crpg/blender-concepts/elder-regalia/)
