# The character generator (HH-8)

**Choice: UMA** (Unity Multipurpose Avatar) 3.1.7, owner's decision on 18 December 2026. The planned side-by-side
test (UMA against Meshy base bodies with Blender shape keys) was skipped at the owner's word, so there are no
comparison renders.

Why UMA fits:
- Runtime morphs (DNA) and wardrobe out of the box, so a character is saved as data (ancestry, body type, slider
  values, colours, wardrobe choices), never as a mesh.
- One human base drives every ancestry through DNA ranges, so dwarves, elves and halflings share clothing and armour
  fitting.
- Humanoid avatar, so our Mixamo clips retarget onto it like every other figure.
- MIT licence, free, maintained (3.1.7 released 6 Dec 2026).

How it is kept: UMA lives in `Assets/UMA/` but is git-ignored (owner, 18 Dec: no more Git LFS for large art).
`Tools/Setup/install-uma.ps1` fetches the same release file (checked by SHA-256) and imports it, so the project
builds from git plus that script. UMA needs Unity's Timeline package, which is in `Packages/manifest.json`.

What to watch: UMA's bundled look is realistic; our art direction is stylized and hand-painted, so the skin, eye and
hair textures are repainted or tinted toward our palette (HH-11), and the result is checked from the game camera
under each scene's lighting.
