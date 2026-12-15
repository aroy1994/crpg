# Brief for every Blender-2 worker (read first)

You are one worker in a sequence that carries out `docs/systems/blender-2.md`. Each worker does one set, then stops.

## Hard rules
- **Never change anything in `C:\Users\antho\CRPG`**: no edits, no new files (including `__pycache__`), no `git pull`, `checkout`, `commit` or `stash`. Another session is running Batch 9–11 there. Reading is fine. To read the spec use `git -C /c/Users/antho/CRPG show origin/main:<path>` (the working tree may be on another branch); `git fetch origin` is allowed.
- **Never open Unity.**
- Work only in `C:\Users\antho\CRPG-blender-out\`. Set `PYTHONDONTWRITEBYTECODE=1` for Blender runs, and import the library from `C:\Users\antho\CRPG-blender-out\_lib` (a copy of the repo's `Tools/Blender/Models/_lib`), never from the repo.
- Don't ask the owner questions. Pick sensible defaults and list them in `SUMMARY.md` under "Defaults chosen".
- Blender 5.3.1: `"C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" --background --python <script> -- <args>`. Use Blender's Python for helper scripts; **never run bare `python`, `py` or `pip`** (on this laptop that starts Windows' Python install manager). Blender needs absolute Windows-style paths (`$(pwd -W)` in Git Bash).
- Run **at most 2 Blender processes at once**: the laptop is also running Unity batch work.
- Teen rating: no blood, gore, nudity. No text, letters, logos or watermarks on any model (signboards are blank). Original designs only; don't copy any game or studio.
- Elder Age look (seamless dark stone, rings/concentric channels, cold blue-white light, violet frost) **only** on Elder, Vigil and Touched pieces. Other magic or emission is warm (fire, lamps). No amethyst or diamond gems; no torcs or penannular brooches. Skarn carving: open spirals and knotwork, never closed rings.

## What to read
- Spec: `docs/systems/blender-2.md`. Look: `docs/art/art-direction.md` (semi-realistic painterly; real construction; painted feel in BaseColor; worn; no outlines, no photo textures, no visible tiling, no plastic shine; readable from a camera about 50° down).
- Map packing and the 14 December sets: `docs/art/blender-models.md`. Lore: `docs/world/` (Silverdell Life, Starting Town and First Dungeon, Elder Age Look, Heraldry and Symbols, Readables). Concept sheets: `docs/art/concepts/`.
- The proven toolkit and examples: `C:\Users\antho\CRPG\Tools\Blender\Models\` — `_lib/mk.py` (parts, high/low build, `bake_textures` writes BaseColor/Normal/Mask/ORM, `make_lod`, `render_views` with the 1.8 m figure, `export` FBX+GLB, `build_piece`), `_lib/surf.py` (coursed stone, slates, planks, plaster, wattle, panes, matching materials), and kits such as `mine-kit/`, `chapel-interior/`, `house-interior/`, `clutter/` (pattern: `common.py`, `pieces_*.py`, `build.py`, `run.sh`, `demo.py`). Copy patterns from them into your set folder; don't edit them in place.
- The old pieces being replaced: FBX in `C:\Users\antho\CRPG\Assets\_Project\Art\Generated\<Set>\`, and the old builders `C:\Users\antho\CRPG\Tools\Blender\build_kit.py`, `kitlib.py`, `build_town_life.py`, `build_market_stalls.py`, `build_figures.py`. **A replacement keeps the old piece's name, size (bounding box within about 5%) and pivot.** All 130 old pieces are already measured in `C:\Users\antho\CRPG-blender-out\old_sizes.md` (size, lowest point, centre offset, triangles; made by `_lib/measure_old.py`, the z offset's sign may be flipped relative to Unity, so check it against the old FBX for any piece whose centre is off-pivot). Measure each old FBX by importing it in Blender and printing its bounds and pivot offset (remember FBX is Y-up in Unity; report sizes as x wide, y tall, z deep).

## Every model
- UVs; BaseColor, Normal and Mask maps (Y-1 packing: Mask R metal, G AO, B detail, A smoothness), Emission only for fire, lamps, ward-light and the Mark. LOD1 on anything over 2k triangles.
- Buildings: shared 2K tileable materials and trim sheets from `C:\Users\antho\CRPG-blender-out\materials\` where they exist. Props: 512–1K maps.
- **Render and check every model**: three-quarter view from about 50° down, front and side, with the 1.8 m figure block; save `previews\<model>.png`; look at the renders with the Read tool and fix what reads wrong (proportions, gaps, floating parts, flat or noisy shading, plastic shine, tiling, too many triangles). Two or three rounds per model; for big sets you may check in contact sheets (`_lib/contact.py`) and re-render only what you fix.

## Output per set
`C:\Users\antho\CRPG-blender-out\<set>\`: FBX files (1 unit = 1 m, Y-up, clean names), GLB too if cheap, maps, the build scripts, `previews\<model>.png`, and `NOTES.md` (each piece: what it replaces, old and new size, triangles LOD0/LOD1, maps, anything off).

## SUMMARY.md
Update `C:\Users\antho\CRPG-blender-out\SUMMARY.md` as you go, so any stopping point is usable: your row in the Status table (done / partial with what's left), defaults you chose, and anything still off. Edit only your own rows and add your own bullets; don't rewrite other sets' entries.

## Your final reply
Short: what you built, piece count, triangles, where the previews are, what's still off, and any default the owner might want to change.
