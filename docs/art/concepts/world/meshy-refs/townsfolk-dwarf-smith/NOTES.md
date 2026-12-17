# townsfolk-dwarf-smith: Meshy reference set (ancestry townsfolk pass, 2 of 6)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Method: GenerateImage, 3/4 view first (2 tries), then front/side/back with the chosen 3/4 as the reference. Cleaned with _review/_work/process_refs2.py (SCALE=0.87, flat 214 background, floor shadow removed, enclosed background pockets cleared). Shared meshy-refs/NOTES.md not edited (per PM).

## Person
- Ancestry: dwarf, of South Asian appearance. Gender: man. Age: mid 50s (GUESS).
- Skin tone: medium warm brown.
- Height and build: about 1.3 m (dwarf range 1.2-1.4 m), very broad and heavy-boned, barrel chest, thick forearms, short sturdy legs; head about 1/6 of height (art-direction.md); adult proportions, not childlike.
- Face features that set him apart: broad face, strong wide nose, heavy dark brows, deep-set dark-brown eyes with crow's feet, weathered cheeks; bald crown with short black-grey hair at the sides and back; full dense black beard streaked with grey, trimmed square to the upper chest, neat moustache, NOT braided (no beads, rings or clasps).
- How he differs from the others: the first South Asian-looking and first medium-warm-brown townsperson (farmer: white, tanned; merchant: fair; miner: olive; guard: East Asian, golden-beige; laborer: West African, deep dark brown; elf herbalist: deep warm brown); the only bald one and the only full beard; the shortest and broadest so far.
- Clothing: off-white linen shirt with sleeves rolled to the elbows, dark brown wool trousers, tan-brown leather bib apron (neck strap and waist tie knotted at the front) to just above the knees, calf-high dark leather boots. Empty hands; no hammer, tongs, gloves, pouches, belt tools, jewellery, torc or ring motifs.

## Decisions (wardrobe and colour, inside the brief)
- Apron is bib style, front only; from the back only the neck strap and waist tie show, with the apron's side edges just visible.
- Boots read calf-high in the generations (asked for ankle boots); kept, same in all views.
- Beard came out at upper-chest length (asked for mid-chest); kept, same in all views.
- No pouches or belt so Meshy doesn't have small dangling parts; tools to come later as Blender props.

## Files
- townsfolk-dwarf-smith-34.png, -front.png, -side.png, -back.png: 2048x2048 PNG.
- _src-1024/: original 1024 JPGs and cleaned 1024 _bg.png versions.
- Review sheet: /workspace/crpg/meshy-refs/_review/townsfolk-dwarf-smith-views.png. Raw tries: _review/_work/townsfolk-dwarf-smith/.

## Subject text used
> Subject: a town blacksmith, a DWARF man in his mid 50s of South Asian appearance, short and very broad, about 1.3 m tall, head about 1/6 of his height, heavy-boned with a barrel chest, thick strong forearms, broad shoulders and short sturdy legs; realistic adult dwarf proportions, not childlike, not a caricature. Face: medium warm brown skin, a broad face with a strong wide nose, heavy dark brows, deep-set dark-brown eyes with crow's feet, weathered cheeks. Hair and beard: bald on top with short-cropped black-and-grey hair at the sides and back; a full, dense black beard streaked with grey, trimmed squarely to mid-chest length (ending well above the belt), with a neat moustache; the beard is NOT braided, no beads, no rings, no clasps. Clothing (ordinary working smith's clothes): an off-white undyed linen shirt (#D8CCB4) with the sleeves rolled up to the elbows showing bare forearms; dark brown wool trousers (#4A3A2E); a heavy plain tan leather apron (#8A5E3A) with a bib, tied at the neck and waist, hanging to just below the knees, scuffed and darkened with use; sturdy dark leather ankle boots (#3A2A20). No pouches, no belt tools, no gloves, no jewellery, no torc, no rings, no bracers, no hat, nothing in his hands, no hammer, no tongs. Neutral A-pose: standing, arms about 30 degrees out from the body, feet slightly apart, relaxed open hands, nothing in the hands, arms clear of the apron. Full body from head to boots.

Picks: 34 t2 (of 2; t1 was nearly a front view), front t1, side t1 (one try, as asked), back t2. Back t1 was rejected: it drew the apron as a wrap-around skirt covering the back, which would not match the side view. Back t2 used added wording ("the apron covers ONLY the front ... from behind only the neck strap and waist ties") with the 3/4 and side as references.

## Palette table (clothing variants by retexture; same mesh)
| Area | Variant A (base, as pictured) | Variant B | Variant C |
|---|---|---|---|
| Shirt | off-white linen #D8CCB4 | faded blue-grey #8C96A0 | rust-brown #8A5A3C |
| Trousers | dark brown wool #4A3A2E | charcoal #3A3836 | olive-brown #5A5238 |
| Apron (leather) | tan-brown #8A5E3A | dark brown #4E3626 | sooty black-brown #2E2622 |
| Boots | dark leather #3A2A20 | same | brown #5C4030 |
| Hair and beard | black with grey #1E1C1A / #8C8884 | same | same |
Skin, face, beard length and apron shape stay the same in all variants. B and C hexes are my choices.

## Checks and issues
1. Side view (one try, kept): the near arm hangs down close to the body with the hand over the trouser leg, not out in the A-pose. Not broken, so kept; Meshy should take the arm pose from the other three views. Beard and apron length match the other views.
2. Beard length, apron length and boots match across all four views. No braids, beads, rings, torcs or text.
3. Generator backgrounds were ~232-235; set to flat 214. Margins: about 10.5% above the head and 11-13% below the boots (bbox in 2048: 34 y 216-1814, front y 215-1810, side y 217-1809, back y 219-1781).
4. Checked by eye: hands empty, no glow, violet, blood or Elder/Skarn motifs, nothing cropped, no named NPC face.
