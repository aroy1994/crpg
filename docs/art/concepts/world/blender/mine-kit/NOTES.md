Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Mine kit: concept sheets for Claude Code (Blender)

Queue row B1. Made 2026-12-13 (box, Graphic Design). Concept reference only. These are painted references for modelling, not models, and nothing was copied to Assets.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| mine-kit-A-tunnel-pieces.png | A1 straight, A2 straight timbered, A3 corner, A4 T, A5 crossing, A6 dead end, A7 ramp; A8 plan, A9 passage section |
| mine-kit-B-timber.png | B1 post, B2 frame, B3 double frame, B4 cross-braced box, B5 shoring panel, B6 lantern post + hook, B7 joint detail; B8 section, B9 frame spacing |
| mine-kit-C-rails-carts.png | C1 rail straight, C2 curve, C3 switch, C4 end stop, C5 crossing, C6 rail detail; C7 cart empty, C8 loaded, C9 wrecked, C10 hand cart, C11 cart on track, C12 wheel detail |
| mine-kit-D-props.png | D1 ladder 3 m, D2 small crate, D3 large crate + stack, D4 windlass with bucket; D5 ladder elevation, D6 crate sizes |
Dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions on painted views are approximate and come from the design brief; the drawn plan/section/elevation tiles are the sizes to build to. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 2 m module; mine cell 4 m (2 x 2 modules); passage 3.0 m wide x 2.8 m high inside the cell (0.5 m rock skirt each side).
- Rails: gauge 0.6 m, 2 m straight, rail top about 0.12 m above the tunnel floor. Timber frames every 2 m, seat plane 2.8 m.
- Pivot: tunnel cells at the floor centre of the cell; ports at the middle of each 4 m cell edge. Rails and timber pivot at the floor centre of their module. Carts and props pivot at the floor centre under the body.
- Ramp: 4 m run, 1 m rise.

## Materials and colours
Painterly hand-painted look (Owlcat Pathfinder bar, see /workspace/crpg/docs/art-direction.md): soft value shifts, strata, edge wear, darker crevices, no outlines, no plastic shine.
| Material | Hex |
|---|---|
| Dry rock A / B / C | #63584A / #63594D / #6B6052 |
| Wet rock | #51493D |
| Ore-vein rock | #645343 |
| Floor mud / wet mud | #624C35 / #3C2F21 |
| Oak, weathered / new | #5A4B3A / #976E3F |
| Rusty iron | #47382F |
| Rail iron | #504740 |
| Black iron | #342F2D |
| Rope (hemp) | #8A7049 |
| Lantern glass (warm amber mask only) | #B97122 |
Shared trims: /workspace/crpg/models/_shared/trim-sheets/arch-sheet-A-mine-v2_* and arch-sheet-A2-details_* (box).

## Triangle budget (per piece, from PLAN.md section 4)
- Tunnel cell straight / corner / T / 4-way / dead end / ramp: 1.5-2.5k / 2-3.5k / 2.5-4k / 3-5k / 2-3k / 2.5-4k. Roof cap 0.5-1.5k.
- Timber frame (post, post and lintel, brace, shoring): 150-900.
- Rail 2 m straight / curve / switch / buffer: 150-300 / 300-500 / 600 / 200.
- Ore cart empty / loaded / wrecked: 600-1.2k / 900-1.6k / 800-1.4k. Hand cart, ladder, crates, windlass: small props, aim 150-800 each.
- LOD1 (about 50 percent) for any piece over 2k.

## Guardrails
- W17: no concentric rings, no seamless dark stone (rock is lighter grey-brown with joints), no blue-white light, no violet, no glow, no gore.
- Warm magic only; none is needed here. The lantern glass is a warm amber emissive mask only.
- No amethyst or diamond. No torcs. Teen rating.
- No text, letters or numbers on any object. Cart wheels and the windlass drum are functional parts, not motifs.

## Notes for the modeller
- **Walls are rough, chisel-cut rock with timber support, not laid stone.** The painted tunnel pieces (A1-A7) read as stacked-masonry trenches; do not copy that. Build irregular cut rock faces (tool marks, uneven beds, no regular courses or mortar joints) and add timber frames for support. The open tops in the views are for readability only: the real pieces have a rock ceiling, as in the passage section (A9).
- The painted tunnel views (A1-A7) show the mood and rock character, not exact geometry: build to the grid above. Their wall tops are broken and bevelled on purpose (QC feedback on the earlier kit).
- Existing parked Blender guide: /workspace/crpg/models/mine-tunnels/ (size and grid guide only, not a final kit).
- Not drawn: lantern close-up (see B6) and a rock-surface closeup (see the walls in A1/A6 and the rock trim sheet).
