# hollow-banner-archer: Meshy reference set (Wave 2)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Shared prompt blocks as /workspace/crpg/meshy-refs/NOTES.md (Wren set), with the same coat language as hollow-banner-cutthroat so the two read as one company. Output scaled to 87% on a flat 214 grey canvas (~8% top/bottom margin).

## Files
- hollow-banner-archer-34.png, -front.png, -side.png, -back.png: 2048x2048 PNG.
- _src-1024/: original 1024 JPGs and cleaned 1024 _bg.png versions.
- Review sheet: /workspace/crpg/meshy-refs/_review/hollow-banner-archer-views.png. Raw tries: _review/_work/hollow-banner-archer/. Script: _review/_work/process_refs2.py (SCALE=0.87).
- Weapon is its own asset: ../hollow-banner-archer-bow/.

## Subject text used
> Subject: a Hollow Banner archer, a generic human woman in her late 20s, a deserter turned bandit, lean and hard, weathered fair skin with a few freckles, a plain tough face, dark auburn-brown hair pulled back tight in a short braid. Lean athletic build, about 1.68 m tall, head about 1/7.5 of her height. She wears an old, faded, dirty brown wool soldier's coat, thigh length, with a stand collar, toggle closures down the front and a dull faded red edging at the collar and cuffs; on the left chest and left upper sleeve, empty patches where badges were cut off, each a slightly darker unfaded shape outlined by loose stitch remnants and needle holes, nothing left inside. No mail, no armour. A worn red cloth sash tied around the waist, knot and short fringed hanging ends at her left hip. Plain brown leather belt with a buckle, nothing hanging from it: no sheath, no knife, no pouch. A brown leather archer's bracer laced on her left forearm. A plain brown leather quiver worn on her BACK on a narrow strap across the chest from right shoulder to left hip, quiver opening behind her right shoulder, EMPTY of arrows. Patched dark grey-brown wool trousers, scuffed brown leather boots to mid-calf with straps. No hat, no cloak, no gloves, no bow, no weapon. Neutral A-pose: standing, arms about 30 degrees out from the body, legs slightly apart, relaxed open hands, nothing in her hands, sleeves and clothing do not hide the arms or legs. Full body from head to boots.

All 4 views are first tries (t1); the 3/4 was the reference for front, side and back. A back-view retry (t2) was made to double-check the quiver side; t1 was already correct and is used.

## Lore sources
- Brief (Anthony, wave2-brief.md): woman or man, 20s-30s, old soldier's coat with badges cut off, red sash, leather bracer, quiver on the back (empty ok).
- Anthony 2026-12-13: same coat language as the cutthroat, no mail, empty belt.
- Laptop docs (read-only): portraits.md Hollow Banner coat colours #4B4136 / trim #7A2E26; placeholders.md "faded browns with Hollow Banner red".

## Decisions
1. Chose a WOMAN (late 20s), auburn-brown hair in a short braid, freckles.
2. Coat matches the cutthroat: faded brown, thigh length, stand collar, toggles, dull red collar/cuff edging, cut-off badge patches on left chest and left upper sleeve.
3. No mail; belt carries nothing. Red sash knotted at her right hip with fringed ends.
4. Bracer on her LEFT forearm (bow arm for a right-handed archer). Plain leather quiver on her back, opening behind her left shoulder, strap across the chest; empty.
5. Patched trousers (right knee), buckled mid-calf boots, as the cutthroat.

## Issues
1. Generator backgrounds were warm grey (~190/186/182) with a soft floor shadow; replaced with flat neutral 214 and the floor shadow removed (local bg estimate + shadow mask). Checked at zoom around boots, braid and quiver: no halo or blotches.
2. Side view: arms hang beside the body (profile A-pose); hand overlaps the coat skirt. Front/3/4 arms about 25 degrees out.
3. Checked by eye: quiver, bracer, sash knot and patches sit on the same sides in all views; no text, rings, glow, violet or blood; nothing cropped (bbox in 2048: x 552-1478, y 156-1877). Hair reads dark auburn/red-brown, not violet.
