Scope: Elder

# D9 Elder reliquary plinth - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Track D row D9, approved by Anthony via Wesley 2026-12-14 9:11 AM CT. Made by Graphic Design (Blender lane 2). Nothing is posted or sent.

Personal CRPG concept work (Anthony-approved exception), not City work, not canon. Source art and lore: /workspace/crpg/concepts/elder-age/ (sheets elder-reliquary-plinth-01.png and its NOTES.md), /workspace/crpg/docs/art-direction.md. Dimensions follow the existing Blender kit notes where one exists (/workspace/crpg/models/elder-reliquary-plinth/NOTES.md).

## Sheets (each 2048 x 2048 PNG, 4 panels)
- `elder-reliquary-plinth-01-views-sizes.png`: 3/4 view with the broken floor curb, front and side elevations, top plan, sizes, kit pieces and colours
- `elder-reliquary-plinth-02-kit-details.png`: exploded drum-stack kit breakdown, close-up of the lip and empty hollow, cutaway of the drum stack and V-groove joints, rules and flags

How to read a sheet: panel tags are in green; dimension lines and scale bars are in metres and are design targets (AI-painted proportions are approximate, so build to the numbers, not to pixel ratios); a red DETAIL box marks a detail. Labels exist only beside the pictures; no object carries text or letter-like marks. There are no people or silhouettes in the art.

## Brief

- A waist-high pedestal of dark green-black Elder stone shaped like stacked rings (an hourglass: wide base, narrow waist, flared lip), with an EMPTY hollow on top where something was kept (concept sheet 9, prompt B.9). On the floor around it the concept has a broken ring of cold blue-white light; here that becomes a broken ring of plain pale stone curb segments (see the conflict list).
- Scale note from the concept NOTES: the old sheet draws it chest-high; the brief says waist-high. Build it 0.95 m tall.

## Sizes (metres, design targets)

| Piece | Size |
|---|---|
| Plinth, overall | 0.95 H, lip diameter 0.66, base 0.60, waist 0.40 |
| Drums | 8 stacked rounded drums with thin V-groove joints between them |
| Top hollow | shallow bowl, inner rim radius 0.238, floor at z 0.80 (about 0.15 deep); nothing inside |
| Floor curb | 3 separate pale stone segments, r 0.60-0.66, 13 mm high, one wider 36 degree gap at the front (-Y) |
- The art shows the lip a little wider than the base and the drums slightly uneven; build to the numbers.

## Modular kit breakdown (9 pieces)

| # | Piece | Notes |
|---|---|---|
| 1-8 | Drums | stacked from the base up, hourglass profile; may be one lathe mesh with groove geometry, or eight separate rings |
| 9a-9c | Curb segments | 3 low curved slabs on the floor around the base, separate meshes |
- Pivot: ground centre (0,0,0). Front faces -Y (the curb gap). The sheet 2 exploded view shows the stack separating at the V grooves.

## Materials and colour hexes (plain base colour)

| Material | Hex |
|---|---|
| Elder stone, dark green-black, faint pearly sheen | #1E2B26 |
| worn lighter edges, rim chips | #5C6B63 |
| joint lines and V grooves | #9AA39B |
| floor curb stone, pale grey | #8F9490 |
- Pearly sheen is a painted highlight only. No emission, no light, nothing inside the hollow.

## Triangle budget (proposal)

- Plinth 3000-6000 (drums with groove geometry), each curb segment 100-300. Textures 1K for the plinth, 512 px per metre.

## LODs and colliders (Claude Code, build both)

- LODs, rough guide: LOD0 = full build as on the sheets. LOD1 about 40 percent of LOD0 triangles: merge the stacked drums' small bevels and chips, keep the stepped silhouette. LOD2 about 15 percent: the plinth as 2 to 3 plain stacked cylinders (or octagon prisms) with one material. Suggested Unity LOD switches at about 60, 25 and 10 percent screen height (tune in the LOD group).
- Colliders: simple only. One box or one convex hull for the whole plinth (a stack of 2 to 3 cylinders or boxes is fine); the top slab as a box if items are placed on it. No mesh colliders.

## W17 conflicts with the Elder Age concept, and how the sheets resolve them

- **Stacked rings / concentric rings.** The concept IS stacked rings. Resolution kept: eight stacked drums on one vertical axis (a functional stack, the way barrel hoops and wheels are), joined by plain V grooves. No concentric patterns are engraved on any face. FLAG: in top plan the lip, hollow and curb share one centre because the plinth is round.
- **Broken ring of cold blue-white light on the floor.** Removed (no blue-white light, no glow). Replaced by 3 plain pale-grey stone curb segments with the gap kept at the front. FLAG: this is still a broken ring in plan; if Anthony wants no ring at all on the floor, drop the curb pieces (the plinth works alone).
- **Seamless dark stone.** Concept colour kept, but with visible block joints, worn edges and chips. FLAG.
- **Earlier Blender kit** /workspace/crpg/models/elder-reliquary-plinth/ bakes an Emissive map (blue-white ring, strength 6). Do not reuse it.

## Guardrails (all of them apply, rules of 12/14)

- No text or letter-like marks on any object. Engraving is plain geometric only: straight lines, joints, bands, dots, open arcs. Carvings never show faces (Elder rule: hands, doors and stars only, none used here unless a sheet says so).
- No glow and no emissive anywhere: no emission maps, no emissive strength, no glow meshes, halo planes or baked bloom sprites. Any glow is a later Unity VFX. Colours are plain base-colour paint.
- W17: no concentric rings (see the conflict list above for what is kept and why), no seamless dark stone, no blue-white light, no violet or purple, no gore. Rating: Teen.
- Original designs only; do not copy Owlcat, Paizo, other games or any artist. Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no visible tiling. Elder Age stone is the one place dark green-black stone is allowed (art direction section 2), with visible joints per the conflict list.
- Never write to C:\Users\antho\CRPG\Assets and never open Unity: these are concept files only.

## Flags and open questions

- The sheet 2 cutaway is approximate art: it shows an inner stepped core. Build the plinth as a solid stack with only the shallow hollow at the top.
- The top-plan art shows 3 curb segments with slightly irregular gaps; use the 36 degree gap at the front from the numbers.
- Scale: built waist-high, 0.95 m, as the concept NOTES advise.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\elder-age\blender\elder-reliquary-plinth\ (copied from /workspace/crpg/blender-concepts/elder-reliquary-plinth/)
