# captain-hale: Meshy reference set (Wave 1)

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Method and shared prompt blocks (base, setup, view lines, reference line) are the same as /workspace/crpg/meshy-refs/NOTES.md (Wren set).

## Files
- captain-hale-34.png, captain-hale-front.png, captain-hale-side.png, captain-hale-back.png: 2048x2048 PNG (Lanczos upscale of 1024 generator output, background lifted).
- _src-1024/: original 1024 JPGs (captain-hale-<view>.jpg) and lifted 1024 versions (captain-hale-<view>_bg.png).
- Review sheet (not a Meshy input): /workspace/crpg/meshy-refs/_review/captain-hale-views.png. Raw tries: /workspace/crpg/meshy-refs/_review/_work/captain-hale/.

## Subject text used
> Subject: Captain Hale, a human man in his mid-50s, leader of a mercenary company, practical veteran, weathered tanned face, a nose that was broken long ago (crooked bridge with a bump, slightly flattened, fully healed, no scar), deep-set eyes, close-cropped grey hair, a short neat grey beard. Medium-broad build, about 1.75 m tall, head about 1/7.5 of his height. He wears a worn, faded mid-grey quilted gambeson (padded jacket with vertical quilting, stand collar, long sleeves, reaching mid-thigh), patched and scuffed, a plain undyed grey cloth sash worn across the body from right shoulder to left hip, a brown leather belt, dark grey-brown wool trousers and worn brown leather boots. No armour plates, no mail, no cloak, no weapon, no scabbard. Neutral A-pose: standing, arms about 30 degrees out from the body, legs slightly apart, relaxed open hands, nothing in his hands, sleeves and clothing do not hide the arms or legs. Full body from head to boots.

All 4 views were first tries (t1); the 3/4 view was the reference for front, side and back.

## Lore sources
- Brief (Anthony): human man, 50s, short grey beard, broken nose (no scar), worn grey gambeson, grey sash.
- Laptop docs (read-only): portraits.md gives clothes #5E6166 (mid grey), trim #E8E4D8, hair #3A2A1C, skin #B98A6A; batch-4-story.md: "practical veteran, money first, decent underneath"; heraldry-and-symbols.md: Grey Company = plain grey banner with one white stripe, camp flags and armbands.
- Identity ref: /workspace/crpg/portraits/captain-hale-portrait-01.png (close-cropped grey hair, short grey beard, quilted grey gambeson, grey sash); style not copied.

## Decisions
1. Hair made close-cropped grey (matches the portrait and the 50s age), not the dark brown #3A2A1C in portraits.md.
2. No Grey Company armband or white stripe, and no off-white trim, to keep the set plain; can be added as a texture pass.
3. No weapon, no mail or plate; brown leather belt, dark grey-brown trousers, worn brown boots.
4. Sash worn over the left shoulder to the right hip, consistent across all views.

## Issues
1. Generator backgrounds were ~199/255; lifted to ~214 by recolouring only the border-connected background (bg-only smoothed estimate, no halo). Outer 3 px border now 209-224, all background.
2. Faint soft contact shade remains under the boots (same as Wren); no cast shadows beyond that.
3. Side view: arms hang close to the body (an A-pose seen in profile); hands relaxed and empty.
4. Broken nose is subtle from the front, clearer in the side view (bump on the bridge). Fully healed, no scar.
5. Checked by eye: design matches across views (gambeson quilting, toggle closures, sash, belt, boots), no text, no rings, no glow, no violet, no blood, nothing cropped (object bbox within x 221-788, y 30-986 of 1024).
