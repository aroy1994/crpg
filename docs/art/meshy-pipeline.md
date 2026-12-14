# Meshy character pipeline

How a Meshy character becomes a rigged, animated Humanoid in Unity. Rook (slug `matthias-rook`) is the first.
Written 2026-12-13 (overnight run); Rook made 2026-12-14.

**Status for Rook: done.** Generated through the API from his reference pictures (route B below), rigged, cleaned up
in Blender, and built in Unity: `Assets/_Project/Art/Generated/Characters/matthias-rook/` holds the FBX (3 LODs:
20k, 10k, 5k triangles), his 2K painted texture, the material, the prefab and the controller; the Art_RookTest scene
shows him next to his old Polytope stand-in, and `docs/screenshots/rook-1..4.png` are of him. **Credits used: 35**
(balance 1,595 -> 1,560 on 2026-12-14). The web-app model ("The Grey Sentinel") was not used: the API can't reach
it.

## What the owner does first (once per character)

- **New character (route B):** have the art bot make the Meshy reference set (front, side, back, 3/4; A-pose, empty
  hands, plain light background), then ask Claude to run the steps below.
- **A model already made in the web app (route A):** on meshy.ai, **Download > GLB** (textured), save it as
  `Tools/Meshy/_incoming/<slug>.glb` on the laptop, then ask Claude. Over 75 MB, decimate it in Blender to about 300k
  faces first.

Run Unity from the Terminal panel with Unity Hub open (a batch run from Claude's own shell gets "No valid Unity
Editor license found").

## The steps

All four run from the repo root. Times are for one character on the laptop.

### 1. Meshy API

There are two routes. **Route B (pictures) is the default for new characters**; route A is for models already made
in the web app.

#### Route B: from reference pictures (35 credits, about 2 minutes): how Rook was made

Put the reference set (front, side, back; the same set the art bot makes for Meshy, 2048 px PNG) in
`Tools/Meshy/npc/<slug>/refs/`, then:

```powershell
powershell -ExecutionPolicy Bypass -File Tools/MeshyPipeline/MeshyCharacter.ps1 -Slug matthias-rook -Images refs/matthias-rook-front.png,refs/matthias-rook-side.png,refs/matthias-rook-back.png -DryRun
powershell -ExecutionPolicy Bypass -File Tools/MeshyPipeline/MeshyCharacter.ps1 -Slug matthias-rook -Images refs/matthias-rook-front.png,refs/matthias-rook-side.png,refs/matthias-rook-back.png
```

| Call (API v2) | What it sends | Credits |
|---|---|---|
| `POST /openapi/v2/multi-image-to-3d` | the pictures as data URIs (front first), `ai_model: latest`, `should_remesh: true`, `topology: triangle`, `target_polycount: 20000`, `pose_mode: t-pose`, `texture_model: meshy-n1` (2K base color painted from the pictures) | 30 |
| `POST /openapi/v2/rigging` | that task's ID, as in route A | 5 |

Results go to `Tools/Meshy/npc/<slug>/` as `01-generate.glb` (plus a thumbnail) and the same `03-rigged.*` files as
route A, so the Blender step is identical. Rook's run, 2026-12-14: 84 s to generate (exactly 20,000 triangles),
21 s to rig, 35 credits. The 3/4 picture isn't sent: Meshy's multi-image takes a front view, then side, back, top or
bottom views. `-Pose a-pose` is available; T-pose is what Meshy recommends for rigging.

Meshy's rigged GLB also holds a stray 2 m icosphere (80 triangles, no skin, no material); the Blender script removes
unskinned meshes when a skinned one exists. Meshy's mesh also arrives split along its texture seams, so the debris
check treats vertices at the same spot as joined (before that fix it deleted 654 vertices of real cloth).

#### Route A: a GLB downloaded from the web app: Remesh, Resize, Rigging (about 11 credits)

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

### 2. Blender: checks, LODs, previews, FBX (about 10 seconds)

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python Tools/Blender/build_meshy_character.py -- Tools/Meshy/npc/matthias-rook/03-rigged.glb matthias-rook --blend Tools/Blender/Sources/matthias-rook.blend
```

`Tools/Blender/build_meshy_character.py` (committed) does, in order, printing a `CHECK` line for each:
drops cameras, lights and every animation; puts the skeleton in its rest pose; joins all meshes into one; applies
rotation and scale (1 unit = 1 m); turns the character to face -Y (Unity +Z), found from the hand bones; scales it to
exactly 1.8 m and puts the lowest point at z = 0 with the feet centred on the origin; cleans bone names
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

### 3. Unity: import, avatar, material, prefab, controller, test scene (about 3 minutes)

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" -batchmode -projectPath C:\Users\antho\CRPG -executeMethod Crpg.Editor.RookTestSceneBuilder.BuildFromCommandLine -slug matthias-rook -review Tools/Meshy/npc/matthias-rook/review -logFile Tools/Meshy/npc/matthias-rook/unity.log
```

(Or in the editor: **CRPG > Art > Meshy > Build Rook Test Scene**.) Close the editor first: batch mode can't open a
project that is already open. Then search the log for `MESHY`, `MIXAMO` and `CLIP` lines.

- **Import** (`Code/Editor/MeshyCharacterImporter.cs`, first import only): Humanoid, avatar created from this model,
  no animation, no imported materials, axis conversion baked in, textures at most 2048 px (the normal map as a normal
  map, metal/roughness linear).
- **Avatar** (`MeshyCharacterBuilder.CheckAvatar`): logs whether the avatar is valid, how many bones are mapped and
  any missing ones. If Unity's automatic mapping fails, it maps by Mixamo bone names (with or without the
  `mixamorig:` prefix) and re-imports. On the dry run Unity's own mapping was already right: 52 bones, 30 of them
  fingers, nothing missing.
