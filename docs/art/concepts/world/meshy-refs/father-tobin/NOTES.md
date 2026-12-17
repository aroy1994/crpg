# father-tobin: Meshy reference set (Wave 1)

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 for Meshy image-to-3D only. Same method as the earlier Wave 1 sets: GenerateImage, 3/4 view first, then front/side/back with the 3/4 image as the reference, upscaled 1024 to 2048x2048 PNG (Lanczos). 1024 sources are in `_src-1024/`.

## Subject text used (3/4 try 3, kept; also used for front/side/back)
Subject: Father Tobin, an elderly human village priest in his mid 60s, gentle and worn out, about 1.72 m tall, soft and somewhat plump with a rounded belly, head about 1/7.5 of his height. Round soft tired face, plump rosy cheeks, kind drooping eyes with heavy lids and bags under them, clean-shaven, wispy thin white hair around a bald crown. He wears long plain undyed off-white wool robes (#E8E2D0, creamy natural wool, not bright white), ankle length, loose but with fitted sleeves to the wrist, a simple rounded collar, a plain undyed rope belt tied at the waist; the hem is slightly grubby with dust. On his chest, hanging from a plain brown leather cord around his neck: a flat gold sun pendant about 7 cm across, a small solid gold disc with EXACTLY SEVEN short pointed rays (a seven-pointed sunburst like a seven-pointed star: one ray points straight UP to the cord loop, and the other six rays are spread evenly around, so there is NO ray pointing straight down; the bottom of the pendant is a gap between two rays). Seven rays total, not six, not eight. Flat matte old gold, no ring or circle around it, no engraving, no gems, no glow. Plain worn brown leather shoes just visible under the hem. No stole, no hat, no book, no staff, no rosary. Neutral A-pose: standing, arms about 30 degrees out from the body, feet slightly apart, relaxed open hands, nothing in his hands, sleeves do not hide the arms. Full body from head to feet.

Setup line for this asset (asks for a wide top margin): "Square image. ONE character only, whole, centred, nothing cropped, nothing in front of him. Leave a wide empty margin ABOVE the head (at least one tenth of the image height) and below the feet; the whole figure is a little smaller in frame. Plain flat light-grey background (very light grey, almost pale). Soft, even light from the front, no cast shadows, no fog, no motion blur, no ground clutter."
Reference line (front/side/back): "The attached reference image shows the exact same character: keep the identical design, face, hair, robes, rope belt, the seven-rayed gold pendant, colours, materials, proportions, size in frame (same wide top margin) and lighting; only change the camera view. Keep the same neutral A-pose with arms about 30 degrees out and empty open hands."

## Lore and look decisions
- Sources: Anthony's brief (60s, round tired face, undyed white robes, gold sun with EXACTLY seven rays); /workspace/crpg/portraits/NOTES.md item 4 (round soft face, plump rosy cheeks, kind drooping eyes, wispy white hair around a bald crown, undyed off-white robe, small gold seven-pointed sunburst); laptop docs (read-only): heraldry-and-symbols.md (Church: the Sevenfold Ray, "a gold ring with seven short rays on white", gold #C9A227), portraits.md (undyed white #E8E2D0 with a gold stole).
- W17 / Wesley: no ring around the sun, so the pendant is a solid gold disc with seven pointed rays (no ring), on a brown leather cord.
- Guesses: no stole (portraits.md mentions a gold stole; the brief does not; left off so the pendant is the only emblem); rope belt; brown leather shoes; about 1.72 m, plump; clean-shaven; no book, staff or hat.

## Seven-ray pendant: how it was fixed
1. The generator drew 8 rays on all three 3/4 tries, even with "one ray straight up, no ray straight down, seven total" wording (zoom crops: `_src-1024/sun-check-34-try1..3.png`). The views generated from try 3 also had 8 rays.
2. Fix: the 8-ray pendant was painted out in the 34, front and side images (OpenCV inpaint of the gold area; in the side view the part over the background was reset to the flat background colour) and replaced by a drawn flat old-gold 7-ray sunburst (darker edge, lighter upper bevel, small centre disc, light noise), with the leather cord redrawn down to a small bail. The side view uses the same star squashed to 55% width for the turned angle. Script: `_src-1024/seven-ray-composite.py`; untouched generator images: `_src-1024/father-tobin-{34,front,side}-raw8.jpg`; zoom checks: `_src-1024/sun-check-{34,front,side}-final.png`.
3. Counted by eye in every view that shows it: 34 = 7, front = 7, side = 7; the back shows no pendant (only the cord at the neck). No glow, no ring.
4. The drawn pendant is a little flatter and cleaner than the painted robe around it; it is small, and Meshy treats it as a texture detail.

## Checks and issues
1. Views match: face, bald crown with wispy white hair, off-white robe, rope belt with hanging knot ends (front/side), shoes, pendant. Sleeves came out wider than the "fitted" wording (bell sleeves), consistently across views.
2. Side view faces left; the near arm hangs closer to the body than 30 degrees (no extra retries). In the side view there is a faint smooth patch at the belly edge under the pendant from the paint-out.
3. Top margin: head top at 73-83 px of 1024 (about 7-8 percent of the height) in all views; bottom margin 70-87 px. Nothing cropped.
4. Background light grey about 225-227/255; outer 3 px plain (max deviation 15/255, soft vignette); no text, logos, glow, rings, violet or blood; hands empty.
