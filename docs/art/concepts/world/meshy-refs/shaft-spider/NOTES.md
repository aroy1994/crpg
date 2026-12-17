# shaft-spider: Meshy reference set (Wave 2)

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 for Meshy image-to-3D only. Method: GenerateImage, 3/4 view first, then front/side/back with the 3/4 image as the reference; re-framed to an ~8% margin and upscaled 1024 to 2048x2048 PNG (Lanczos). 1024 sources are in `_src-1024/` (raw `*.jpg`, re-framed `*-framed.png`, script `reframe.py`). Base block is the same painterly block as rubble-crawler.

## Prompt text used
Setup line: "Square image. ONE creature only, whole, centred, nothing cropped, nothing in front of it. The ENTIRE creature, all eight legs to their tips, fits inside the middle 80 percent of the image, with an empty margin of at least 8 percent of the image on every side. Plain flat light-grey background (very light grey, almost pale). Soft, even light from the front, no cast shadows, no fog, no motion blur, no ground, no web, no rubble, no props."
Subject: Subject: a shaft spider from an old mine: a real hunting spider (like a wolf spider or huntsman) in natural anatomy, scaled up to the size of a medium dog: body (head-chest plus abdomen) about 70 cm long, legspan about 1.6 m, standing about 45 cm tall at the leg joints. Dusty mid-grey to ash-grey colouring with subtle darker grey bands on the legs and a faint darker pattern on the abdomen, short coarse hair all over, longer bristly hairs on the legs. Eight thick, hairy, jointed legs spread wide and planted on the ground around the body, knees raised, so the silhouette reads clearly; two short pedipalps at the front; a cluster of small dark glossy eyes (two large forward-facing, the rest small, real spider arrangement, not glowing); dark chelicerae with fangs closed, no venom, no drips. Natural standing pose, calm, body level. Realistic animal, not a monster, no extra limbs, no web, no egg sac, no mutations.
Reference line (front/side/back): "The attached reference image shows the exact same spider: keep the identical anatomy, colours, hair, leg pose, painterly finish, size in frame (whole spider inside the frame with an 8 percent margin) and lighting; only change the camera view."
Front and back asked for a LOW HORIZONTAL (ground-level) camera, face-on / rear-on. Side retries (kept: try 3) used: "View: TRUE SIDE PROFILE, 90 degrees from the front: the camera is on the ground level with the body, looking at the spider's RIGHT flank; the spider faces exactly LEFT. The head-chest is on the left, the abdomen on the right, both seen in silhouette from the side; we see only ONE eye-cluster edge, NOT the face. The four right legs arch up above the body and come down to the ground line in a row, the four left legs show faintly behind them. Long, low, horizontal silhouette, every leg tip inside the frame."

## Lore and look decisions
- Sources: wave2 brief (grey spider the size of a medium dog, hairy legs, realistic, no web); laptop bestiary-lore.md (read-only): "Shaft spider (hunting-spider): Grey, dog-sized, hangs in the old shafts ... venomous bite ... throws web ... strikes from above."
- Wolf-spider/huntsman build (a hunting spider, matching the data id), body about 70 cm, legspan about 1.6 m (guess for "dog-sized"); dusty mid/ash grey with faint darker leg bands; real eye arrangement, small dark eyes, no glow; fangs closed, no venom drips; no web or egg sac.

## Checks and issues
1. Views match: grey colour, hair, leg banding, eye cluster, chelicerae, abdomen shape, leg pose.
2. Front view: face-on and symmetric, with the camera slightly above eye level (the top of the abdomen shows behind the head). Back view: close to ground level, symmetric, the rear of the abdomen centred; a faint soft contact shade shows on the ground under the abdomen.
3. Side view: the generator kept turning it toward a 3/4. Try 1 and try 2 were 3/4-like and are kept in `_src-1024/` as rejected; try 3 (used) is the closest to a profile (about 70 degrees, ground level, facing left), but the face and the far legs are still partly visible. Max 3 tries reached.
4. Leg count reads as eight in the 3/4 and front views; in back and side, some legs overlap.
5. Framing: all four views scaled by the same factor (0.912) and re-centred on a smooth background built from each image's own background. Final margins (of 1024): 3/4 L/R 87/86, front 82/80, side 83/83, back 98/97; top/bottom all >= 183 px. Every leg tip inside the frame in every view.
6. Background light grey about 233-237/255; outer 3 px plain (max deviation 1/255). No text, glow, rings, violet, venom, blood or gore.
