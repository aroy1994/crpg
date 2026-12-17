# chicken: Meshy reference set (Wave 3)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Shared prompt blocks as /workspace/crpg/meshy-refs/NOTES.md (Wren set), with the animal setup line as the horse and ox. Cleaned with _review/_work/process_refs2.py (SCALE=0.87, flat 214 background, floor shadow removed), then _review/_work/bgflatten.py (background-only flatten, as the sheep). Shared meshy-refs/NOTES.md not edited (per PM).

## Files
- chicken-34.png, chicken-front.png, chicken-side.png, chicken-back.png: 2048x2048 PNG.
- _src-1024/: original 1024 JPGs and cleaned 1024 _bg.png versions. _old/: pre-bgflatten copies.
- Review sheet: /workspace/crpg/meshy-refs/_review/chicken-views.png. Raw tries: _review/_work/chicken/.
- Folder name: `chicken` (brief asset id, bare like `horse` and `ox`; there are no `animal-*` folders).

## Subject text used
> Subject: an ordinary farmyard hen from a small late-medieval village, a sturdy brown laying hen of an old landrace type, about 0.4 m tall standing. Brown-speckled plumage (#8A6A45) with darker brown and black flecks and pencilling, darker brown-black tail feathers (#3E3024), slightly lighter buff-brown breast, NOT white. A small single comb and small wattles in a muted dull red (#9A3E30), a short pale horn-coloured beak, plain orange-brown eyes. Yellow-grey scaly legs and feet with four toes each, toes spread on the ground. Feathers natural, a little ruffled and dusty, realistic bird anatomy. No ring, no band, no rope, no accessories of any kind. Standing upright in a natural neutral pose, both feet flat on the flat ground and clearly separate, legs visible, head up, tail feathers raised naturally, wings folded against the body, whole bird.

View lines, setup line and reference line: as the horse.

Picks: 34 try 1 (of 2; near-identical, try 1 has a slightly more muted plumage and clearer leg separation), front t1, side t1 (one try, as asked), back t1.

## Sources and guesses
- Brief (wave3-brief.md item 11): farmyard hen, brown-speckled #8A6A45, darker tail, small muted-red comb and wattle, yellow-grey legs, standing upright, head up, tail raised, wings folded, not white.
- GUESS (from the brief): about 0.4 m tall.
- GUESS (mine): old landrace laying hen; tail #3E3024; comb and wattles #9A3E30; pale horn beak; four toes.

## Real-world size
About 0.4 m tall standing, about 0.4 m long beak to tail (GUESS).

## Palette table (plumage variants by retexture; same mesh)
| Area | Variant A (base, as pictured) | Variant B (GUESS) | Variant C (GUESS) |
|---|---|---|---|
| Body plumage | brown-speckled #8A6A45 | red-brown #8A4A2E | grey-speckled (cuckoo) #7A766E |
| Tail | brown-black #3E3024 | black-green dull #2A2A24 | dark grey #4A4844 |
| Comb and wattles | muted red #9A3E30 | muted red #9A3E30 | muted red #9A3E30 |
| Legs and feet | yellow-grey #B49A62 | slate-grey #7A7A70 | yellow-grey #B49A62 |
Beak and eyes stay the same in all variants.

## Checks and issues
1. Checked by eye: same speckled brown plumage, dark raised tail, small comb and wattles, yellow-grey legs with four toes in all views; no leg ring or band; no text, rings, glow, violet or blood; nothing cropped (bbox in 2048: side x 502-1641, y 305-1700; front y 275-1737).
2. Front view: the tail shows as two dark tips either side of the back, as a fanned tail does from the front. Back view: the tail reads as a single dark central fan. Consistent.
3. The comb renders a little brighter red than #9A3E30 in all views; still small and natural. Side view one try, kept.
