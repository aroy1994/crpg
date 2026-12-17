# barrow-guardian: Meshy reference set (Wave 3)
Scope: Skarn

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Method: GenerateImage, 3/4 view first (2 tries), then front/side/back with the chosen 3/4 as the reference. Cleaned with _review/_work/process_refs2.py (SCALE=0.87, flat 214 background, floor shadow removed, enclosed background pockets cleared). Shared meshy-refs/NOTES.md not edited.

## Subject text used
> Subject: a barrow guardian, a hulking humanoid construct about 2.5 m tall and very broad (about 1.4 times as wide as a man), built of stacked rough, chipped, mossy granite slabs (grey-brown #7C766A) bound together with peat and turf (brown #4A3A28) and patches of moss (#5E6B3E). It wears weathered Nordic armour pieces: pitted dull green-brown bronze (#7A6638) and rusted iron (#8B4A2A) plates on the shoulders and chest, a broad plain belt, plain greaves and plate cuffs. The head is an ordinary closed Nordic bronze helm with a narrow horizontal eye slit and a plain straight nose bar; the slit shows only plain dark shadow, no light, no face. All surfaces rough, chipped, pitted and uneven, never smooth or polished, never dark seamless stone. Heavy slab hands, open and EMPTY. No sword, no shield, no weapon, no glow, no frost, no blue light, no bones, no skull, no ribs, no round holes, no rings, no carved spirals or runes. Pose: neutral A-pose: standing upright, legs apart, arms about 30 degrees out from the body, open empty slab hands, symmetrical. Whole figure from helm to feet.

Picks: 34 t2 (of 2; t2 had the cleaner A-pose and plainer slit), front t1, side t1 (one try), back t1.

## Sources and guesses
- wave3-brief.md item 14; creatures/NOTES.md sheet 19 and W17 redraw -02; concept-art-prompts item 19; concepts/skarn/NOTES.md.
- Scope: Skarn, CONFIRMED by Wesley (relayed 2026-12-13 8:41 PM CT). Laptop folder: C:\Users\antho\CRPG\docs\art\concepts\skarn\meshy-refs\barrow-guardian\.
- Helm (brief Q7, confirmed by Wesley): ordinary closed Nordic bronze helm with a narrow eye slit and a plain nose bar; the slit shows plain shadow only. No vent holes, no smooth mask.
- Hands (brief Q8, confirmed by Wesley): empty. The notched sword and round shield are Blender concept items, not made here.
- Lore (brief Q9): the Skarn barrow concept says the chamber is empty and no one enters; a guardian standing at the barrow is a lore ADDITION, not a contradiction. Noted for the PM.
- GUESS: width about 1.4x a man.

## Real-world size
About 2.5 m tall, about 1.3 m across the shoulders (GUESS).

## Palette table (material variants by retexture; same mesh)
| Area | Variant A (base, as pictured) | Variant B | Variant C |
|---|---|---|---|
| Granite body | grey-brown #7C766A | paler grey #8E8A80 | darker brown-grey #625C52 |
| Moss | moss green #5E6B3E | sparse dry moss #707048 | heavy moss #4E5E34 |
| Bronze (helm, plates) | dull green-brown #7A6638 | darker bronze #5E5030 | verdigris-tinged #6A7058 |
| Iron (plates, greaves, belt) | rust #8B4A2A | dark iron #4A4440 | heavy rust #7A3E22 |
| Peat and turf | brown #4A3A28 | same | same |

## Checks and issues
1. Side view (one try, kept): the near arm hangs close to the body rather than out in the A-pose; hand clear. Meshy should take the arm pose from the other three views.
2. Front view: the slab hands read as flat, mitten-like blocks; in the 34 and back they show thick slab fingers. Same construct.
3. Plates carry small solid rivets (dots, not rings); no round holes on the helm; no spirals, runes, glow, frost, blue light, bones or skull.
4. Surfaces rough and chipped, not smooth or seamless dark stone.
5. Bbox: all views about 9.5% top margin, 10-12% bottom (process log).

6. Background fix 2026-12-13 8:43 PM CT: a faint lighter rectangle (215-217) was in the background, as on the statue; all four PNGs run through _review/_work/bgflatten.py (flat 214, 0 px off by more than 3 outside the subject edge). Pre-fix PNGs and review sheet in _old/pre-bgflatten/; review sheet rebuilt.

## Questions for PM
- None open: scope, helm and hands confirmed by Wesley (8:41 PM CT). Q9 lore addition noted above.

## Files
- barrow-guardian-34.png, -front.png, -side.png, -back.png: 2048x2048 PNG.
- _src-1024/: original 1024 JPGs and cleaned 1024 _bg.png versions.
- Review sheet: /workspace/crpg/meshy-refs/_review/barrow-guardian-views.png. Raw tries: _review/_work/barrow-guardian/.
