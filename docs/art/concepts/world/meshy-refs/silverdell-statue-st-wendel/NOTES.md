# silverdell-statue-st-wendel: Meshy reference set (Wave 3)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Method: GenerateImage, 3/4 view first (2 tries), then front/side/back with the chosen 3/4 as the reference. Cleaned with _review/_work/process_refs2.py (SCALE=0.87, flat 214 background, floor shadow removed, enclosed background pockets cleared). Shared meshy-refs/NOTES.md not edited.

## Subject text used
> Subject: a town statue of St. Wendel the Delver (patron of miners, farmers and labourers), an original carved figure, not a real person. One single carved object of weathered rough limestone, mid grey-tan (#9C9684), with green moss (#5E6B3E) in the crevices, a little rust-orange lichen, chipped edges, pitting and rain streaks; not smooth, not polished, not black, not seamless. The figure: a sturdy bearded man in a hood and a plain long working coat with rolled sleeves, calm weathered face looking forward, about 2.2 m tall, standing upright with feet slightly apart; his right hand rests on the top of the handle of a mining pick planted point-down on the plinth beside his right foot; his left arm holds a small sheaf of wheat against his left hip. Everything (figure, pick and wheat) is the same carved stone. He stands on a plain low rectangular stone plinth about 0.7 m high, slightly wider than the figure, completely blank: NO inscription, NO letters, NO emblem, NO rings. No halo, no flowers, no offerings, no candles, no ground clutter. Whole statue and plinth.

Picks: 34 t2 (of 2; t2 has his right hand on the pick and the wheat at his left hip, as the brief says; t1 had them swapped), front t1, side t1 (one try), back t1.

## Sources and guesses
- wave3-brief.md item 15 and question 10 (default St. Wendel the Delver, original invented figure); religion-and-magic.md; heraldry-and-symbols.md (pick and wheat emblem); art-direction.md (weathered limestone).
- GUESS: sizes; the coat reads as a long belted robe with a rope belt and rolled cuffs.

## Real-world size
Figure about 2.2 m, plinth about 0.7 m high, total about 2.9 m (GUESS); plinth about 1.0 m x 0.8 m (GUESS).

## Palette table (stone variants by retexture; same mesh)
| Area | Variant A (base, as pictured) | Variant B | Variant C |
|---|---|---|---|
| Limestone | grey-tan #9C9684 | paler cream limestone #B4AC98 | darker sandstone #8A7A62 |
| Moss in crevices | #5E6B3E | light (cleaner statue) | heavy #4E5E34 |
| Lichen | rust-orange #B0703A | sparse | same as A |
| Wheat (same stone, a little warmer) | #A08A5E | same | same |

## Checks and issues
1. Side view (one try, kept): pick at his right foot nearest the camera, wheat sheaf held in front at the left hip; matches the other views.
2. Back view: hood, robe and plinth plain; pick head at his right, a few wheat ears showing at his left.
3. Plinth blank in all views: no inscription, text, emblem or rings. No halo, flowers, offerings or candles.
4. One carved stone object (pick and wheat are part of it).
5. Bbox in 2048: 34 y 197-1811, front y 198-1793, side y 195-1825, back y 201-1788.

6. Background fix 2026-12-13 8:41 PM CT (PM review): the 34, front and side had a faint lighter rectangle (215-217) in the background; all four PNGs run through _review/_work/bgflatten.py (background now flat 214, 0 px off by more than 3 outside the statue edge). Pre-fix PNGs and review sheet in _old/pre-bgflatten/; review sheet rebuilt.

## Files
- silverdell-statue-st-wendel-34.png, -front.png, -side.png, -back.png: 2048x2048 PNG.
- _src-1024/: original 1024 JPGs and cleaned 1024 _bg.png versions.
- Review sheet: /workspace/crpg/meshy-refs/_review/silverdell-statue-st-wendel-views.png. Raw tries: _review/_work/silverdell-statue-st-wendel/.
