# tunnel-rat: Meshy reference set (Wave 2)

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 for Meshy image-to-3D only. Method: GenerateImage, 3/4 view first, then front/side/back with the 3/4 image as the reference; then re-framed to an ~8% margin (see below) and upscaled 1024 to 2048x2048 PNG (Lanczos). 1024 sources are in `_src-1024/` (raw `*.jpg` from the generator, `*-framed.png` after re-framing).

## Subject text used
Subject: a giant tunnel rat from an old silver mine: a real brown rat (Rattus norvegicus) in natural anatomy, only scaled up to the size of a medium dog: about 50 cm tall at the shoulder, body about 90 cm long nose to rump, plus a long thick tail about 80 cm long. Fat, heavy-bodied and bold. Coarse, mangy, patchy brown-grey fur (greyish brown, thinner and scruffy in patches over the haunches and flanks, no open sores), slightly dusty with grey mine dust. Long bare scaly pink-grey tail, hairless. Pointed snout with long whiskers, small dark beady eyes (not glowing), small rounded thin ears, yellowed incisors just visible, pink-grey bare feet with clawed toes. Natural standing pose on all four feet, head level and looking forward, mouth closed, all four legs clearly visible and slightly apart so the silhouette reads, the tail extended out behind and resting lightly in a gentle curve, not wrapped around the body. Realistic animal, not a monster, no extra eyes, no armour, no mutations.

Setup line: "Square image. ONE animal only, whole, centred, nothing cropped, nothing in front of it, the whole body including the full length of the tail inside the frame, with an empty margin of about 8 percent of the image on every side. Plain flat light-grey background (very light grey, almost pale). Soft, even light from the front, no cast shadows, no fog, no motion blur, no ground, no rubble, no props." (front/side/back added: "The animal plus tail spans at most 75 percent of the image width; the tail tip stays well away from the edges.")
Reference line (front/side/back): "The attached reference image shows the exact same animal: keep the identical anatomy, fur colour and patchiness, tail, proportions, pose, size in frame and lighting; only change the camera view."

## Lore and look decisions
- Sources: wave2 brief (rat the size of a medium dog, mangy brown-grey fur, long bare tail, realistic); laptop bestiary-lore.md (read-only): "Fat grey rats, bold since the blast left food and no miners. Swarm in the rubble." Combined as a fat, heavy-bodied rat with greyish-brown, scruffy fur.
- Size: about 50 cm at the shoulder, body about 90 cm nose to rump, tail about 80 cm (guess for "medium dog").
- Natural brown-rat anatomy, small dark eyes (no glow), yellowed incisors just showing, bare pink-grey feet and tail. No sores, no blood, no mutations.

## Checks and issues
1. Views match: fur colour, body shape, ears, whiskers, feet, tail. Head faces left in the 3/4 and side views; the tail curls to one side in front and back views.
2. Mangy patches are subtle (the fur reads scruffy rather than clearly patchy). The look is a little more "natural-history illustration" than painterly.
3. Framing: the 3/4 and side views came out with the whiskers/tail within 16-26 px of the edge. All four views were scaled by the same factor (0.905) and re-centred on a flat background of the same grey, so the size in frame stays consistent across views. Final margins (of 1024): 3/4 L/R 90/88, side 83/82, front and back larger; top/bottom all >= 167 px. Nothing cropped (tail tip and whiskers intact).
4. A second 3/4 try (more painterly, but bigger in frame and with bared teeth) was rejected; kept as `_src-1024/tunnel-rat-34-try2-rejected-tight-frame.jpg`.
5. Background light grey about 233-235/255; outer 3 px plain (max deviation 2/255 after re-framing); no text, glow, rings, violet, blood or gore.
