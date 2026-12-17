# hollow-banner-cutthroat: Meshy reference set (Wave 2)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Method and shared prompt blocks (base, setup, view lines, reference line) as /workspace/crpg/meshy-refs/NOTES.md (Wren set); setup adds "figure fills about 85 percent of the image height", then the 2048 output is scaled to 90% on a matching 214 grey canvas for ~8% top/bottom margin.

## Files
- hollow-banner-cutthroat-34.png, -front.png, -side.png, -back.png: 2048x2048 PNG (Lanczos upscale of 1024 generator output, background set to flat ~214 grey, padded).
- _src-1024/: original 1024 JPGs (hollow-banner-cutthroat-<view>.jpg) and lifted 1024 versions (<view>_bg.png).
- Review sheet (not a Meshy input): /workspace/crpg/meshy-refs/_review/hollow-banner-cutthroat-views.png. Raw tries: /workspace/crpg/meshy-refs/_review/_work/hollow-banner-cutthroat/. Processing script: _review/_work/process_refs.py.
- Weapon is its own asset: ../hollow-banner-cutthroat-knife/.

## Subject text used
> Subject: a Hollow Banner cutthroat, a generic human man in his late 30s, a deserter turned bandit, rough and hard-bitten, weathered pale-olive skin, a crooked broken nose, heavy stubble and a short scruffy dark-brown beard, short unkempt dark-brown hair, wary narrow eyes. Lean, wiry build, about 1.76 m tall, head about 1/7.5 of his height. He wears an old, faded, dirty brown wool soldier's coat, thigh length, with a stand collar and a dull faded red edging at the collar and cuffs; on the left chest and left upper sleeve, empty patches where badges were cut off, each a slightly darker unfaded shape outlined by loose stitch remnants and needle holes, nothing left inside. A worn red cloth sash tied around the waist, knot and short hanging ends at his right hip. Plain brown leather belt with a buckle, nothing hanging from it: no sheath, no scabbard, no knife, no pouch. Patched dark grey-brown wool trousers, scuffed brown leather boots to mid-calf with straps. No badge, no emblem, no hat, no cloak, no gloves, no weapon in hand. Neutral A-pose: standing, arms about 30 degrees out from the body, legs slightly apart, relaxed open hands, nothing in his hands, sleeves and clothing do not hide the arms or legs. Full body from head to boots.

3/4 view: t2 used (t1 had a sheathed knife on the belt; removed so the weapon lives only in its own asset). Front, side, back were first tries off the t2 3/4 reference.

## Lore sources
- Brief (Anthony, wave2-brief.md): man 30s-40s, rough, old soldier's coat with badges cut off (stitch outlines), red sash, worn boots, generic face.
- Laptop docs (read-only): portraits.md, Hollow Banner men (e.g. Nab Fletch) "in a faded coat", clothes #4B4136, trim #7A2E26; placeholders.md: "faded browns with Hollow Banner red"; prop-kit.md: badge = tin shield with an empty ring (so the cut-off badge spots are left empty; no ring shown anywhere); m2-combat.md: creature.hollow-banner-cutthroat.

## Decisions
1. Faded brown coat with dull red collar and cuffs (matches #4B4136 / #7A2E26 family), thigh length, toggle closures.
2. Cut-off badge marks: left chest and left upper sleeve, darker unfaded patch with loose stitch remnants, empty inside.
3. Red sash wound around the waist under/with the belt, knot and fringed ends at the front right of the figure (his left hip).
4. Nothing on the belt (no sheath, pouch or weapon). Patched trousers (left knee), buckled mid-calf boots. No hat, gloves or cloak.

## Issues
1. Arms in the chosen 3/4 and front sit about 20 degrees out (a slightly low A-pose); the t1 3/4 had a wider pose but carried the sheath. Hands empty and clear of the body in front/back.
2. Side view: arms hang beside the body (profile A-pose), hand overlaps the coat skirt.
3. Back view shows the sash knot at the back centre with hanging ends; the front shows the knot at his left hip. Small mismatch; treat the front/3/4 as authoritative for the knot.
4. Faint soft contact shade under the boots only; no cast shadows. Generator backgrounds were ~210; set to 214 (bg-only mask, no halo).
5. Checked by eye: no text, no rings, no glow, no violet, no blood; nothing cropped (bbox in 2048: x 609-1424, y 168-1868).
