# horse: Meshy reference set (Wave 3)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Shared prompt blocks as /workspace/crpg/meshy-refs/NOTES.md (Wren set), with an animal setup line (whole animal, margin on all sides, no grass). Cleaned with _review/_work/process_refs2.py (SCALE=0.87, flat 214 background, floor shadow removed). Shared meshy-refs/NOTES.md not edited (per PM).

## Files
- horse-34.png, horse-front.png, horse-side.png, horse-back.png: 2048x2048 PNG.
- _src-1024/: original 1024 JPGs and cleaned 1024 _bg.png versions.
- Review sheet: /workspace/crpg/meshy-refs/_review/horse-views.png. Raw tries: _review/_work/horse/.

## Subject text used
> Subject: a working riding-and-cart horse from a small late-medieval town stable, a sturdy cob type: compact and strong, deep chest, short strong back, rounded hindquarters, thick neck with a natural crest, short strong legs with big flat hooves and a little natural feathering at the fetlocks. About 1.5 m at the withers and 2.4 m from nose to tail. Bay coat: warm red-brown body (#6B4A32), black mane and tail, black lower legs (points), a dark muzzle, a small white star on the forehead and no other white markings. Natural, slightly untidy medium-length mane falling to one side of the neck, full natural black tail reaching to the hocks; coat a little dusty and worn, well fed, realistic equine anatomy, calm, plain dark eyes. NO saddle, NO bridle, NO halter, NO harness, NO blanket, no rope, no tack or accessories of any kind; unshod-looking plain hooves. Standing in a natural neutral pose: standing square, all four hooves flat on the ground, legs straight and clear of each other so the silhouette reads, head up and level, ears forward, tail hanging naturally. Whole animal.

Picks: 34 t1 (of 2 made together; t1 had the cleaner background and more margin), front t1, side t1 (one try, as asked), back t1.

## Sources and guesses
- Brief (wave3-brief.md item 7): Silverdell stable stock (Wat Cobb's stables at the Diggings gate, silverdell-life.md), sturdy cob, bay #6B4A32 with black points.
- GUESS (from the brief): white star; 1.5 m at the withers; 2.4 m nose to tail.
- GUESS (mine): light fetlock feathering, unshod-looking hooves, mane falling to the horse's right.

## Real-world size
About 1.5 m at the withers, about 1.7 m to the ear tips, 2.4 m nose to tail (GUESS).

## Palette table (coat variants by retexture; same mesh)
| Area | Variant A (base, as pictured) | Variant B (GUESS) | Variant C (GUESS) |
|---|---|---|---|
| Body coat | bay #6B4A32 | chestnut #8A4E2C | dun #A08560 |
| Mane and tail | black #1E1A17 | flaxen-chestnut #9A6A3E | black #1E1A17 |
| Lower legs | black #1E1A17 | chestnut, as body #8A4E2C | dark brown #3E2F24 |
| Face marking | small white star #E6E1D6 | narrow blaze #E6E1D6 | none |
| Hooves | dark horn #4A4038 | horn #6E6254 | dark horn #4A4038 |
Skin, eyes and muzzle stay the same in all variants.

## Checks and issues
1. Script tweak: process_refs2.py now also clears small enclosed background pockets that match the corner colour (the 3/4 had a pale sliver between hind leg and tail). Old copy backed up to _review/_work/_old/process_refs2-pre-horse.py. Earlier assets unaffected (not reprocessed).
2. Generator backgrounds were near white (~228/224/220); set to flat 214. Floor contact shade removed.
3. Body reads quite round and barrel-like (cob type); hooves slightly large. Acceptable for a cob.
4. Side: the star is partly visible at the forehead edge. Back: front legs hidden behind the hind legs (expected).
5. Checked by eye: same bay coat, black points, star, mane and tail in all views; no tack; no text, rings, glow, violet or blood; nothing cropped (bbox in 2048: side x 255-1793, y 323-1666; 34 y 234-1759).
6. Fix 2026-12-13 7:50 PM CT: horse-34.png had an uncleaned near-white background pocket between the far hind leg and the tail; process_refs2.py now clears enclosed pockets matching the background corner colour, and only horse-34.png was re-made (front/side/back unchanged).
