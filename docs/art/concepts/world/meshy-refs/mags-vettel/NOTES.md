# mags-vettel: Meshy reference set (Wave 1)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Method and shared prompt blocks are the same as /workspace/crpg/meshy-refs/NOTES.md (Wren set), with one setup addition for margin: "Leave clear empty background margin above the head and below the boots (the figure fills about 88 percent of the image height)."

## Files
- mags-vettel-34.png, mags-vettel-front.png, mags-vettel-side.png, mags-vettel-back.png: 2048x2048 PNG. The 1024 output was background-lifted, upscaled to 2048 with Lanczos, then scaled to 90% and centred on a matching light-grey canvas (feathered edge) for extra margin.
- _src-1024/: original 1024 JPGs (mags-vettel-<view>.jpg) and lifted 1024 versions (mags-vettel-<view>_bg.png, before the 90% margin step).
- Review sheet (not a Meshy input): /workspace/crpg/meshy-refs/_review/mags-vettel-views.png. All tries: /workspace/crpg/meshy-refs/_review/_work/mags-vettel/.

## Subject text used (final, for the kept front/side/back)
> Subject: Sergeant Mags Vettel, a human woman in her mid-40s, hardened ex-soldier turned mercenary leader, angular lean face, narrow sharp dark eyes, dark brown skin, very short cropped black hair, one short, thin, pale, fully healed old scar line crossing vertically through her LEFT eyebrow only, small and subtle, ending above the eye and NOT extending onto the cheek, the same skin tone just paler (an old faded mark, no wound, no redness, no blood), (an old faded line, no wound, no blood). Lean, wiry, strong build, about 1.72 m tall, head about 1/7.5 of her height. She wears an old, faded dark brick-red wool soldier's coat (muted red-brown, worn thin at the elbows and hem), knee length, buttoned, with a stand collar and turned-back cuffs; on the left chest two empty rectangular patches where badges were cut off, each shown as a slightly darker unfaded rectangle outlined by loose stitch remnants and needle holes, nothing left inside them. The hem of old grey riveted mail shows below the coat at the thighs. A brighter, deeper red cloth sash tied around her waist with the knot and short hanging ends at her left hip, clearly visible over the coat. Dark brown leather belt under the sash, dark grey-brown wool trousers, worn brown leather knee boots. No badge, no emblem, no hat, no cloak, no gloves, no weapon, no scabbard. Neutral A-pose: standing, arms about 30 degrees out from the body, legs slightly apart, relaxed open hands, nothing in her hands, sleeves and clothing do not hide the arms or legs. Full body from head to boots.

The kept 34 (t1) was made with the same text, except that its scar line read "one thin pale fully healed old scar running vertically through her right eyebrow (an old faded line, no wound, no blood)". The generator put the scar on her LEFT eyebrow anyway, so the final text names the left eyebrow to keep all views consistent.

## Tries
- 34: t1 kept. t2 (stronger "RIGHT eyebrow" wording) still put the scar on her left brow, made it a long line down the cheek, and dropped to one cut-off patch, so it was rejected.
- I tried mirroring 34-t1 (to put the scar on the right brow, as in the portrait) and made front/side/back from it (front-t1, side-t1, back-t1, front-t2). Rejected: front-t1 was still a three-quarter pose, and the generator moved the scar back to her left side as a long cheek line; in front-t2 it read as a reddish gash (wound-like).
- Final: front-t3, side-t2, back-t2, all from the unmirrored 34-t1 with the left-eyebrow wording. That's 3 front tries (the limit) and 2 each for side, back and 34.

## Lore sources
- Brief: human woman, 40s, cropped hair, healed scar through one eyebrow, old soldier's coat with badges cut off (stitch marks or paler patches), red sash (required, PM 6:49 PM).
- /workspace/crpg/portraits/NOTES.md item 16: angular lean face, narrow sharp eyes, dark brown skin, very short cropped black hair, thin pale healed scar vertically through the right eyebrow, faded red soldier's coat with two rectangular stitch outlines where badges were cut off.
- Laptop portraits.md (read-only): "a Hollow Banner's faded coat over old mail", clothes #6E2A22, trim #4B4540, hair #2B211A, skin #C4967A.

## Decisions
1. Faded brick-red coat, knee length, stand collar, turned-back cuffs, buttons; two empty badge outlines (stitch remnants, darker unfaded cloth) on her left chest.
2. A brighter red sash tied at the waist over a brown belt; the knot and hanging ends are on her right hip (front-left in the image), matching across views.
3. Old mail shows below the coat. The generator drew it as small rounded scales or lames rather than riveted rings; I kept it as "old mail".
4. Dark grey-brown trousers, brown knee boots with straps; eyes dark brown (no colour is set).
5. A small leather tab or pocket hangs below the sash on her left front: a generator detail, kept because it's consistent across views.

## Issues
1. The scar is on her LEFT eyebrow, not the right one the portrait notes give (the brief says only "one eyebrow"). It's short, pale and healed in front and side; barely visible in the 34 at full-body scale.
2. Margin: the figure now spans y=156-1881 of 2048 (about 7.6% top and 8% bottom), more than Vane had.
3. Side view: arms hang near the body in profile (same as earlier sets).
4. Faint soft contact shade under the boots.
5. Checked by eye: the design matches across views (coat, collar, cuffs, patches, sash knot side, mail hem, boots, face, hair). No text, no rings, no glow, no violet, no blood or wounds; nothing cropped.
