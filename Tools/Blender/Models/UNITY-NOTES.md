# Unity notes for hand-built Blender models

Every model in `Tools/Blender/Models/<item>/` follows these settings so it drops into the Unity project without fixes.

Sources:
- CLAUDE.md ("Art tools (Blender)").
- `docs/art/prop-kit.md` and `Tools/Blender/kitlib.py` (the T-2 script kit).
- `Assets/_Project/Code/Editor/BotKitImporter.cs` and `docs/art/bot-kits.md` (the W-1 import of the bot kits).
- The shaders in `Assets/_Project/Art/Shaders/`.
- `ProjectSettings/` (read only, not changed).

Written 2026-12-13.

## Project facts

| Setting | Value | Where it comes from |
|---|---|---|
| Unity | 6000.6.12f1 | `ProjectSettings/ProjectVersion.txt` |
| Render pipeline | URP 17.6.0 | `Packages/manifest.json` |
| Colour space | Linear | `ProjectSettings.asset` (`m_ActiveColorSpace: 1`) |
| Scale | 1 Unity unit = 1 m (= 5 ft in rules) | CLAUDE.md |
| Game camera | Isometric, pitch 50°, yaw 45°, fixed angle, zoom 8 (closest) to 20 (default) | `docs/art-look-test.md` |
| Blender | 5.3.1, run in the background from scripts | CLAUDE.md |

## Grid and module size

There's no single project-wide module size. The kits so far use these:

| Kit | Grid |
|---|---|
| Ravenhold wall kit (`Tools/Blender/Imported/ravenhold-wall-kit/NOTES.md`) | 4.0 m base grid. Straight wall 8 m, short modules 4 m, wall 2 m thick, walkway at 4.5 m. Merlon rhythm 4/3 m, so every module ends on a half gap. |
| Mine | Tunnel 3 m wide × 2.8 m tall. Rock wall chunks stand in a 2 m grid. |
| T-2 buildings and props | Free placement, with no snapping. |

**Rule for these models:** modular kit pieces snap to a **4 m module, split into 2 m and 1 m**. Heights also step in 1 m. Each piece's NOTES.md can override this, and the README records any piece that differs.

## Axes, facing and pivot

- **Blender:** Z up. The front of a piece faces **-Y**.
- **Unity:** the FBX arrives Y up, and the front faces **+Z** (CLAUDE.md, prop-kit.md).
  - A building's door and a wall's outer face both point down the Unity +Z axis.
  - The Ravenhold wall kit puts its outer face on −Y in Blender, which is the same rule.
- **Pivot by type:**
  - **Props and kit pieces:** the middle of the footprint, on the ground (Z = 0).
  - **Weapons:** the grip point, with the blade or head along +Z in Blender (that becomes +Y up in Unity).
  - **Wall-mounted items:** the back centre, at the mounting height.
  - **Any item's NOTES.md overrides this.**
- Apply all transforms before export (rotation 0, scale 1).
  - The object sits at the world origin with no parent.

## Export settings

**FBX** (matches `kitlib.export`):

```python
bpy.ops.export_scene.fbx(
    filepath=path, use_selection=True, object_types={"MESH"},
    apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
    axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    mesh_smooth_type="FACE", use_tspace=True, add_leaf_bones=False,
    bake_anim=False, path_mode="COPY", embed_textures=False)
```

- `mesh_smooth_type="FACE"` with custom split normals keeps hard edges where they're marked.
- `use_tspace=True` writes the MikkTSpace tangents the normal map was baked against.

**GLB** (glTF 2.0 binary): `export_yup=True`, `export_apply=True`, tangents on, no animation.
- Textures stay as separate files, not embedded.
- The GLB is a review and backup copy. Unity uses the FBX. Its textures are embedded (the ORM set), so the files are large.

**Unity Model Importer** (for when the owner imports a model; nothing is imported in this session):

