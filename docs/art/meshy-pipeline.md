# Meshy character pipeline

How a character made in the Meshy web app becomes a rigged, animated Humanoid in Unity. Rook ("The Grey Sentinel",
slug `matthias-rook`) is the first. Written 2026-12-13 (overnight run).

**Status for Rook: blocked at the first step.** The Meshy API can't reach models made in the web app, and there is
no downloaded GLB yet. Everything after that point is built and was tested end to end on a stand-in skinned
character (Mixamo's X Bot): the Meshy script, the Blender cleanup, the Unity import, the controller, the test scene
and the screenshots. Once the GLB is in place, the commands below should run without changes. **Credits used so far: 0**
(balance 2,510: 2,345 monthly and 165 permanent).

## What the owner does first (once per character)

1. On meshy.ai, open **The Grey Sentinel** and **Download > GLB** (textured; any face count; the API takes a data URI
   of at most 100 MB, so the GLB can be up to about 75 MB).
2. Save it as **`Tools/Meshy/_incoming/matthias-rook.glb`** (`C:\Users\antho\CRPG\Tools\Meshy\_incoming\`; the
   folder exists and is git-ignored).
3. Run the four commands below, or ask Claude to.

If the file is over 75 MB, decimate it in Blender to about 300k faces first and export GLB with its textures embedded.

## The steps

All four run from the repo root. Times are for one character on the laptop.

### 1. Meshy API: Remesh, Resize, Rigging (about 11 credits)

```powershell
powershell -ExecutionPolicy Bypass -File Tools/MeshyPipeline/MeshyCharacter.ps1 -Slug matthias-rook -DryRun
powershell -ExecutionPolicy Bypass -File Tools/MeshyPipeline/MeshyCharacter.ps1 -Slug matthias-rook
```

`-DryRun` checks the file (a real GLB, small enough), the key and the balance, and spends nothing. The real run:

| Call (API v2) | What it sends | Credits (price list) |
|---|---|---|
| `POST /openapi/v2/remesh` | `model_url` = the GLB as a `data:model/gltf-binary;base64,…` URI, `topology: triangle`, `target_polycount: 20000`, `target_formats: [glb]` | 5 |
| `POST /openapi/v2/resize` | the Remesh task's ID, `resize_height: 1.8`, `origin_at: bottom` (the feet) | 1 |
| `POST /openapi/v2/rigging` | the Resize task's ID, `animation_type: biped`, `height_meters: 1.8`, `skeleton_template: mixamo`, `include_fingers: true` | 5 |

It polls `GET /openapi/v2/tasks/{id}`, downloads every result to `Tools/Meshy/npc/matthias-rook/` (`01-remesh.glb`,
`02-resize.glb`, `03-rigged.glb`, `03-rigged.fbx`, Meshy's own walk and run), and writes `tasks.json`: task IDs, the
credits each call cost (`consumed_credits` and the balance before and after), and seconds per call. **Download
promptly:** Meshy deletes API results after 3 days. The key is read from `MESHY_API_KEY` (it is set at user scope on
the laptop) and is never printed or saved.

Why these settings: Remesh v2 no longer resizes (the v1 `resize_height`/`origin_at` parameters now return 400), so
Resize is its own 1-credit call. The `mixamo` skeleton gives bone names that Unity maps to Humanoid with no manual
work and that match our Mixamo clips' source rig. Rigging also needs the character to face +Z (glTF forward), in a
T- or A-pose: Rook's web model is in an A-pose.

### 2. Blender: checks, LODs, previews, FBX (about 10 seconds a character)

**Input (batch 9, AA-1).** The script takes either the API's rigged GLB or the **FBX that meshy.ai's website
downloads** (`Meshy_AI_<Name>_<date>_animate.fbx`), and `--height <metres>` (default 1.8). All 31 of batch 9's
characters are website FBX files in `Tools/Meshy/_incoming/`; one command builds them all (or `--only <slug> ...`):

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python Tools/Blender/build_meshy_batch.py
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python Tools/Blender/preview_meshy_lineup.py
```

`build_meshy_batch.py` holds the table (Meshy name, slug, height, extra options) and calls the script below once per
character with `--out-dir Tools/Meshy/_built/<slug>` (FBX, `Textures/`, `.blend`, `<slug>.json`) and
`--preview Tools/Blender/Previews/meshy-<slug>.png`. Nothing is written under `Assets/`: copy `_built/<slug>/` in for
the Unity step. `preview_meshy_lineup.py` re-imports every built FBX and renders them side by side at true height
(`Tools/Blender/Previews/meshy-lineup.png`).

What a website FBX holds, and what the script does about it:

- One mesh of 20,000 triangles, split along its UV seams; a `SmartRigArmature` turned 90° with a 2-frame rest
  action; scale 1 (metres, no 0.01 factor), feet at 0, facing -Y, already close to the height asked for on the site.
  The script still scales to `--height` and re-centres the feet.
- Bones are `mixamorig:<Name>`; the prefix is stripped. Normally 52 bones. **Leaf bones carry weights** (Head, toes,
  third finger joints), so they are kept on import; only unweighted `_end` bones are dropped.
- Some files carry extra helper bones (`Bone_NNN`: twist bones, braids, a quiver, coat panels; one file has unnamed
  finger chains). Fingers are given their Mixamo names; every other helper is folded into its nearest Mixamo parent,
  which looks the same under a Humanoid avatar and leaves one clean skeleton. The JSON lists any Mixamo bone a rig
  lacks.
- Four packed 2048 px textures, metallic and roughness apart: saved as `<slug>_BaseColor.png`, `_Normal.png`,
  `_Metallic.png`, `_Roughness.png`.
- Seams are welded before debris removal and Decimate, so the LODs don't crack along them.
- **`--skirt`** (long skirts, robes and coats): Meshy weights them to the legs, so a stride stretches the cloth into
  a web between the boots. The option finds the hem, cuts the boots loose below it (capped, with a plain shin up to
  the knee, since nothing is modelled inside a skirt), and hangs the cloth from the hips; it keeps
  `--skirt-follow` (0.7) of each leg's swing with a soft left/right falloff so the knees don't poke through. It
  renders `meshy-<slug>-skirt-before.png` and `-after.png` in a walking pose. `--skirt-hem` / `--skirt-top` override
  the heights it finds.

The single-character form (the API's GLB, as first written for Rook):

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python Tools/Blender/build_meshy_character.py -- Tools/Meshy/npc/matthias-rook/03-rigged.glb matthias-rook --blend Tools/Blender/Sources/matthias-rook.blend
```

`Tools/Blender/build_meshy_character.py` (committed) does, in order, printing a `CHECK` line for each:
drops cameras, lights and every animation; puts the skeleton in its rest pose; joins all meshes into one; applies
rotation and scale (1 unit = 1 m); turns the character to face -Y (Unity +Z), found from the hand bones; scales it to
exactly `--height` (1.8 m if not given) and puts the lowest point at z = 0 with the feet centred on the origin; cleans bone names
(`mixamorig:Hips` becomes `Hips`); drops vertex groups that match no bone, limits each vertex to 4 bones and
normalizes the weights, and reports unweighted vertices; deletes loose debris (islands under 8 vertices or 1 cm) and
reports every piece that's left; saves the textures as `Textures/<slug>_BaseColor.png` (and `_Normal`,
`_MetallicRoughness`, `_Emission` if present); makes **LOD1 (50 %)** and **LOD2 (25 %)** with Decimate; renders
`preview.py`'s three views (game camera, front, side, the 1.8 m block, placed behind so it doesn't hide an
A-pose); and exports `Assets/_Project/Art/Generated/Characters/matthias-rook/matthias-rook.fbx` (armature plus
`MatthiasRook_LOD0..2`, Y up, -Z forward, no animation, no leaf bones). A JSON report goes to
`Tools/Meshy/npc/matthias-rook/blender-report.json`. Look at `Tools/Blender/Previews/matthias-rook.png` before going on.

Dry run on X Bot (49k triangles, 2 meshes, 52 bones, a T-pose): joined to one mesh, facing already right, height
1.809 m scaled to 1.800 m, feet at 0, 52 bones renamed, weights normalized (0 unweighted vertices), LODs 49,112 /
24,556 / 12,278 triangles, FBX 2.7 MB. It reported 95 separate pieces, which is right for X Bot (its joints are
separate shells); a Meshy remesh should give one piece or a few.

#### The 31 of batch 9 (built 2026-12-14 from the website FBX files)

Source file is `Meshy_AI_<name>_20261214_animate.fbx`. Triangles are LOD0 / LOD1 / LOD2. All have one material and
52 Mixamo bones unless noted. "skirt" = built with `--skirt`.

| Slug | Source name | Height (m) | Triangles | Problems and notes |
|---|---|---|---|---|
| matthias-rook | The_Grey_Sentinel | 1.82 | 20,167 / 10,083 / 5,041 | skirt (coat); a small ragged gap in the red hem trim behind the rear leg mid-stride |
| wren-ashby | Crimson_Vanguard | 1.72 | 20,000 / 10,000 / 5,000 | reads about 30, the docs say about 40 |
| tobs-underhill | The_Cheerful_Tinker | 1.00 | 20,000 / 10,000 / 5,000 | |
| aurelian-vance | Blue_Cloak_Magistrate | 1.78 | 20,125 / 10,062 / 5,030 | skirt (long coat); 8 twist bones folded in |
| elinor-thorne | The_Emerald_Matriarch | 1.70 | 20,143 / 10,071 / 5,034 | skirt; the back hem frays a little behind the rear leg; gown reads near black, not Thorne green |
| captain-hale | Weathered_Sentinel | 1.75 | 20,000 / 10,000 / 5,000 | |
| osric-penn | The_Purple_Steward | 1.75 | 20,000 / 10,000 / 5,000 | purple and gold are Merriven's colours in the heraldry doc |
| garrick-vane | Ravencrest_Sentinel | 1.80 | 20,000 / 10,000 / 5,000 | |
| mags-vettel | The_Crimson_Sentinel | 1.72 | 20,000 / 10,000 / 5,000 | the head is a separate shell sunk into the collar (not floating) |
| father-tobin | The_Starbearer | 1.75 | 20,104 / 10,052 / 5,025 | skirt (robe); rest-pose arms uneven (hands 21° off square); seven-point star pendant to check against St. Wendel's sign |
| brunna-ironvein | Ironbraid_Matron | 1.30 | 20,000 / 10,000 / 5,000 | file was 1.35 m |
| elsa-reed | The_Herbalist_Matriarch | 1.60 | 20,065 / 10,031 / 5,015 | skirt; an old woman, while the town doc calls her an apprentice |
| hb-cutthroat | The_Weathered_Wanderer | 1.75 | 20,000 / 10,000 / 5,000 | 171 bones in the file: fingers renamed, 119 coat, hood and hair helpers folded in |
| blackwood-man-at-arms | Eagle_Guard | 1.78 | 20,000 / 10,000 / 5,000 | **34 bones**: only thumb and middle fingers (the rest of the hand follows the hand bone) |
| hb-archer | Weathered_Wayfarer | 1.72 | 20,000 / 10,000 / 5,000 | **51 bones, no Spine1**; quiver modelled on the back; 10 helpers folded in |
| town-guard | Ironclad_Sentinel | 1.75 | 20,845 / 10,421 / 5,211 | |
| dwarf-smith | The_Blacksmith | 1.30 | 20,000 / 10,000 / 5,000 | human-like proportions for a dwarf |
| dwarf-miner | Elder_in_Rust_Armor | 1.28 | 20,847 / 10,423 / 5,211 | beardless, human proportions: reads as a small human |
| town-miner | The_Weathered_Squire | 1.75 | 20,000 / 10,000 / 5,000 | |
| elf-scribe | Silverleaf_Envoy | 1.88 | 20,000 / 10,000 / 5,000 | rest pose twisted (left arm forward, right back, 33°): enforce the T-pose in the avatar; the knee-length coat stretches a little in a stride (not fixed) |
| halfling-cook | The_Cheerful_Baker | 1.00 | 20,116 / 10,058 / 5,028 | skirt; 14 helpers folded in |
| innkeeper | The_Jovial_Innkeeper | 1.05 | 20,000 / 10,000 / 5,000 | adult human proportions at halfling height: reads as a tiny man |
| laborer | Village_Seamstress | 1.68 | 20,131 / 10,065 / 5,032 | skirt; 24 helpers folded in |
| elder | The_Humble_Elder | 1.66 | 20,000 / 10,000 / 5,000 | |
| carter | The_Green_Vest_Woodsman | 1.80 | 20,000 / 10,000 / 5,000 | 27 helpers folded in |
| weaver | Frontier_Matriarch | 1.62 | 20,134 / 10,066 / 5,033 | skirt |
| stable-hand | The_Green_Tunic_Traveler | 1.80 | 20,000 / 10,000 / 5,000 | |
| courier | Curly_Haired_Adventurer | 1.68 | 19,990 / 9,994 / 4,996 | |
| farmhand | The_Weathered_Farmhand | 1.75 | 20,000 / 10,000 / 5,000 | |
| market-trader | Medieval_Market_Woman | 1.65 | 20,125 / 10,061 / 5,030 | skirt |
| howe-guard | Mossbound_Knight | 2.50 | 20,000 / 10,000 / 5,000 | **46 bones, no pinky fingers** |

### 3. Unity: import, build, place (AA-1: every character, from one table)

Since AA-1 the Unity stage is two commands that work through every character in the cast table
(`Assets/_Project/Art/Generated/Characters/meshy-characters.json`), then a rebuild of the story scenes. Close the
editor first: batch mode can't open a project that is already open. Search the logs for `MESHY`.

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe"
& $unity -batchmode -projectPath C:\Users\antho\CRPG -executeMethod Crpg.Editor.MeshyCharacterPipeline.ImportBuiltFromCommandLine -logFile Logs/meshy-import.log
& $unity -batchmode -projectPath C:\Users\antho\CRPG -executeMethod Crpg.Editor.MeshyCharacterPipeline.BuildAllFromCommandLine -logFile Logs/meshy-build.log
```

(Or in the editor: **CRPG > Art > Meshy > Import Built Characters**, then **Build All Characters**, then
**CRPG > Build Greybox (Silverdell and the Mine)**.)

- **Import built characters** (`Code/Editor/MeshyCharacterPipeline.cs`): copies `<slug>.fbx` and
  `Textures/<slug>_BaseColor.png` from the Blender stage's `Tools/Meshy/_built/<slug>/` into
  `Assets/_Project/Art/Generated/Characters/<slug>/` (the howe-guard into `Art/Generated/Future/Skarn/howe-guard/`;
  the web-made Rook into `Characters/matthias-rook-web/`, never over the API-built `Characters/matthias-rook/` unless
  `-overwriteRook` is given). Unchanged files are skipped; characters not built yet are listed and skipped.
  `-allTextures` also copies the normal, metallic and roughness maps (unused by our shader).
- **Import settings** (`Code/Editor/MeshyCharacterImporter.cs`, first import only, for both folders): Humanoid, avatar
  created from this model, no animation, no imported materials, axis conversion baked in, textures at most 2048 px
  (the normal map as a normal map, metallic and roughness linear).
- **Build all characters**, for each one with a model here:
  - **Avatar** (`MeshyCharacterBuilder.CheckAvatar`): logs whether it is valid and what is missing. If Unity's
    automatic mapping fails, it maps by Mixamo bone names (with or without the `mixamorig:` prefix) and re-imports.
  - **Material** `<slug>_Painted.mat`: our `Crpg/Art/MaskTint` shader with **Painted look** and **Base texture only**
    (`_BASE_ONLY`): the same light bands, shadow tint, rim and thin ink outline as the party, colored straight from
    Meshy's base texture. One more material per clothes tint (`<slug>_Tint_<name>.mat`, `_CLOTH_TINT`).
  - **Controller**: the shared `Humanoid.controller` of Z-6 (`HumanoidControllerBuilder`), its
    `Humanoid_Female.overrideController` for women, or an idle-only `<slug>_Idle.controller` (the howe-guard).
    Rook's own `matthias-rook.controller` from the first run is still there for the Rook test scene only.
  - **Prefab** `<slug>.prefab`: the model with its LOD Group (from the `_LOD0..2` names), the Animator (controller,
    avatar, no root motion), a capsule collider of the character's height, and three sockets for props: `Hand_R`,
    `Hand_L` (on the hands) and `Back` (on the upper spine), each turned to the character's own axes.
  - **Report**: height measured against the table, triangles, LODs, avatar and controller, per character, at the end
    of `meshy-characters.md`.
  - **Portraits** are rendered again from the Meshy models (`PortraitRenderer`), unless `-noPortraits`.
- **Place**: the scene builder (`GreyboxBuilder.Meshy.cs`) puts the models on named people, foes, miners, town extras
  and the companions in the party, and falls back to the old figure wherever a model isn't built. Who gets what, the
  tints, the props and the fallbacks: `meshy-characters.md`.
- **Rook's test scene** (`RookTestSceneBuilder`, **CRPG > Art > Meshy > Build Rook Test Scene**) still works as
  before for looking at one character beside its Polytope stand-in and for the clip review sheets.

### 4. Check and commit

Run the edit-mode tests (`MeshyCharacterTests`) and the AA-1 screenshots, look at the build report and the check
shots in `Logs/aa1/`, then commit what Unity made **except the FBX and PNG files** (D29: they stay on the laptop,
see `.gitignore`): the `.meta` files, materials, prefabs, controllers, the cast table, the rebuilt scenes and the
screenshots. `Tools/Meshy/` stays out of git.

## Can the API reach web-made models?

**No.** Checked 2026-12-13 with the account's key: `GET /openapi/v2/tasks` returns **0 tasks** for every type
(text-to-3d, image-to-3d, multi-image-to-3d, remesh, rig, retexture, and the unfiltered list), although the account
holds 11 web-made characters. Remesh, Resize and Rigging all say the `input_task_id` "must be one you created with the
API". So for web-made models the only route is to download the GLB and send it as `model_url` (a data URI, at most
100 MB). Meshy's Remote MCP server makes models that *appear* in the web app, but nothing in the docs says it can
read web-made ones, and it needs an interactive sign-in, so it wasn't tried.

## Clips on a real figure: what to expect

Measured on Rook's Polytope stand-in (and, almost identically, on X Bot after our Blender export), 30 samples a
second. "Slide" is how far a foot moves sideways while it is planted (within 3 cm of its lowest point); "hips
drift" is how far the hips end from where they start, because the importer bakes all root motion into the pose.

| Clip | Slide L / R (m) | Hips drift (m) | Wrist max | Notes |
|---|---|---|---|---|
| Idle | 0.02 / 0.03 | 0 | 26° | fine |
| Walk | 0.56 / 0.56 | 0 | 25° | in place, so the feet slide by design; in the game the walker scripts move the figure and scale the clip to the agent's speed (`walkClipSpeed` 1.35 m/s), so they don't skate. The batch log prints the speed the feet match: about 1.9 m/s by its rough count (planted-foot distance over planted time), against the scripts' 1.35. Not precise enough to change code on: if walkers' feet visibly slip forward in play, raise `walkClipSpeed` toward 1.6-1.9. |
| Hit_Reaction_A | 0.10 / 0.36 | 0 | 22° | the right foot steps back and slides |
| Hit_Reaction_B | 0.06 / 0.26 | 0 | 35° | |
| Combat_Dodge | 0.13 / 0.06 | 0 | 60° | a sharp wrist at the peak |
| Attack_Stab | 0.37 / 0.18 | 0 | 72° | the lunge's front foot slides back with root motion locked; the wrist bends hard on the thrust |
| Shield_Block | 0.02 / 0.12 | 0.25 | 24° | rises out of a crouch |
| Kneel_Down | 0.08 / 0.16 | 0.02 | 39° | |
| Kneel_Idle, Pray_Kneeling | ≤ 0.02 | 0 | ≤ 33° | fine |
| Death_Dying | 0.10 / 0.04 | 0.35 | 66° | ends 0.35 m to the side (README says so) |
| Death_FallBack | 0.04 / 0.17 | 1.04 | 52° | ends about 1 m behind |

The sliding comes from the clips, not the character: every hit, dodge and stab moves the feet a little, and the
importer pins the root, so those steps become slides. Rook's own numbers will be close to these. **Stretched cloth and
a clipping coat can only be judged on Rook himself**: his long coat will be skinned to the legs by Meshy's auto-rig,
so expect it to fold through the legs in Kneel_Down, Kneel_Idle, Pray_Kneeling and both deaths. Check those first.

## Credits and time per character

| | Credits | Time |
|---|---|---|
| Meshy API (Remesh 5 + Resize 1 + Rigging 5) | **11** (from the price list; not yet charged) | unknown until the first run; the script logs it |
| Blender script | 0 | about 10 s |
| Unity batch build, screenshots and review sheets | 0 | about 3 min (most of it Unity starting) |
| Owner: download one GLB from meshy.ai | 0 | a few minutes |

The ten other Wave 1 characters would cost about **110 credits** in all, 4 % of the current balance.

## Before doing the other 10

1. **Run Rook through first and read his previews and review sheets.** The pipeline is proven on a stand-in, not on
   a Meshy model: the facing check, the debris threshold and the outline width may need a tweak for Meshy's output.
2. **Batch downloads.** Every character needs a manual GLB download until Meshy's API can list web-made models. Ask
   for all 10 GLBs at once, named `<slug>.glb` in `Tools/Meshy/_incoming/`, and run the script in a loop.
3. **Decision (owner, 2026-12-13): new characters are made through the API** (Image to 3D with `meshy-t2.5`, `target_polycount`, a T-pose,
   `texture_model: meshy-n1`, as Meshy's docs recommend for rigged game characters): then Remesh isn't needed and
   no download is. The 11 Wave 1 characters already made in the web app still go through the download route above.
   The script for API-made characters (Image to 3D, then Rigging on the task ID) is still to write: do it with the
   first new character.
4. **Pick a slug per character** (Rook's is `matthias-rook`) and put the list in this doc.
5. Done since the first run: the stand-up and the in-place great sword slash, made from the clips we have (above).
   An earlier version of this doc said the walk would skate at game speed; that was a measuring mistake (distance
   divided by the whole clip instead of the time the foot is planted). The game already scales the walk.
6. If Meshy's coats clip badly, the fix is in Blender (weight the coat's lower panels to the hips instead of the
   thighs): add that as an option to `build_meshy_character.py` rather than doing it by hand.

## Files

| File | What |
|---|---|
| `Tools/MeshyPipeline/MeshyCharacter.ps1` | the API steps |
| `Tools/Blender/build_meshy_character.py` | Blender cleanup, LODs, previews, FBX |
| `Tools/Blender/preview.py` | gained an optional `block_offset` (default unchanged) |
| `Assets/_Project/Code/Editor/MeshyCharacterImporter.cs` | first-import settings |
| `Assets/_Project/Code/Editor/MeshyCharacterBuilder.cs` | Mixamo check, controller, avatar check and fix, material, prefab |
| `Assets/_Project/Code/Editor/MeshyCharacterPipeline.cs` | AA-1: import and build for every character in the cast table, tint materials, the build report |
| `Assets/_Project/Code/Editor/MeshyCast.cs`, `Art/Generated/Characters/meshy-characters.json` | AA-1: the cast table (who wears which model and tint) |
| `Assets/_Project/Code/Editor/MeshyHandProps.cs` | AA-1: which prop model stands for a weapon or shield, and in which socket |
| `Assets/_Project/Code/Editor/GreyboxBuilder.Meshy.cs` | AA-1: the models in the story scenes, with fallbacks |
| `Assets/_Project/Code/Editor/RookTestSceneBuilder.cs` | Art_RookTest, clip measurements, screenshots, review sheets |
| `Assets/_Project/Code/Unity/Art/ClipCycler.cs` | plays every state in turn in the test scene |
| `Assets/_Project/Art/Shaders/CrpgMaskTint.shader` | new `_BASE_ONLY` option (off by default: the Polytope materials don't change) |
| `Assets/_Project/Code/Editor/MixamoAnimationImporter.cs` | compiled and ran unchanged: all 15 clips are Humanoid with the README's names, lengths and loops |
| `Tools/Meshy/` (git-ignored) | downloads, API results, task logs, review renders |
