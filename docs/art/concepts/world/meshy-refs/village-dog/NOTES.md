# village-dog: Meshy reference set (Wave 3)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Shared prompt blocks as /workspace/crpg/meshy-refs/NOTES.md (Wren set), with the animal setup line as the horse and ox. Cleaned with _review/_work/process_refs2.py (SCALE=0.84 because the ears came close to the top in the raw front and back views; flat 214 background, floor shadow removed), then _review/_work/bgflatten.py (background-only flatten, as the sheep). Shared meshy-refs/NOTES.md not edited (per PM).

## Files
- village-dog-34.png, village-dog-front.png, village-dog-side.png, village-dog-back.png: 2048x2048 PNG.
- _src-1024/: original 1024 JPGs and cleaned 1024 _bg.png versions. _old/: pre-bgflatten copies.
- Review sheet: /workspace/crpg/meshy-refs/_review/village-dog-views.png. Raw tries: _review/_work/village-dog/.
- Folder name: `village-dog`, the brief's asset id (wave3-brief.md item 10), bare like `horse` and `ox`; there are no `animal-*` folders.

## Subject text used
> Subject: an ordinary mixed-breed farm and village dog from a small late-medieval town, medium build, lean and healthy, about 0.5 m at the shoulder and 0.8 m long from nose to rump. Short-to-medium coat in warm tan and mid brown (#8A5E3A) with a paler tan chest and throat (#A0724A), slightly darker muzzle and back, natural slightly scruffy fur, a little dusty. Medium muzzle, soft floppy ears hanging down, plain warm brown eyes, alert and calm expression, mouth closed. Tail hanging down naturally (not curled up, not tucked). NO collar, NO rope, NO tag, no accessories of any kind. Not a grey shaggy hound, not a wolf. Standing in a natural neutral pose, standing square, all four paws flat on the flat ground, legs straight and clear of each other so the silhouette reads, head up and forward, whole animal.

View lines, setup line and reference line: as the horse.

Picks: 34 try 1 (of 2; try 1 has the clearer darker muzzle and paler chest, try 2 was a softer near-copy), front t1, side t1 (one try, as asked), back t1.

## Sources and guesses
- Brief (wave3-brief.md item 10): mixed-breed farm and village dog (silverdell-life.md rumour 4), medium build, short-to-medium tan and brown coat with a paler chest #A0724A, floppy ears, tail down, no collar, alert. Not the grey shaggy moor hound of concept sheet 17.
- GUESS (from the brief): 0.5 m at the shoulder, 0.8 m long.
- GUESS (mine): body coat #8A5E3A, darker muzzle and back saddle, mouth closed.

## Real-world size
About 0.5 m at the shoulder, about 0.65 m to the top of the head, 0.8 m nose to rump, about 1.05 m including the tail (GUESS).

## Palette table (coat variants by retexture; same mesh)
| Area | Variant A (base, as pictured) | Variant B (GUESS) | Variant C (GUESS) |
|---|---|---|---|
| Body coat | tan-brown #8A5E3A | dark brindle-brown #5A4432 | wheaten #B08A5E |
| Chest and throat | pale tan #A0724A | pale tan #A0724A | cream-buff #C8AE88 |
| Muzzle and back saddle | dark brown-black #3A2C22 | black #221C18 | mid brown #6E4E34 |
| Nose and pads | black-brown #2A2220 | black-brown #2A2220 | liver #5A3A2E |
Eyes stay plain warm brown in all variants.

## Checks and issues
1. Checked by eye: same tan coat, pale chest, floppy ears, hanging tail in all views; no collar, tag or rope; no text, rings, glow, violet or blood; nothing cropped (bbox in 2048: side x 329-1779, y 419-1629; front y 360-1675).
2. Minor: the side view coat reads a little smoother and slightly redder, with a lighter muzzle, than the 3/4 and front. One side try, kept as asked; Meshy should take the colour from the 3/4.
3. Back view: the tail reads long and bushy; matches the 3/4 tail tip.
