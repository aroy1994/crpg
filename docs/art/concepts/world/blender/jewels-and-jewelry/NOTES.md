Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Jewels and jewelry (C8) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-13 by Graphic Design (Blender lane 2) from the Track C plan. Nothing is posted or sent. Anthony's OK, relayed by Wesley, is still needed.

## Sheets (each 2048 x 2048 PNG, 4 panels: front/side, 3/4 or top, detail callout)
- `jewels-01-gem-cuts-colours.png`: 7 gem cuts (top and side), 8 gem colours, filigree and prong-setting detail, gem sizes
- `jewels-02-rings-amulets-brooches-circlets.png`: 6 rings, 6 amulets, 5 brooches, sizes, budgets and metals
- `jewels-03-crowns-circlets.png`: 5 crowns, 4 circlets, rules

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box points at the detail panel. Labels exist only on the sheet; no object carries text or a logo.

## Gems (PLAN section 4: 7 cuts x 8 colours)

- Cuts: round brilliant (8 dia. x 5 deep mm), oval (10 x 7 x 5), cushion (8 x 8 x 5), emerald cut (10 x 7 x 4, cut corners), pear (10 x 7 x 5), cabochon (8 dia. x 4, smooth dome), rose cut (8 dia. x 3, flat base, faceted dome of triangles). Sizes are design targets for a loose stone; settings scale them.
- Colours: ruby #9B1B30, emerald #1F7A4D, amber #D98E1F, topaz gold #E3B23C, garnet #6E1A22, jade #7DB08C, onyx #1C1C1E, deep sapphire blue #1F3A7A.
- No amethyst, no violet, no clear diamond or blue-white stone. Gems are opaque-ish with high smoothness, no alpha, no sparkle sprites or halos. A magic gem may use an emissive mask on the facets only, warm colours only, strength 1.0 or lower.

## Pieces and sizes (metres, design targets)

| Piece | Size |
|---|---|
| Rings (6): plain gold band; silver band with prong-set oval ruby; gold signet with plain flat oval top; twisted 2-strand gold band with a small round emerald; bronze band with raised ridge and cabochon amber; wide gold band with 3 prong-set garnets | inner dia. 0.017-0.020, band 0.002-0.008 wide, gem 0.004-0.008 |
| Amulets (6): gold teardrop with cabochon emerald; bronze shield-shaped plain amulet; silver crescent with a pearl (open crescent); polished stone in a gold wire cage; plain bone tooth charm on a leather cord; gold hexagonal pendant with a round ruby | 0.020-0.045 long, cord or chain about 0.5 |
| Brooches (5): solid round gold plate with garnet cabochon; gold bar with 3 emeralds; silver kite plate with amber; gold leaf with plain veining; bronze trefoil plate with ruby | 0.03-0.07 |
| Circlets (4): plain gold band; silver band with one emerald; bronze band with raised leaf points; open filigree gold band with small garnets | 0.17 inner dia., band 0.008-0.020 tall |
| Crowns (5): gold band with 4 points; gold with 6 tall points and rubies; bronze leaf crown with amber (open at the back); silver with tall central point and emeralds; gold open-filigree arches with a plain round central knob and garnet | 0.18 inner dia., 0.05-0.16 tall |

## Design rules

- Settings: 4-prong or plain bezel. A finger ring is a ring by nature, so it has a plain band shape; no ring is engraved or inlaid with concentric patterns. No torcs, no penannular or ring-shaped brooches (brooches here are solid plates or a bar). The silver crescent amulet is an open crescent, not a closed ring.
- Filigree is open S-curves and small round beads (open curves, never closed circles or concentric rings; built by curves and bevel). No crosses, symbols, text or engraving on any piece.
- Stones are not Sun or Skarn motifs; no Elder Age signs.

## Materials and colour hexes

| Material | Hex |
|---|---|
| gold | #C9A44C (the approved Sun gold, reused) |
| silver-grey (warm, never blue-white) | #A8A8A0 |
| bronze | #8C6A3A |
| bone | #D9CDB0 |
| pearl (warm) | #EDE4D3 |
| leather cord | #5A3A24 |

## Triangle budget (PLAN section 4)

| Piece | Tris |
|---|---|
| Cut gem (loose) | 80-400 |
| Ring | 300-900 |
| Amulet | 500-1500 |
| Brooch | 400-1000 |
| Circlet | 800-2000 |
| Crown | 2000-5000 |
- LOD1 for anything over 2k. Texel density 1024 px per metre (jewels are seen close in inventory and portraits); a shared jewelry atlas of 2K for small pieces is fine.

## Pivot and orientation (proposal)

- Gems: centre of the girdle, table toward +Z. Rings: centre of the band hole, axis along Y. Amulets: top of the cord or chain loop, hanging along -Z. Brooches: centre of the back plate, face toward -Y. Circlets and crowns: centre of the head opening on the base plane, up is +Z. 1 BU = 1 m, Y up on export.

## Guardrails (all of them apply)
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- Warm magic only: gold, ember orange, green, amber, red as small emissive-mask areas (strength 1.0 or lower); never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Marks are plain straight engraved lines and simple geometric shapes (diamonds, dots, bands, open curves); nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.

## Flags and open questions

- Sapphire decision (Dec 13): kept as a plain deep-to-mid blue cabochon (hue about 220 degrees, base #1F3A7A to #2B4A8C with darker shading), no glow, no emissive, no blue-white light and no violet. The only light on it is a small neutral-white painted highlight on the dome. The sheet was checked and not changed. Do not add emissive to it.
- The wreath-style bronze crown is open at the back (leaf stems), unlike the other closed crowns.
- The first crown panel had a small cross-like finial; regenerated with a plain knob (first version in _gen/_old/).
- Gem charts show one colour for the cut chart and domes for the colour chart; the 7 x 8 combinations are all modelled from these two references.

## Fix round (Dec 13)
- Sapphire checked and kept as is (see the colour notes); filigree stays open S-curves and beads, no marks or letters.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\world\blender\jewels-and-jewelry\ (NOT yet copied; after 9 PM CT, see /workspace/crpg/models/MORNING-COPY.md)
