# aurelian-vance: Meshy reference set (Wave 1)

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 for Meshy image-to-3D only. Same method as the Wren and Tobs sets: GenerateImage, 3/4 view first, then front/side/back with the 3/4 image as the reference, upscaled 1024 to 2048x2048 PNG (Lanczos). 1024 originals are in `_src-1024/`.

## Subject text used
Subject: Magister Aurelian Vance, a human man in his mid 30s, a scholar-wizard, about 1.78 m tall, slim, head about 1/7.5 of his height. Sharp, angular, clean-shaven face: high cheekbones, narrow straight nose, defined jaw, keen intelligent eyes, a faint self-assured half-smile. Dark brown hair, almost black, combed straight back and neat. Pale skin with a warm tint. He wears a long deep-blue scholar's robe (dark navy blue, #1F2E4F) of good wool, ankle length, with a tall stand-up collar, fitted long sleeves that end at the wrist (no wide hanging sleeves), a narrow pale silver-grey trim along the front opening and hem, and a short deep-blue shoulder cape fastened at the collarbone by a small plain oval silver clasp (plain polished metal, no engraving, no rings, no gem). A plain dark leather belt at the waist with a small leather book pouch, dark trousers and worn black leather boots just visible below the hem. Slightly travel-worn: dusty hem, softly creased cloth. No staff, no book in hand, no weapon, no jewellery, no glow. Neutral A-pose: standing, arms about 30 degrees out from the body, legs slightly apart, relaxed open hands, nothing in his hands, sleeves and robe do not hide the arms. Full body from head to boots.

Reference line (front/side/back): "The attached reference image shows the exact same character: keep the identical design, face, hair, clothing, trim, clasp, colours, materials, proportions, size in frame and lighting; only change the camera view. Keep the same neutral A-pose with arms about 30 degrees out and empty open hands."
Side view wording (per Wesley): "Arms held out away from the body like a mannequin, hands well clear of the hips" (try 1); try 2 added "FACING LEFT (his nose points to the left edge of the image)".

## Lore and look decisions
- Sources: Anthony's brief; laptop docs (read-only): companions.md (Collegium wizard, the Tempter), heraldry-and-symbols.md (Collegium blue #1F2E4F, silver #C0C4C8), portraits.md ("Collegium blue with a silver-trimmed cape", hair #2A1D14, skin #D6AA8A). Old portrait used for identity only (not as an image input).
- Guesses (not in the docs): ankle-length robe open at the front over dark trousers, tall stand-up collar, short shoulder cape, fitted sleeves; plain oval polished silver clasp at the collar (kept plain to avoid any ring look); brown leather belt with a small book pouch on his left hip; black boots; clean-shaven. No staff, book, seal ring or weapon shown.

## Checks and issues
1. Design matches across all four views: face, slicked-back dark hair, collar, cape, silver trim, clasp, belt, boots. The pouch is on his left hip in the 3/4, front and back views.
2. Side view: try 1 (mannequin wording) faced RIGHT and lost the pouch, so it was kept only as `_src-1024/aurelian-vance-side-alt-facing-right.jpg`. Try 2 (used) faces left as in the Wren convention. Arms are still closer to the body than a full 30-degree A-pose, but the near hand is slightly clear of the hip. The far hand shows a little in front of the robe.
3. The robe reads a little brighter blue than #1F2E4F, but it is still clearly deep Collegium blue.
4. Background is light grey, about 218-220/255, straight from the generator. Outer 3 px are plain background (max deviation 12/255 from a soft vignette and JPEG noise). Nothing cropped.
5. Checked by eye: no text, logos, glow, rings, violet or blood; hands empty.