| Setting | Value |
|---|---|
| Scale Factor | 1 |
| Convert Units | on |
| Bake Axis Conversion | off (the FBX already carries Y-up) |
| Import BlendShapes, Cameras, Lights | off |
| Animation Type | None |
| Normals | Import |
| Tangents | Calculate Mikktspace (matches Blender's bake) |
| Material Creation Mode | None (materials are made by hand) |
| Generate Colliders | off |

## LODs

| Mesh | Name |
|---|---|
| Full mesh | `SM_<item>_LOD0` |
| First reduction | `SM_<item>_LOD1` |
| Second reduction (only if LOD0 is over 5k triangles) | `SM_<item>_LOD2` |

- With these `_LODn` suffixes, Unity builds the LOD Group on import.
- **LOD1** is about 50 % of the LOD0 triangles.
- **LOD2** is about 20–25 % of the LOD0 triangles.
- **Transition targets** (game camera, 1080p): LOD0 to 50 %, LOD1 to 20 %, cull at 2 % screen height.
  - The isometric camera stays fairly close, so LOD0 carries most of the game.
- All LODs share one material and one UV layout, so the same textures work on every LOD.

## Materials and shaders (URP)

There are two world shaders in the project:

1. **`Crpg/World/Painted`** (T-1). This is the stylized world shader every T-2 prop uses.
   - It takes `_BaseMap` × vertex colour, and gives soft two-tone light bands, a cool shadow tint and no specular highlight.
   - It has `_Fade` for the ordered-dither see-through that `WallFader` drives. Per prop-kit.md, anything 1.8 m or taller gets a `Fadeable`.
   - **It has no normal map or mask inputs.** Baked normals and ORM would be ignored on it.
2. **`Universal Render Pipeline/Lit`**. The W-1 bot kits use it as their "Baked" material (BotKitImporter makes a Lit "Baked" and a Painted "Painted" material for each source material).

These models are PBR with baked normals, so their main material is **URP Lit**:

| URP Lit setting | Value |
|---|---|
| Workflow | Metallic |
| Surface | Opaque |
| Base Map | `T_<item>_BaseColor` |
| Normal Map | `T_<item>_Normal`, scale 1 |
| Metallic Map | `T_<item>_Mask` (Smoothness Source = Metallic Alpha) |
| Occlusion Map | `T_<item>_Mask` (Lit reads occlusion from the **G** channel) |
| Emission | `T_<item>_Emission` only for warm glows (amber, gold, ember red, green), in HDR colour |

> **Open point for the owner:**
> - A URP Lit object won't dither-fade with `WallFader`, and it won't get the painted light bands. Tall pieces (walls, buildings) need one of these:
>   - (a) the Painted shader extended to take a normal map and mask, or
>   - (b) a Painted fallback material on the base colour only, the way W-1 does it.
> - Either way that's a Unity change, so it waits for the owner's OK. Nothing in Assets is touched here.

## Texture packing

| File | Contents | Colour space | Unity import |
|---|---|---|---|
| `T_<item>_BaseColor.png` | Albedo, with no baked lighting. A little AO and curvature wear is painted in at low strength for the hand-painted read. Alpha only for cut-out cloth and foliage. | sRGB | Default, sRGB on |
| `T_<item>_Normal.png` | Tangent-space normal, **OpenGL (Y+)**, which Blender and Unity both use | Linear | Normal Map |
| `T_<item>_Mask.png` | URP Lit mask, see the channel layout below | Linear | Default, sRGB **off** |
| `T_<item>_Emission.png` | Optional, warm glows only | sRGB | Default |

**Mask channel layout:**
- **R:** Metallic.
- **G:** Ambient occlusion.
- **B:** Curvature. Lit doesn't use this channel; it's kept for a future Painted-shader edge highlight.
- **A:** Smoothness, which is 1 − roughness.

**ORM copy:**
- `T_<item>_ORM.png` holds R AO, G roughness, B metallic: the glTF layout the GLB uses.
- It's made from the same bakes, so the GLB previews correctly.

**Working bakes:** `bake_AO`, `bake_Curvature` and the high-poly normal bake are kept in `textures/bake/`.

**Sizes:**

| Item | Size |
|---|---|
| Hero props, weapons, kit trim sheets | 2048 |
| Small clutter | 1024 |
| Max Size in Unity (both cases) | The same as the file |

- Padding: 16 px at 2K, 8 px at 1K.
- Texel density target is about **512 px/m** for kit pieces and props seen from the game camera, and up to 1024 px/m for weapons.
- **Trim sheets:** modular kit pieces share one 2K trim sheet per material family (for example stone courses, timber beams, iron straps).
  - Uniqueness comes from a second UV set (UV1) with a tiling-breaking grime and moss overlay baked into the vertex colour or a small unique mask.
  - URP Lit only reads UV0, so the overlay goes into vertex colour. If it's ever needed as a texture, it waits on the shader change above.

## Naming

**Folders and files:** kebab-case, from the concept sheet name.
- Example: `Tools/Blender/Models/ravenhold-wall-straight/`.
- That folder holds `ravenhold-wall-straight.blend`, `.fbx` and `.glb`.

**Inside the file:**

| Thing | Name |
|---|---|
| Low-poly meshes | `SM_<item_snake>_LOD0`, `_LOD1`, `_LOD2` |
| High poly | `HP_<item_snake>` (in a `_bake` collection, not exported) |
| Bake cage | `CAGE_<item_snake>` |
| Materials | `M_<item_snake>` (one per item, or `M_trim_<family>` for shared trim sheets) |
| Textures | `T_<item_snake>_<Map>` |

- BotKitImporter matches textures to materials with the `T_` / `M_` prefix stripped, so these names work with it if the owner reuses it.
- Names use ASCII letters, digits and underscores only, with no spaces and no `.001` suffixes.
- **Scope:** each README starts with the item's `Scope:` line (Ravenhold, Skarn, Elder, World). That's the line BotKitImporter reads to sort kits into regions.

## Colliders and gameplay

- **No colliders in the FBX.** Unity adds them when a piece goes into a scene (prop-kit.md rules: one bounds box, trunk only for poles, none for small table props).
- Each README lists a suggested collider shape.

## Where this departs from CLAUDE.md (by the owner's instruction for this session)

- CLAUDE.md says to export FBX into `Assets/_Project/Art/Generated/<Category>/` and keep the `.blend` in `Tools/Blender/Sources/` (Git LFS).
  - For this work the owner said: models stay in `Tools/Blender/Models/`, nothing goes into Assets, and no Git LFS.
  - The binaries are git-ignored (see `.gitignore`); only scripts and Markdown are committed.
- Previews go to `Tools/Blender/Models/<item>/renders/`, not `Tools/Blender/Previews/`. The required views are 3/4 from the game angle (about 50° down), front, and beside the 1.8 m figure.
