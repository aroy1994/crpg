# elinor-thorne: Meshy reference set (Wave 1)

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 for Meshy image-to-3D only. Same method as the Wren, Tobs and Vance sets: GenerateImage, 3/4 view first, then front/side/back with the 3/4 image as the reference, upscaled 1024 to 2048x2048 PNG (Lanczos). 1024 originals are in `_src-1024/`.

## Subject text used (3/4 view, try 2, the one kept)
Subject: Lady Elinor Thorne, a human noblewoman in her mid 40s, the ruling lady of a small mining town, proud, composed and tired, about 1.70 m tall, slim upright posture, head about 1/7.5 of her height. Long oval face, high cheekbones, straight narrow nose, fair skin, faint crow's feet, calm grey-green eyes. Dark brown hair pinned up in a braided coil at the back of the head, grey at the temples. She wears a modest, well-made but slightly worn dark forest-green wool gown (muted deep green, #2F5233): high stand-up collar edged with thin silver piping, long fitted sleeves to the wrist, a fitted bodice, a plain narrow dark leather belt at the waist, and a full skirt that falls to the ankles with the hem just clear of the floor, showing the toes of plain dark leather shoes. Centred on her upper chest just below the collar: a flat silver brooch about 5 cm wide, shaped like three separate curved thorns standing UPRIGHT side by side, all three points aimed straight up at her chin, the middle thorn slightly taller, joined at the bottom by one short horizontal silver bar (like a small three-pronged crest; not a branch, not antlers, no gems, no rings). Neutral A-pose: standing, arms about 30 degrees out from the body, feet slightly apart under the skirt, relaxed open hands, nothing in her hands, sleeves do not hide the arms. Full body from head to feet.

Reference line (front/side/back): "The attached reference image shows the exact same character: keep the identical design, face, hair, gown, piping, brooch, colours, materials, proportions, size in frame and lighting; only change the camera view. Keep the same neutral A-pose with arms about 30 degrees out and empty open hands."
Note: the front/side/back prompts carried the try-3 brooch wording ("three rose thorns ... on a short curved silver stem") by mistake; the reference image drove the design and all three views show the same upright three-prong brooch as the kept 3/4.

## Lore and look decisions
- Sources: Anthony's brief; /workspace/crpg/portraits/NOTES.md item 1 (long oval face, high cheekbones, straight narrow nose, fair skin, faint crow's feet, dark brown braided coil greying at the temples, dark green high-collared gown with silver piping, three-thorn brooch); laptop docs (read-only): heraldry-and-symbols.md (House Thorne: three white thorns, points up, on deep green #2F5233, white #E8E4D8), portraits.md (Thorne green and white).
- Guesses: grey-green eyes (no eye colour set; PM said pick natural); about 1.70 m; ankle-length plain wool gown with a narrow brown leather belt and dark leather shoes; no cloak, no other jewellery. Piping reads pale silver-white (fits both the silver piping and Thorne white).

## Checks and issues
1. Brooch took 3 tries on the 3/4 view (max 3): try 1 read as a sideways twig/antler, try 3 as a barbed-wire band (both kept in `_src-1024/` as rejected). Try 2 (used) shows three upright points on a short bar, matching "three thorns, points up", but the thorns are straight rather than curved, and in the 3/4 and side views a short stem below makes it read a little like a small trident. In the front view it reads as three short spikes on a bar. The brooch is small; Meshy will treat it as a texture detail.
2. Design matches across views: face, braided coil, collar, pale piping on collar, shoulders and cuffs, belt with hanging tail, gown length, shoes.
3. Side view faces left; arms hang close to the body (generator limit, no extra retries per Wesley).
4. Background light grey straight from the generator (see values in the run log); outer 3 px plain; nothing cropped.
5. Checked by eye: no text, logos, glow, rings, violet or blood; hands empty.
