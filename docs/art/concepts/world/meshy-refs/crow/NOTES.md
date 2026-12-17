# crow: Meshy reference set (Wave 3)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Shared prompt blocks as /workspace/crpg/meshy-refs/NOTES.md (Wren set), with the animal setup line as the horse and ox. Cleaned with _review/_work/process_refs2.py (SCALE=0.87, flat 214 background, floor shadow removed), then _review/_work/bgflatten.py (background-only flatten, as the sheep). Shared meshy-refs/NOTES.md not edited (per PM).

## Files
- crow-34.png, crow-front.png, crow-side.png, crow-back.png: 2048x2048 PNG.
- _src-1024/: original 1024 JPGs and cleaned 1024 _bg.png versions. _old/: pre-bgflatten copies.
- Review sheet: /workspace/crpg/meshy-refs/_review/crow-views.png. Raw tries: _review/_work/crow/.
- Folder name: `crow` (brief asset id, bare like `horse` and `ox`; there are no `animal-*` folders).

## Subject text used
> Subject: an ordinary carrion crow, a common wild bird of a small late-medieval village, about 0.45 m long and about 0.3 m tall standing. Plain matte black-brown plumage (#26221F) with a slight dull grey sheen in soft painterly highlights so the feathers read clearly against the light background; no silver or white edging, no iridescent colours. A strong, slightly curved dark grey-black beak of medium length, short bristle feathers over the base of the beak, plain dark brown eyes with a tiny natural highlight (NOT glowing, NOT red), a smooth rounded head, a squared-off tail. Dark grey-black scaly legs and feet with four toes. Healthy, tidy, calm and ordinary, nothing ominous or menacing, NOT a raven (no shaggy throat, no wedge tail, smaller and slimmer). No ring, no band, no perch, no branch, no stone block, no accessories. Standing on the flat ground in a natural neutral pose, both feet flat and clearly separate, legs visible, wings folded neatly against the body, head up and turned slightly forward, whole bird.

View lines, setup line and reference line: as the horse. Back try 2 added: "The head faces straight away from the camera, in line with the body, not turned; the beak is hidden behind the head or only its tip shows; the squared-off tail points straight down behind the legs."

Picks: 34 try 2 (of 2; try 1 had a heavier, raven-like beak and a stockier look, try 2 reads as an ordinary carrion crow with readable feather detail), front t1, side t1 (one try, as asked), back t2 (back t1 had the head turned to show the beak in profile, which breaks the back view; one retry under the brief's redo rule).

## Sources and guesses
- Brief (wave3-brief.md item 12): ordinary carrion crow, NOT a raven (the raven is Blackwood's heraldic bird; the great raven is concept sheet 18), matte black-brown with a slight dull grey sheen, no silver feather edging, strong dark beak, stands on flat ground (no perch), wings folded, head up and slightly forward, feather detail readable on the light background.
- PM (8:25 PM CT): plain ordinary bird, no glowing eyes, nothing ominous.
- GUESS (from the brief): about 0.45 m long standing.
- GUESS (mine): plumage #26221F; plain dark brown eyes; squared-off tail; about 0.3 m tall.

## Real-world size
About 0.45 m beak to tail tip, about 0.3 m tall standing (GUESS).

## Palette table (plumage variants by retexture; same mesh)
| Area | Variant A (base, as pictured) | Variant B (GUESS) | Variant C (GUESS) |
|---|---|---|---|
| Plumage | matte black-brown #26221F | soot black #1C1B1A | weathered brown-black #3A3026 |
| Feather sheen (highlights) | dull grey #5A5856 | dull grey-blue #4E545A | dull warm grey #6A6058 |
| Beak and legs | dark grey-black #2A2826 | dark grey-black #2A2826 | dark grey-black #2A2826 |
Eyes stay plain dark brown in all variants (no glow, no red). No silver or white edging in any variant.

## Checks and issues
1. Checked by eye: same matte black-brown crow, beak, folded wings, squared tail and four-toed dark feet in all views; plain dark eyes with a tiny natural highlight only; no perch, ring or band; no text, rings, glow, violet or blood; nothing ominous; nothing cropped (bbox in 2048: side x 532-1602, y 306-1703; front y 304-1732).
2. Side view (one try, kept): the body is turned a little toward the camera (near-profile rather than a true flat profile); the head and beak are in clean profile.
3. Back view (try 2): the plumage reads a little greyer than in the 3/4 because the folded wing feathers carry the grey sheen. Shape matches.
4. The feather detail reads against the 214 background; dark figure, strong silhouette.
