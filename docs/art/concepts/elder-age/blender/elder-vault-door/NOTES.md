Scope: Elder

# D7 Elder vault door - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Track D row D7, approved by Anthony via Wesley 2026-12-14 9:11 AM CT. LIGHTER REDO (owner-approved Track D fix, 12/14): less mass, same ring-door design. Made by Graphic Design (Blender lane 2). Nothing is posted or sent.

Personal CRPG concept work (Anthony-approved exception), not City work, not canon. Source art and lore: /workspace/crpg/concepts/elder-age/ (sheets elder-vault-door-01.png (redo attempt 4), lightened 12/14 and its NOTES.md), /workspace/crpg/docs/art-direction.md. Dimensions follow the existing Blender kit notes where one exists (/workspace/crpg/models/elder-vault-door/NOTES.md).

## Sheets (each 2048 x 2048 PNG, 4 panels)
- `elder-vault-door-01-closed-views.png`: front elevation closed (seal marked), 3/4 view, thin side elevation and top plan, sizes, kit pieces and colours (lighter redo)
- `elder-vault-door-02-open-seal-detail.png`: half-open state, close-up of the sealed-ring sign, cutaway of the stepped ring edges, states and rules (lighter redo)

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box marks a detail. Labels exist only beside the pictures; no object carries text or letter-like marks. There are no people or silhouettes in the art.

## Brief (lighter redo)

