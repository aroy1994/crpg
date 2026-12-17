Scope: Skarn

# Barrow guardian notched sword and round shield (C2b) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-13 by Graphic Design (Blender lane 2) from the Track C plan. Nothing is posted or sent. Anthony's OK, relayed by Wesley, is still needed.

## Sheets (each 2048 x 2048 PNG, 4 panels: front/side, 3/4 or top, detail callout)
- `barrow-guardian-arms-01-notched-sword.png`: notched sword: front and side elevations, 3/4, notch/guard/grip/pommel detail, scale guide with the 2.5 m guardian
- `barrow-guardian-arms-02-round-shield.png`: round shield: front, back, edge-on, 3/4, boss and rim detail, scale guide with the guardian

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box points at the detail panel. Labels exist only on the sheet; no object carries text or a logo.

## Source and look

- Matches the Meshy barrow guardian (/workspace/crpg/meshy-refs/barrow-guardian/, Scope: Skarn): a hulking 2.5 m construct of mossy granite slabs with pitted bronze and rusted iron plates and a closed Nordic bronze helm. The arms are Nordic bronze-age pieces: pitted green-brown bronze, rusted iron, weathered dark wood, moss and peat stains.
- Hands are plain open slab hands; the sword and shield are separate Blender props the guardian carries (a socket on the right hand for the sword, the left forearm for the shield).

## Dimensions (metres, design targets; sized for a 2.5 m guardian)

| Piece | Size |
|---|---|
| Notched sword, overall | 1.15 long (blade about 0.85, hilt and pommel about 0.30), blade 0.14 wide at the belly, 0.02 thick at the midrib |
| Sword notches | about 8-10 rough notches per edge, 1-3 cm deep, irregular spacing (chips, not teeth, not a saw) |
| Round shield | 0.95 diameter, 0.05 thick planks, plain dome boss 0.20 wide x 0.08 high, depth overall about 0.10 |
| Guardian (scale reference) | 2.5 high, about 1.3 across the shoulders |

## Design rules

- Sword: broad leaf-shaped bronze blade with a plain flat midrib, deliberate rough notches and chips along both edges, short heavy bronze hilt with a plain flat guard, grip wrapped in old cord, plain flat button pommel (no ring pommel, no round hole).
- Shield: radial planks, thin pitted bronze rim band with chips (a functional edge, not a motif), ONE smooth plain low dome boss of rusted iron sitting directly on the planks (no flange, steps, collar or rings), plain iron grip bar and two leather arm straps on the back. No emblem, no painted pattern.
- No carved spirals, knotwork or runes on these arms (the guardian itself has none); surfaces rough, chipped, pitted, never smooth or polished, never dark seamless stone.

## Materials and colour hexes (base colours)

| Material | Hex |
|---|---|
| bronze (pitted green-brown) | #7A6638 |
| darker bronze | #5E5030 |
| verdigris-tinged bronze | #6A7058 |
| rusted iron | #8B4A2A |
| dark iron | #4A4440 |
| weathered plank wood | #4A3A2C |
| cord wrap | #6A5A3A |
| moss | #5E6B3E |
| peat and turf stain | #4A3A28 |
| granite (guardian body, reference only) | #7C766A |
- Material variants by retexture (same mesh): follow the palette table in /workspace/crpg/meshy-refs/barrow-guardian/NOTES.md.

## Triangle budget (PLAN section 4)

- Sword 900-2000 tris; round shield 1000-2500 tris; LOD1 (about 50 percent) over 2k. Texel density 1024 px per metre for held items; 1K maps.

## Pivot and orientation (proposal)

- Sword: pivot at the grip centre, tip toward +Y in Blender, flat faces toward +/-Z. Shield: pivot at the centre of the forearm grip on the back face, front face normal toward +Y, up = +Z. 1 BU = 1 m; exports Y up. Confirm against the guardian's hand and forearm sockets.

## Guardrails (all of them apply)
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- Warm magic only: gold, ember orange, green, amber, red as small emissive-mask areas (strength 1.0 or lower); never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Marks are plain straight engraved lines and simple geometric shapes (diamonds, dots, bands, open curves); nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.

## Flags and open questions

- Scope: Skarn, as the queue row and the Meshy barrow-guardian set say (confirmed by Wesley).
- The sword's blade length is a guess scaled to a 2.5 m guardian (about 0.46 of its height). Change it if the Meshy mesh's hand size says otherwise.
- The sheets are AI-painted concept art, not engineering drawings.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\skarn\blender\barrow-guardian-arms\ (copied from /workspace/crpg/blender-concepts/barrow-guardian-arms/)
