# hollow-banner-archer-bow: Meshy reference set (Wave 2)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Same method as hollow-banner-archer (SCALE=0.87, flat 214 background).

## Files
- hollow-banner-archer-bow-34.png, -front.png, -side.png, -back.png: 2048x2048 PNG.
- _src-1024/: original 1024 JPGs and cleaned 1024 _bg.png versions.
- Review sheet: /workspace/crpg/meshy-refs/_review/hollow-banner-archer-bow-views.png. Raw tries: _review/_work/hollow-banner-archer-bow/.

## Subject text used
> Subject: a plain wooden longbow, STRUNG, a single object shown alone with no hand, no arrow and no quiver. About 1.8 m tall, one piece of pale-brown yew with darker heartwood on the belly side, a simple D-shaped profile tapering evenly to both tips, small plain horn nocks at the tips, a plain linen bowstring pulled straight between the tips, a wrapped brown leather grip at the centre. Worn and used: scuffs, darkened grip, small dents. No carving, no decoration, no text, no glow. Standing perfectly vertical, upper tip at the top, lower tip at the bottom, centred, the gentle curve of the strung bow and the straight string both clearly visible.

STRUNG bow (per the brief). Views:
- side: full profile, curve and string with the widest gap (string on the left). Raw: side-t1 (note: the first profile render, string on the right, was overwritten in _work by this one; 34-t1.jpg in _work is the same image as side-t1).
- front: face-on to the back of the bow, string hidden behind the stave.
- back: face-on to the belly, string running down the middle in front of the stave.
- 34: t4, turned ~25-45 degrees: shallower foreshortened curve and the string close beside the stave (about a third of the profile gap). Clearly different from the front (string visible, curve visible). Tries t2, t3, t5 came out as plain profiles and were not used.

## Lore sources
- Brief: plain wooden longbow, strung, vertical. No named bow in the laptop docs; design is a plain guess.

## Decisions
1. About 1.8 m, one-piece pale yew with darker belly, D profile, plain horn nocks, linen string, brown leather-wrapped grip. No carving.
2. In the 34 the string sits on the right; in the side view on the left (the bow is turned the other way). Both are valid views of the same bow; Meshy reads them as views of one object.

## Issues
1. Generator backgrounds were warm grey (~186/182/179); replaced with flat 214, including the enclosed gap between string and stave. Checked at zoom: string intact.
2. The 34 view needed 5 tries; the generator kept returning a flat profile.
3. Checked by eye: no text, rings, glow; nothing cropped (bbox in 2048: x 927-1145, y 157-1886).
