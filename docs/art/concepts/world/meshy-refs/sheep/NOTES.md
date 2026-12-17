# sheep: Meshy reference set (Wave 3)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Shared prompt blocks as /workspace/crpg/meshy-refs/NOTES.md (Wren set), with the animal setup line as the horse and ox. Cleaned with _review/_work/process_refs2.py (SCALE=0.87, flat 214 background, floor shadow removed, enclosed pockets cleared), then _review/_work/bgflatten.py (new, see Checks 2). Shared meshy-refs/NOTES.md not edited (per PM).

## Files
- sheep-34.png, sheep-front.png, sheep-side.png, sheep-back.png: 2048x2048 PNG.
- _src-1024/: original 1024 JPGs and cleaned 1024 _bg.png versions. _old/: pre-bgflatten copies of the 2048 PNGs.
- Review sheet: /workspace/crpg/meshy-refs/_review/sheep-views.png. Raw tries: _review/_work/sheep/.
- Folder name: `sheep` (bare name, matching the existing `horse` and `ox` folders on box and laptop; there are no `animal-*` folders).

## Subject text used
> Subject: a hardy hill sheep from the hills around a small late-medieval farming village, a sturdy ewe of an old unimproved breed. About 0.7 m at the shoulder and 1.2 m long. Thick shaggy fleece shaded a muted cream-grey (#B8AC94), clearly darker than the light background, slightly dirty and matted with some loose locks and a few greyer clumps, NOT white and NOT cartoon-fluffy; realistic wool texture with soft painterly shading. Darker grey-brown face and lower legs (#5A4E42) with short smooth hair, short small ears held sideways, NO horns, calm plain dark eyes, a short natural tail hanging down under the wool. Dark small cloven hooves. No bell, no collar, no paint mark, no rope, no tack or accessories of any kind. Standing in a natural neutral pose, standing square, all four feet flat on the flat ground, legs straight and clear of each other so the silhouette reads, head up and forward, whole animal.

View lines, setup line and reference line: as the horse (animal setup: whole animal, empty margin of at least 10 percent on all sides, no grass, no ground clutter).

Picks: 34 try 2 (of 2; try 1 was turned almost to the front, try 2 is a truer 3/4 with all four legs clear), front t1, side t1 (one try, as asked), back t1.

## Sources and guesses
- Brief (wave3-brief.md item 9): hill sheep of the Thornvale hills, shaggy cream-grey wool #B8AC94 (shaded, not white), darker grey-brown face and legs, short ears, no horns, thick slightly dirty matted wool, standing square.
- GUESS (from the brief): 0.7 m at the shoulder, 1.2 m long.
- GUESS (mine): a ewe of an old unimproved breed; face and legs #5A4E42; short tail hanging under the wool.

## Real-world size
About 0.7 m at the shoulder, about 0.85 m to the top of the head, 1.2 m long (GUESS).

## Palette table (fleece variants by retexture; same mesh)
| Area | Variant A (base, as pictured) | Variant B (GUESS) | Variant C (GUESS) |
|---|---|---|---|
| Fleece | cream-grey #B8AC94 (rendered about #968572 in shade) | grey-brown #8C8070 | dark moorit brown #5E4A3A |
| Face and lower legs | grey-brown #5A4E42 | dark grey #4A4642 | dark brown #3E3028 |
| Hooves | dark horn #3A332E | dark horn #3A332E | dark horn #3A332E |
Eyes, ears and nose stay the same in all variants.

## Checks and issues
1. Contrast: the fleece reads as a mid tone against the 214 background (side-view figure mean about 119/255, 90th percentile about 171), under the 190 limit in the brief.
2. Background: the generator painted a faint darker cloud (about 200/255) to the left of the sheep in the front and back views, which process_refs2.py left in place. New helper _review/_work/bgflatten.py flattens everything more than 6 px away from the figure to 214 (the figure itself untouched); run on all 4 views, originals kept in _old/.
3. Margins (2048 px): top about 406-434, bottom about 370-440; side x 336-1777. Nothing cropped.
4. Checked by eye: same fleece, grey-brown face and legs, short sideways ears, no horns, same tail in all views; no bell, collar, paint mark or rope; no text, rings, glow, violet or blood.
5. Minor: in the back view the tail reads as a longish woolly tail (longer than it looks in the side view). Side view one try, kept.