- REDO 12/14 (Track D fix 1): the door is lighter and has less mass. The design is unchanged: an upright round stone door of three nested rings that turn inside one another, set in a round frame on a curved cradle foot, with the sealed-ring sign at the centre (a pale stone ring with ONE gap closed by a short curved plug; no crossbar, nothing theta-like).
- What got lighter: the slab is much thinner (door rings 0.3-0.5 m deep, was about 1.0), the frame is a slim band (0.28 m wide, 0.7 m deep, was 1.0 deep and much wider), the foot is smaller and lower, the stone value is a little lighter (#26362F, was #1E2B26), and the model needs fewer triangles. Ring radii, the three-ring layout and the seal are kept.
- Built upright as a wall vault door. Elder rules from the concept NOTES: no text or glyphs, no faces, no builders.

## Sizes (metres, design targets)

| Piece | Size |
|---|---|
| Whole door with frame and foot | 6.6 W x 0.7 D (foot 0.9 D) x 7.0 H |
| Frame ring (static) | outer diameter 6.6, 0.7 deep, band 0.28 wide; inner face at r 3.02 |
| Cradle foot | curved, 0.9 deep, 0.4 m high, 5.2 long at the base |
| Door (three rings together) | 6.0 diameter |
| Outer ring | r 2.06-3.00, 0.5 deep |
| Middle ring | r 1.16-2.05, 0.4 deep |
| Inner disc (carries the seal) | r 0-1.15, 0.3 deep |
| Gaps between rings | 1 cm radial |
| Seal ring | r 0.55-0.78 (outer diameter 1.56), gap 80-100 degrees at the top, plug narrower than the gap and a little prouder |
- Door centre (shared ring pivot) is 3.7 m above the ground. The side and top views on the sheet show the thin build; build to the numbers.

## Modular kit breakdown (5 pieces)

| # | Piece | Notes |
|---|---|---|
| 1 | Frame and cradle foot | static, one mesh, origin at ground centre |
| 2 | Ring_Outer | separate mesh, local origin at the ring pivot |
| 3 | Ring_Middle | separate mesh, same pivot |
| 4 | Ring_Inner (disc) | separate mesh, same pivot; carries the seal |
| 5 | Seal plug | small curved block seated in the gap; part of Ring_Inner or its own mesh |
- Rings turn about the door axis (front of the door faces -Y). Stone edges are stepped (tongue and groove) with a 1 cm gap. Face decoration is radial block joints only: no engraved concentric patterns. Open state is a separate move in Unity (slide or sink the ring set); an iris cannot be built from full rings.

## Materials and colour hexes (plain base colour)

| Material | Hex |
|---|---|
| Elder stone, dark green-black, faint pearly sheen (a little lighter than before) | #26362F |
| worn lighter edges and chips | #6E7D75 |
| joint lines and hairline cracks | #9AA39B |
| seal ring and plug, pale stone | #B2B6AA |
| backdrop on the sheets (not part of the model) | mid-grey |
- The pearly sheen is a soft painted highlight only. No emission, no light channels.

## Triangle budget (lighter)

- LOD0: frame and foot 1200-1800; each ring 700-1200; seal 200-400 (about 4500-7000 total). Textures 2K for the frame and rings, 512 px per metre.

## LODs and colliders (Claude Code, build both)

- LODs, rough guide: LOD0 = full build as above. LOD1 about 40 percent of LOD0 triangles: keep the three ring silhouettes and the seal as plain geometry, merge the stepped edges into single bevels. LOD2 about 15 percent (about 600-1000 triangles): the three rings as flat discs with a slight bevel, frame as a simple band, seal as a flat ring decal-free mesh. Switch distances are for the LOD group in Unity to tune (suggest 100 percent, 40 percent, 15 percent screen height).
- Colliders: simple only, no mesh colliders on the rings. Frame: 2 to 4 box colliders around the band or one convex hull. Foot: one box. Door: one convex hull or box 6.0 x 0.5 x 6.0 for the closed state (rings do not need their own colliders). The doorway behind the door is a trigger box or a gap in the frame colliders when open.

## W17 conflicts with the Elder Age concept, and how the sheets resolve them

- **Concentric rings.** The Elder concept IS three nested rings (concept NOTES, sheet 8). Resolution kept: the door is three separate thick, stepped, turning rings (a functional lock, like a wheel or a barrel hoop, never an engraved motif). No concentric patterns are engraved on any face. FLAG for Wesley and Anthony: the door still reads as concentric rings by design.
- **Seamless dark stone.** The concept look is very dark green-black polished stone with hairline seams. The sheets keep the colour but add visible block joints, worn lighter edges and small chips, so it is not seamless. FLAG.
- **Blue-white light channels.** The concept has very faint pale-blue hairline channels, and the earlier Blender kit /workspace/crpg/models/elder-vault-door/ bakes them as Emissive maps. Removed here: the channels become plain carved hairline grooves with no light. Do not reuse the Emissive textures from the earlier kit. Any glow is a later Unity VFX. FLAG.
- **Seal sign.** Kept exactly as the concept NOTES resolved it (ring, one gap, seated plug).
- **Half-open iris.** Shown on sheet 2 as the concept drew it, but not buildable with full rings (see the kit breakdown).

## Guardrails (all of them apply, rules of 12/14)

- No text or letter-like marks on any object. Engraving is plain geometric only: straight lines, joints, bands, dots, open arcs. Carvings never show faces (Elder rule: hands, doors and stars only, none used here unless a sheet says so).
- No glow and no emissive anywhere: no emission maps, no emissive strength, no glow meshes, halo planes or baked bloom sprites. Any glow is a later Unity VFX. Colours are plain base-colour paint.
- W17: no concentric rings (see the conflict list above for what is kept and why), no seamless dark stone, no blue-white light, no violet or purple, no gore. Rating: Teen.
- Original designs only; do not copy Owlcat, Paizo, other games or any artist. Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no visible tiling. Elder Age stone is the one place dark green-black stone is allowed (art direction section 2), with visible joints per the conflict list.
- Never write to C:\Users\antho\CRPG\Assets and never open Unity: these are concept files only.

## Flags and open questions

- The seal on the front view is drawn procedurally so the gap and plug are exact; the 3/4 view shows it only faintly.
- The side view is AI art and the top plan is drawn procedurally from the numbers; build from the metre numbers.
- Reading of 'lighter, less mass': thinner, slimmer, fewer triangles, and a slightly lighter stone value. If Anthony meant only one of these (for example only physical thickness), tell Graphic Design and the sheet is redone. The earlier thick version is kept in _old/ (v1-*).

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\elder-age\blender\elder-vault-door\ (copied from /workspace/crpg/blender-concepts/elder-vault-door/)
