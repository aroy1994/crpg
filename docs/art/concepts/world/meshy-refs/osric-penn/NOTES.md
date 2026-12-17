# osric-penn: Meshy reference set (Wave 1)

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Method and shared prompt blocks (base, setup, view lines, reference line) are the same as /workspace/crpg/meshy-refs/NOTES.md (Wren set) and captain-hale.

## Files
- osric-penn-34.png, osric-penn-front.png, osric-penn-side.png, osric-penn-back.png: 2048x2048 PNG (Lanczos upscale of 1024 generator output, background lifted).
- _src-1024/: original 1024 JPGs (osric-penn-<view>.jpg) and lifted 1024 versions (osric-penn-<view>_bg.png).
- Review sheet (not a Meshy input): /workspace/crpg/meshy-refs/_review/osric-penn-views.png. Raw tries: /workspace/crpg/meshy-refs/_review/_work/osric-penn/.

## Subject text used
> Subject: Master Osric Penn, a human man in his early 40s, a smooth, well-fed banker's agent, polite and watchful expression, fair skin, short neat dark-brown hair, a neat short dark beard and moustache, clean-groomed. Average build with a slight softness at the middle, about 1.75 m tall, head about 1/7.5 of his height. He wears a fitted deep plum doublet (dark wine-plum, reddish purple, not blue-violet) of good wool with a high stand collar and a row of small dark buttons down the front, slightly padded, reaching the hips, with matching sleeves; a simple flat gold chain of office resting on his shoulders and chest (plain links, no pendant emblem); a dark brown leather belt with a small leather purse; dark charcoal hose or fitted trousers; polished but worn dark brown leather ankle boots. Well-kept clothes with light wear at the cuffs and hem. No finger rings, no hat, no cloak, no weapon. Neutral A-pose: standing, arms about 30 degrees out from the body, legs slightly apart, relaxed open hands, nothing in his hands, sleeves and clothing do not hide the arms or legs. Full body from head to boots.

The 3/4 view was the reference for front, side and back. All first tries, plus one extra side try (side-t2) that added: "Pose in this view: arms held out away from the body like a mannequin, hands well clear of the hips."

## Lore sources
- Brief (Anthony): human man, 40s, neat dark beard, plum doublet.
- Laptop docs (read-only): portraits.md: "House Fennimore's purple, a gold chain of office", clothes #4B2A57, trim #C9A227, hair #2A1E16, skin #E2BA9C. batch-4-story.md: "smooth banker's agent; polite, evasive, everything has a price". silverdell-life.md: runs the Counting-House (House Fennimore).
- Identity ref: /workspace/crpg/portraits/osric-penn-portrait-01.png (short dark hair, short dark beard, plum high-collar doublet); style not copied.

## Decisions
1. Doublet in a muted wine-plum close to #4B2A57, prompted as reddish purple and not blue-violet so that it stays clear of the W17 violet rule.
2. A plain gold chain of office from portraits.md: flat links, no pendant or emblem (no House Fennimore emblem is defined that I could find).
3. Small brown leather purse on his left hip (fits a banker), dark charcoal hose, dark brown ankle boots. No finger rings, hat, cloak or weapon.

## Issues
1. Generator backgrounds were ~204/255; lifted to ~214 (border-connected background only, no halo). Outer 3 px border now 210-221, all background.
2. Side view: the mannequin wording (t2) made no real difference; arms still hang near the body in profile. Kept t1 because its hand sits a little clearer of the purse. Both tries are in _review/_work.
3. Back view: the gold chain shows as a loop across the upper back. That's plausible for a collar chain but slightly odd; a modeller may want to shorten it.
4. Faint soft contact shade under the boots (same as Wren and Hale).
5. Checked by eye: the design matches across views (doublet buttons, collar, chain, belt, purse on his left hip, hose, boots, face, beard). No text, no rings, no glow, no blood, nothing cropped (object bbox within x 240-774, y 42-978 of 1024).
