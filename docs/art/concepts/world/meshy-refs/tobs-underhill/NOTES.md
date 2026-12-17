# tobs-underhill: Meshy reference set (Wave 1)

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 for Meshy image-to-3D only. Method and shared prompt blocks are the same as the Wren set (/workspace/crpg/meshy-refs/NOTES.md): GenerateImage (bot/media), 3/4 view first, then front/side/back using the 3/4 image as the reference, upscaled 1024 to 2048x2048 PNG (Lanczos). 1024 originals are in `_src-1024/`.

## Subject text used
Subject: Tobias "Tobs" Underhill, a halfling man in his mid 30s, about 1 m tall, ADULT proportions (not childlike): head about 1/6 of his height, adult face with faint stubble and a few laugh lines, wiry and lean, quick sly look. Curly short brown hair (warm brown). Ears are ROUNDED, HUMAN-SHAPED ears with no pointed tips. Light, slightly tanned skin. He wears a patched dark-brown leather jerkin (sleeveless, laced front, several sewn-on leather patches with visible stitching) over an off-white linen shirt with sleeves rolled to the forearm, a dark-red miner's kerchief tied loosely around his neck, brown wool trousers, a plain leather belt with a small pouch, and worn brown leather ankle boots. No weapon, no tools. Neutral A-pose: standing, arms about 30 degrees out from the body, legs slightly apart, relaxed open hands, nothing in his hands, clothing does not hide the arms or legs. Full body from head to boots.

(Setup line changed from the Wren set: "ONE character only ... generous empty margin above the head and below the boots ... very light grey". Reference line for front/side/back: "The attached reference image shows the exact same character: keep the identical design, face, hair, clothing, patches, colours, materials, proportions, size in frame and lighting; only change the camera view. Keep the same neutral A-pose with arms about 30 degrees out and empty open hands.")

## Lore and look decisions
- Sources: Anthony's brief; laptop docs (read-only): companions.md (halfling, former Hollow Banner, rogue) and portraits.md colours (clothes #5A4632, trim #6E2A22, hair #7A4A22, skin #D9AE8C). The kerchief uses the trim dark red; jerkin and trousers use the dark brown.
- Kerchief: PM confirmed "faded red miner's kerchief" and patched brown leather jerkin (6:49 PM).
- Ears drawn rounded and human-shaped (known fix; the old portrait's ear was pointed). The old portrait was NOT used as a reference image, to avoid carrying over the ear and the dated style.
- Guesses (not in the docs; boots are a guess per PM): sleeveless laced jerkin over an off-white linen shirt with rolled sleeves; patched brown wool trousers; worn brown ankle boots (not barefoot); small belt pouch on his left hip; no Hollow Banner coat (the brief says jerkin; portraits.md mentions a faded Hollow Banner coat). No weapon or tools.

## Checks and issues
1. Design matches across all four views: hair, face, kerchief, laced patched jerkin, patches on the trousers, belt and pouch, boots. Pouch is on his left hip in front and back views (consistent).
2. Side view: arms hang close to the body instead of a 30-degree A-pose (same generator limit as Wren). A second try with stronger arm wording gave the same pose and is kept only as `_src-1024/tobs-underhill-side-alt-rejected.jpg`. The pouch shows at the front of the hip in the side view.
3. Back view: kerchief knot ends hang at the back of the neck (not shown in the front view, which shows a front knot). Minor; Meshy should cope.
4. Background is light grey about 226-229/255 straight from the generator (lighter than 214, no lift needed). Border check: outer 3 px are plain background (max deviation 9/255, JPEG noise). Nothing cropped.
5. Checked by eye: no text, logos, glow, rings, violet, blood or wounds; empty hands; adult halfling proportions (head about 1/6.5 of height).
