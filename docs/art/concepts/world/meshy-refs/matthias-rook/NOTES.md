# matthias-rook: Meshy reference set (Wave 1)

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 for Meshy image-to-3D only. Same method as the earlier Wave 1 sets: GenerateImage, 3/4 view first, then front/side/back with the 3/4 image as the reference, upscaled 1024 to 2048x2048 PNG (Lanczos). 1024 originals are in `_src-1024/`.

## Subject text used
Subject: Inquisitor Matthias Rook, a human man in his mid 50s, a stern church inquisitor, about 1.78 m tall, lean and upright, head about 1/7.5 of his height. Gaunt lean face, hollow cheeks, thin lips, long straight nose, deep-set cold pale blue-grey eyes, clean-shaven, close-cropped grey hair. He wears long plain grey wool robes (mid grey, #6B6B70), ankle length, with a stand-up collar and fitted long sleeves to the wrist, the front opening, collar, cuffs and hem bordered with a broad deep-red band (#7A1414) with a subtle woven pattern. On the left side of his chest: a small flat embroidered cloth patch about 8 cm tall, a deep-red shield-shaped patch sewn onto the robe, embroidered with an off-white sword pointing straight DOWN (hilt at the top, blade point at the bottom) with stylised flat embroidered flames in pale ochre along both sides of the blade. Flat thread embroidery only, matte, no metal, no glow, no light. A plain black leather belt at the waist, dark trousers and worn black leather boots just visible under the hem. Slightly worn and dusty from travel. No weapon, no book, no jewellery, no hat. Neutral A-pose: standing, arms about 30 degrees out from the body, legs slightly apart, relaxed open hands, nothing in his hands, sleeves and robe do not hide the arms. Full body from head to boots.

Reference line (front/side/back): "The attached reference image shows the exact same character: keep the identical design, face, hair, robes, red border, chest patch, colours, materials, proportions, size in frame and lighting; only change the camera view. Keep the same neutral A-pose with arms about 30 degrees out and empty open hands."

## Lore and look decisions
- Sources: Anthony's brief; /workspace/crpg/portraits/NOTES.md item 2 (gaunt lean face, hollow cheeks, thin lips, long straight nose, close-cropped grey hair, clean-shaven; grey robe with deep red patterned border); laptop docs (read-only): heraldry-and-symbols.md (Ashen Order: St. Hilde's flaming sword, white on deep red, point down; red #7A1414, white #EDE6DA), portraits.md (Ashen grey #6B6B70 bordered in red #7A1414).
- Badge: per Wesley, a small flat embroidered patch on the left chest: deep-red shield-shaped patch, off-white sword point DOWN, stylised pale-ochre flames, matte thread, no glow. First try was correct (crops in `_src-1024/badge-check-*.png`).
- Guesses: pale blue-grey eyes (no eye colour set); about 1.78 m; ankle-length robe with a stand-up collar and fitted sleeves, red border on the front opening, collar, cuffs and hem; black leather belt; black boots. No weapon, tabard, seal or hat (heraldry doc mentions Rook's tabard; the brief says robes, so robes were used).

## Checks and issues
1. Design matches across views: face, cropped grey hair, collar, red borders with woven pattern, chest patch (3/4 and front), belt, boots. Patch is hidden in side view (correct, it is on his left chest) and absent from the back.
2. Side view: the generator drew it facing RIGHT. Instead of a retry it was mirrored horizontally to face left (shows his right side, so the hidden patch is correct; robe is symmetric). The raw facing-right image is kept as `_src-1024/matthias-rook-side-raw-facing-right.jpg`, the mirrored 1024 as `_src-1024/matthias-rook-side.png`. Arms hang close to the body (generator limit; no extra retries).
3. Background light grey about 225-229/255 straight from the generator; outer 3 px plain (max deviation 13/255, soft vignette and JPEG noise); nothing cropped.
4. Checked by eye: no text, logos, glow, rings, violet or blood; hands empty; sword points down in both views that show it.
