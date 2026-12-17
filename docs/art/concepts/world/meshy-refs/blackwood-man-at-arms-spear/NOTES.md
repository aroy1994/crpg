# blackwood-man-at-arms-spear: Meshy reference set (Wave 2)
Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Made 2026-12-13 (CT) by Graphic Design for Meshy image-to-3D only. Cleaned with process_refs2.py (SCALE=0.87).

## Files
- blackwood-man-at-arms-spear-34.png, -front.png, -side.png, -back.png: 2048x2048 PNG.
- _src-1024/: original 1024 JPGs and cleaned 1024 _bg.png versions.
- Review sheet: /workspace/crpg/meshy-refs/_review/blackwood-man-at-arms-spear-views.png. Raw tries: _review/_work/blackwood-man-at-arms-spear/.

## Subject text used
> Subject: a plain infantry spear, a single object shown alone with no hand, standing perfectly vertical with the point UP. About 2.2 m long and very slender: the full spear fills the image height, and the straight ash-wood shaft is thin like a broom handle (about 3 cm thick, so the shaft is roughly 70 times longer than it is thick); the spearhead is small compared with the whole spear, about one seventh of its length, pale brown, worn and darkened where it is held; at the top an iron leaf-shaped spearhead about 30 cm long with a raised central ridge and a socket fixed with two small iron rivets; at the bottom a short plain iron butt cap. Dull, used iron with small nicks. No decoration, no pennant, no tassel, no text, no glow. Shown whole from point to butt, centred.

Picks: front t2 (t1 had a stubby, thick shaft; t2 adds the "very slender, broom-handle" wording), side t1 (edge-on), back t1, 34 = t4e.

## The 3/4 view (edited)
The generator kept returning a face-on head for the 3/4 (t1-t4). t4 had the ridge off-centre and the rivets moved left, but the leaf was only a little narrower. t4e is t4 with ONLY the spearhead narrowed horizontally to 70% about the spear axis (rows above the socket, blended over the neck); socket, rivets, shaft and butt untouched. Result reads clearly between front (full leaf) and side (edge-on). Flagging it as a hand edit.

## Lore sources
- Brief: plain spear, vertical; nothing else unless lore names one. No named spear in the laptop docs; design is a plain guess.

## Decisions
1. About 2.2 m: pale ash shaft ~3 cm, darkened at the grip; iron leaf spearhead ~30 cm with a central ridge; socket with two rivets; plain iron butt cap. No pennant, no decoration.

## Issues
1. Shaft is still a little thick for a 2.2 m spear at this framing (about 40:1 rather than 70:1); fine for Meshy, can be thinned in the model.
2. Bright pixels in front/back are steel highlights on the head, not background.
3. Checked by eye: no text, rings, glow; nothing cropped (bbox in 2048: x 978-1059, y 189-1855).