- **Material** `matthias-rook_Painted.mat`: our `Crpg/Art/MaskTint` shader with **Painted look** on and the new
  **Base texture only** option (`_BASE_ONLY`): the same soft light bands, shadow tint, rim and thin ink outline as the
  party, but colored straight from Meshy's base texture instead of Polytope's region masks. Outline 0.0025 (the
  Polytope portraits use 0.0035; thick lines scribble at game distance). The shader has no normal map, so Meshy's
  normal map is imported but unused.
- **Prefab** `matthias-rook.prefab`: the model with its LOD Group (Unity makes it from the `_LOD0..2` names), the
  Animator (controller, avatar, no root motion) and a capsule collider (1.8 m tall, 0.3 m radius, centre 0.9 m).
- **Controller** `matthias-rook.controller` (already built and committed; it doesn't need the model):

| State | Clip | How it plays |
|---|---|---|
| Idle (default) | Kevin Iglesias HumanM@Idle01 | |
| Walk | Kevin Iglesias HumanM@Walk01_Forward | `Speed` > 0.1 (the figure's walker script also scales the clip's playback to the agent's speed) |
| Hit_Reaction_A / Hit_Reaction_B | Mixamo | triggers `Hit` / `HitHeavy`, back to Idle |
| Combat_Dodge, Attack_Stab, Shield_Block | Mixamo | triggers `Dodge`, `Stab`, `Block`, back to Idle |
| Attack_GreatSwordSlash_InPlace | made from the Mixamo slash | trigger `HeavySlash`, back to Idle |
| Death_Dying / Death_FallBack | Mixamo | triggers `Die` / `DieBack`; stays down |
| Kneel_Down → Kneel_Idle → Pray_Kneeling | Mixamo | bool `Kneel` (kneels, then holds), bool `Pray` from the kneel |
| Kneel_StandUp | Kneel_Down played backwards | clearing `Kneel` from the held kneel, then Idle |

  The two made clips come from `Code/Editor/MixamoClipVariants.cs`, which writes them as `.anim` files next to the
  Mixamo sources (git-ignored: they're Mixamo data) and remakes them when missing. The in-place slash keeps the
  swing but flattens the body's forward travel (Humanoid `RootT.x/z`), so its feet slide on the steps; it's still
  3.5 s long, long for one Strike. The original travelling slash stays out of the controller.

- **Test scene** `Assets/_Project/Scenes/Art_RookTest.unity` (not in the build list): Rook beside his Polytope
  stand-in (the "armored" kit in the Ashen Order's grey and red, as in Silverdell), both on Rook's controller, on a
  flagstone-colored floor. Two presets with the look test's Volume profiles and lights: **Dungeon** (two torches, the
  cold glow, the party fill light) and **Town at dusk** (the low orange sun). In Play mode `ClipCycler` plays every
  state in turn on both figures and switches preset after each round; **1** / **2** pick a preset, **Space** skips to
  the next clip.
- **Screenshots**: the batch run poses the figures and renders from the game camera (pitch 50°, yaw 45°, FOV 35,
  the rig's closest zoom of 8 m): `docs/screenshots/rook-1.png` idle (dungeon), `rook-2` walk (dusk), `rook-3` Hit A
  (dungeon), `rook-4` the end of Death_Dying (dusk). **They are only written to `docs/` when Rook's model is in the
  scene**; with only the stand-in they go to the review folder, so docs never shows the wrong character. `-review`
  also renders sheets of every state at 15, 50 and 95 % under both presets.

### 4. Check and commit

Look at the previews, the four screenshots and the review sheets; read the `CLIP` lines (below); then commit the
script output that Unity uses: the FBX, `Textures/`, the material, the prefab, the controller, the scene, the
preview JPG and the screenshots. `Tools/Meshy/` stays out of git.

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
importer pins the root, so those steps become slides. Rook's own numbers (2026-12-14) are close to these: the walk's feet match about 1.7 m/s, Attack_Stab bends his
wrist 85° and the in-place slash 105°, and Death_FallBack ends 1.07 m back. **His robe** is skinned to the legs by
Meshy's auto-rig; at game distance it reads cleanly in the kneels, the pray and both deaths (review sheets). A close
look in Play mode is still worth doing before cutscenes use him up close.

## Credits and time per character

| | Credits | Time |
|---|---|---|
| Meshy API, route B (Multi-Image to 3D 30 + Rigging 5) | **35** (charged for Rook) | about 2 min (Rook: 84 s + 21 s) |
| Meshy API, route A (Remesh 5 + Resize 1 + Rigging 5) | 11 (price list) | not yet run |
| Blender script | 0 | about 10 s |
| Unity batch build, screenshots and review sheets | 0 | about 3 min (most of it Unity starting) |
| Owner: reference pictures (route B) or one GLB download (route A) | 0 | a few minutes |

Ten more characters by route B would cost about **350 credits**, about 22 % of the balance on 2026-12-14 (1,560); by route A, about 110.

## Before doing the other 10

1. **Run Rook through first and read his previews and review sheets.** The pipeline is proven on a stand-in, not on
   a Meshy model: the facing check, the debris threshold and the outline width may need a tweak for Meshy's output.
2. **Batch downloads.** Every character needs a manual GLB download until Meshy's API can list web-made models. Ask
   for all 10 GLBs at once, named `<slug>.glb` in `Tools/Meshy/_incoming/`, and run the script in a loop.
3. **Decision (owner, 2026-12-13): new characters are made through the API**, from reference pictures (route B in
   step 1). Rook was the first, on 2026-12-14. The web-made Wave 1 characters can still use the download route.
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
| `Assets/_Project/Code/Editor/RookTestSceneBuilder.cs` | Art_RookTest, clip measurements, screenshots, review sheets |
| `Assets/_Project/Code/Unity/Art/ClipCycler.cs` | plays every state in turn in the test scene |
| `Assets/_Project/Art/Shaders/CrpgMaskTint.shader` | new `_BASE_ONLY` option (off by default: the Polytope materials don't change) |
| `Assets/_Project/Code/Editor/MixamoAnimationImporter.cs` | compiled and ran unchanged: all 15 clips are Humanoid with the README's names, lengths and loops |
| `Tools/Meshy/` (git-ignored) | downloads, API results, task logs, review renders |
