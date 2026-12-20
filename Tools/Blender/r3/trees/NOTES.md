# Dellwood trees (QB-13, 2026-12-19)

Replacements for the round-blob broadleaf trees at Silverdell's west edge, plus a matching conifer. Built by
`trees.py`; rebuild with `blender --background --factory-startup --python trees.py -- [names] [--grove] [--tex]`.

| File | Kind | Size x × y(up) × z (m) | Tris LOD0 / LOD1 / LOD2 | Stands in for |
|---|---|---|---|---|
| `fbx/tree_dell_a.fbx` | broadleaf, smaller | 4.6 × 6.2 × 4.9 | 1,774 / 655 / 282 | tree_a (4.1 × 5.9 × 4.2) |
| `fbx/tree_dell_b.fbx` | broadleaf, larger | 6.1 × 8.2 × 6.4 | 2,433 / 938 / 403 | tree_b (5.8 × 8.0 × 5.4) |
| `fbx/tree_dell_pine.fbx` | conifer (spruce/fir) | 4.1 × 7.4 × 4.0 | 2,741 / 1,328 / 561 | tree_c (4.0 × 6.9 × 4.0) |

- **Shape:**
  - A short bole forks into 3–5 leaning limbs, with side branches and twigs.
  - Leaf clumps grow only on the outer twigs, so limbs show under the canopy.
  - One side of each crown is thinned, and a fifth of the clumps are dropped at random, so sky shows through.
  - Each clump is 5–7 folded alpha cards, not a shell.
  - The conifer has whorls of drooping branches that shorten upward, with some branches and whole whorls missing so
    the tiers separate, and a bare lower trunk with dead stubs.
- **Pivot and LODs:** the pivot is the trunk base at the origin. LODs are sibling objects `<name>_LOD0/1/2`:
  - LOD1 keeps 55 % of the cards (grown ×1.3) and drops the twigs;
  - LOD2 keeps 30 % (×1.75), with only the trunk and main limbs.
- **Axes:** the same as Blender 2: 1 unit = 1 m, −Z forward, Y up.
- **Vertex colour `sway`:** the Blender 2 convention (R bend, G phase per limb, B leaf flutter), so `Crpg/World/Lit`'s
  `_SWAY` mode can drive it.
- **Materials** (two slots each):
  - `tree_dell_a_bark` / `tree_dell_a_foliage`;
  - `tree_dell_b_bark` / `tree_dell_b_foliage`;
  - `tree_dell_pine_bark` / `tree_dell_pine_needles`.
- **Textures** (`textures/`):
  - `T_tree_dell_leaves.png` is shared by both broadleaves; `T_tree_dell_pine_needles.png` is for the conifer. Both
    are 1024 px, plain green, with an alpha cut. Each is a 2 × 2 atlas: bright, mid, dark (inner crown) and sparse
    sprays.
  - `T_<name>_bark.png` is a 512 px tiling bark.
  - Leaf colour is bled into the transparent texels.
  - Files starting `_preview_` are preview-only recolours; don't import them.

## For the rebuild
- **The names are chosen for `NatureAssets`:**
  - `tree_dell_a` and `tree_dell_b` start with `tree_`, and their foliage materials contain `foliage` (no `pine`), so
    the turning-leaves pass gives them the ochre, russet and shade copies.
  - `tree_dell_pine` contains `pine`, so it is not treated as a broadleaf and stays evergreen. It also gets no
    edge-shade copy. If the edge needs it darker, it needs its own rule.
- **`KitLibrary.TrunkOnly`** names tree_a/b/c. Add the three new names, or the whole crown blocks movement.
- **Foliage material:** alpha clip at 0.5, two-sided. The cards face outward and their normals are bent outward from
  the crown, so it shades as one loose mass.
- **Preview check:** `previews/<name>.png` panels 5–6 show the broadleaf after `AutumnPixel` (russet, then ochre in
  shade), computed with the same formula as `NatureAssets`. Both read as turned leaves, not as balls.

## Checked
- **Three render rounds:** game camera 3/4 at 50°, front, side, top (gaps) and recolour, with the 1.8 m block.
  `previews/grove.png` shows a mixed wood at play distance.
- **Round 1:** leaves rendered black (inward face normals), and the atlas was upside down. Both fixed.
- **Round 3:** opened the crowns further and thinned the pine's hanging sprays.

## Not checked, and limits
- Not checked in Unity, under the scene's lighting, or with `_SWAY` wind.
- The pine sprays' outer edges are a little straight and fan-like close up; at game distance they read as needles.
- A reference photo of the Dellwood (species, how bare it is in Leaffall) would have helped.
