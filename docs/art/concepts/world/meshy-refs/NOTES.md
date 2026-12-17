# Meshy reference images: first test set

Scope: world

Generated 2026-12-13 for the new art direction (`/workspace/crpg/docs/art-direction.md`, semi-realistic painterly). For Meshy image-to-3D only; nothing was copied to any other computer.

## Method
1. Generator: the box GenerateImage tool (cursor.studio GetDynamicTools/CallDynamicTool were not available in this run; bot/media generateImage is the same GenerateImage tool). Native output is 1024x1024 JPEG, no larger size offered.
2. Each asset: the 3/4 view first, then front, side and back, each using the 3/4 image as reference_image_paths.
3. Upscaled 1024 -> 2048x2048 with Lanczos (PIL) and saved as PNG. Originals are kept in `_src-1024/` (1024 JPG).
4. Background fix: the generator gave medium-grey backgrounds (about 170-182/255) for shield, stall, barrel and crate. Those were lifted to light grey (~214/255) by recolouring only the background area (flood fill from the border; whole-image background match for the stall). The `*_bg.png` files in `_src-1024/` are the lifted 1024 versions.

## Shared prompt text
Base block:
> Art for a fantasy RPG, to be used as an image-to-3D reference. Style: semi-realistic and painterly: realistic proportions, construction and materials, with a hand-painted feel in the colour (soft value shifts, warm and cool variation), never photographic, never cartoonish, no outlines. A lived-in late-medieval Holy Roman Empire world: everything worn and used. Muted earth tones. No text, letters, numbers, logos, signatures or watermarks. Rated Teen: no blood, gore, wounds, nudity or revealing clothes. Original design only. No glowing effects, no concentric rings. Realistic scale.

Setup line:
> Square image. ONE object only, whole, centred, nothing cropped, nothing in front of it. Plain flat light-grey background. Soft, even light from the front, no cast shadows, no fog, no motion blur, no ground clutter.

View lines:
- 34: View: three-quarter front view at eye level.
- front: View: perfectly flat orthographic FRONT view, looking straight at the front, camera at mid-height, no perspective.
- side: View: perfectly flat orthographic SIDE view (profile, facing left), camera at mid-height, no perspective.
- back: View: perfectly flat orthographic BACK view, looking straight at the back, camera at mid-height, no perspective.

Reference line (front/side/back only):
> The attached reference image shows the exact same object: keep the identical design, colours, materials, proportions, size in frame and lighting; only change the camera view.

## Per-asset subject text
### wren-ashby
Subject: Wren Ashby, a human woman about 40, veteran soldier, steady and weathered face, short practical dark-red hair, about 1.75 m tall, head about 1/7.5 of her height. She wears grey riveted mail over a padded grey gambeson, a plain grey sash across the body, worn leather boots and belt. Neutral A-pose: standing, arms about 30 degrees out from the body, legs slightly apart, relaxed open hands, nothing in her hands, sleeves and clothing do not hide the arms or legs. Full body from head to boots.

### wren-longsword
Subject: a plain, well-used knightly longsword, single object, laid out straight and diagonal-free: blade pointing straight up, hilt at the bottom, shown alone with no hand and no scabbard. Straight double-edged steel blade with a fuller, simple steel crossguard, wrapped leather grip, plain round steel pommel; nicks, dull worn steel, slightly darkened leather. No engraving, no text, no glow. About 1.1 m long, shown whole. Keep the blade pointing straight UP in the frame, hilt at the bottom, exactly like the reference; show it rotated 90 degrees about its vertical axis so the blade appears in profile (edge-on, narrow).

### wren-shield
Subject: a plain round wooden shield about 70 cm across, painted plain flat grey, worn and scuffed with chipped paint showing bare wood at the edges, a plain iron rim and a plain iron boss in the centre, no emblem, no pattern, no text. Shown alone, upright, whole, no arm straps visible from the front; the back view shows the wooden planks, leather grip and arm strap.

### old-dell-house
Subject: a two-storey timber-framed village house, Old Dell, late-medieval German style. Stone ground floor (rough limestone), oak timber frame upper floor with ochre plaster panels, steep slate roof, one stone chimney, a plank door and shuttered windows, worn and lived-in, weathered. Just the building on the grey background, no ground clutter, no plants, no people, no smoke, whole building visible with a thin flat base, square footprint seen at a slight rectangle, door on the front facade. This is the narrow gable-end side of the house (the side wall with the chimney), with the same materials and roof as the reference; the plank front door is NOT on this side, only one shuttered window on each floor.

### market-stall
Subject: a timber market stall, rustic oak posts and beams, with a striped cream-and-green cloth awning on top, a plank counter at the front with woven baskets of vegetables (cabbages, carrots, onions, turnips) and a few clay crocks on it. Worn and used. Whole stall visible, plain flat base, no ground clutter, no people, no sign boards and no text. Seen from the LEFT END of the stall (true side elevation, narrower than the front view). The cream-and-green striped cloth awning forms an A-shaped gable roof seen end-on: both sloping cloth panels with their stripes clearly visible and running down the slope, same as the reference. Counter plank and the nearest baskets seen in profile; same posts, height and colours as the reference.

### barrel
Subject: an iron-bound wooden barrel, oak staves, several flat iron hoops, flat top lid, worn and weathered, standing upright, whole, single object, no contents spilling, no markings or text.

### crate
Subject: a sturdy wooden storage crate, rough planks with corner battens, nailed, worn and weathered, a plain lid on top, whole, single object, no markings or text, no contents visible. Seen from the SHORT END of the crate, a true side elevation: the end panel is narrower than the front (about 60 percent of the front width), with the same planks, battens and height as the reference.

### handcart
Subject: a wooden handcart, two spoked wooden wheels with iron tyres, a plank bed with low sides, two long push handles at the back and a front stand leg, worn and weathered, empty, whole, single object, no markings or text.

## Issues
1. Backgrounds were medium grey from the generator; lifted to light grey as described above. Faint soft ground contact shade remains under some objects (feet, house base, handcart wheels); no cast shadows on the ground plane beyond that.
2. wren-ashby: the four views match well (hair, mail, sash, boots, belt). Side view arms hang closer to the body than a true 30-degree A-pose; back view hands slightly turned. The sash knot is on the right hip in the back view (not visible from the front).
3. market-stall: the side view shows the counter and baskets from the front-like angle, not a true narrow end elevation. The generator kept reverting to a front-like view. A first attempt at an end view lost the cloth stripes, so it was rejected. Treat the side view as approximate; use 34/front/back for Meshy if needed.
4. old-dell-house: side view is the chimney gable end (one window per floor, no door); the 3/4 view door position matches front. Back has no door.
5. crate, barrel: front, side and back are near-identical (symmetric objects); crate side is a little narrower than the front. The barrel and crate 3/4 views show a top the others do not (slightly above eye level).
6. handcart: the side view fills the frame width to x=1007 of 1024 (not cropped, but tight margin).
7. wren-longsword: the side view is the blade seen edge-on; the front/side/back show the blade point up. The sword reads thin in the frame (narrow aspect).
8. wren-shield: plain grey painted round shield; the back view shows a leather grip and strap (reasonable for a shield; no text).
9. All images checked by eye for no text, logos, glow, concentric rings or blood. Nothing cropped (border check: no object pixels in the outer 3 px).
