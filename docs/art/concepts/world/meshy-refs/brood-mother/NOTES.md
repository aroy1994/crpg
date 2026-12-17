# brood-mother: Meshy reference set (Wave 3)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Method: GenerateImage, 3/4 view first (2 tries), then front/side/back with the chosen 3/4 as the reference. Cleaned with _review/_work/process_refs2.py (SCALE=0.87, flat 214 background, floor shadow removed, enclosed background pockets cleared). Shared meshy-refs/NOTES.md not edited.

## Subject text used
> Subject: a brood-mother, a huge low-built cave arthropod boss, about 10 m long and 4 m tall, plated in hard pale chitin: bone-ivory to pale ochre (#B8A98A) on the top plates, darker ochre-brown (#7A6A4F) at the joints and under-plates, with subtle pearl and ochre accents; matte, weathered and scuffed, a few chips and scratches in the shell (no wounds). A broad, wide, segmented carapace of overlapping armour plates, a heavy rounded abdomen behind, and TEN pairs of strong thick jointed legs planted wide on the ground with clear gaps between the pairs so the silhouette reads. A broad heavy armoured head, a wide mouth framed by two large curved mandibles (closed, nothing in them), small plain dark eyes (two only, no glow, no extra eyes), two short antennae. Menacing, ancient and powerful, but no open flesh, no fluids, no drool, no skeleton look, no egg sacs, no webs. It is not a centipede: a wide, crab-and-beetle-like mother creature, built low to the ground. Pose: neutral prowl, all legs planted on flat ground, body level and symmetrical, head forward and slightly lowered.

Picks: 34 t1 (of 2; t2 showed rows of small teeth inside the mouth, t1 is cleaner), front t1, side t1 (one try), back t2. Back t1 was rejected: it repeated the front (head and mandibles toward the camera); back t2 used explicit "camera behind the tail, head hidden" wording with the 34 and side as references.

## Sources and guesses
- wave3-brief.md item 13; creatures/NOTES.md sheet 22 (brood-horror-02, W17 audit); concept-art-prompts item 22 ("built low to the ground. Unsettling but no gore").
- Scope: world line per the brief (question 13: the Breach is Elder, but the creature carries no Elder motif).
- GUESS: 10 pairs of legs asked; the generator drew about 6-7 pairs per side (counts differ a little between views). Meshy will average them; leg count can be fixed in Blender.
- Egg sacs left out (brief question 4).

## Real-world size
About 10 m long and 4 m tall (GUESS, brief question 1; the audit also floats ~3 m x 6 m; Anthony to confirm).

## Palette table (shell variants by retexture; same mesh)
| Area | Variant A (base, as pictured) | Variant B | Variant C |
|---|---|---|---|
| Top plates | bone-ivory / pale ochre #B8A98A | ash grey-tan #9C9484 | darker ochre #9A8058 |
| Joints, under-plates | ochre-brown #7A6A4F | grey-brown #5E584C | dark brown #5A4632 |
| Plate seams | dark brown #4A3C2C | same | same |
| Claws and mandible tips | dark ochre-brown #5A4A36 | same | near-black brown #2E261E |
| Eyes | plain dark #1E1A16 | same | same |

## Checks and issues
1. Side view (one try, kept): reads well; legs clear of each other; mouth slightly open with the mandibles.
2. The mouth is a dark opening between the mandibles in the 34 and front (no teeth, flesh, drool or fluids).
3. The tail end has a short pointed tip plate (back and side); a carapace plate, not a stinger.
4. No egg sacs, webs, glow, extra eyes, frost, violet or blue-white; no rings; nothing cropped. Floating on the background (no ground), as with the other creatures.
5. Bbox in 2048: 34 x 194-1855, y 451-1640; side x 207-1855, y 563-1510; front y 429-1637; back y 442-1646 (side margins about 9.5%).

6. Background fix 2026-12-13 8:43 PM CT: a faint lighter rectangle (215-217) was in the background, as on the statue; all four PNGs run through _review/_work/bgflatten.py (flat 214, 0 px off by more than 3 outside the subject edge). Pre-fix PNGs and review sheet in _old/pre-bgflatten/; review sheet rebuilt.

## Questions for PM
- Scale: 10 m x 4 m (used) or the smaller 3 m x 6 m (brief question 1)?
- Leg count: 10 pairs in the brief vs about 6-7 drawn; fix in Blender, or regenerate?
- Separate brood-egg-cluster set wanted (brief question 4)?

## Files
- brood-mother-34.png, -front.png, -side.png, -back.png: 2048x2048 PNG.
- _src-1024/: original 1024 JPGs and cleaned 1024 _bg.png versions.
- Review sheet: /workspace/crpg/meshy-refs/_review/brood-mother-views.png. Raw tries: _review/_work/brood-mother/.

## PM answers (via Wesley, 2026-12-13 8:45 PM CT)
- **Scale:** default 10 m long by 4 m tall; Claude Code sets the final scale in Unity, and Anthony may shrink it toward 3 by 6 m. Keep the low, long proportions as drawn.
- **Legs:** 6–7 leg pairs is the design now. Do not regenerate or correct the count.
- **Egg cluster:** handled as a separate Blender concept sheet (static prop, Scope: world), not a Meshy set. See blender-queue.md row C9b.
