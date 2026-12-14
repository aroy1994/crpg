"""Cleanup, LODs, previews and FBX export for a rigged Meshy character (docs/art/meshy-pipeline.md, step 3).

    blender --background --factory-startup --python Tools/Blender/build_meshy_character.py -- \
        <rigged .glb or .fbx> <slug> [--height 1.8] [--out-dir <folder>] [--preview <png>] [--preview-jpg <jpg>] \
        [--blend <file.blend>] [--report <file.json>] [--lod-ratios 0.5 0.25]

Defaults: --out-dir Assets/_Project/Art/Generated/Characters/<slug>, --preview Tools/Blender/Previews/<slug>.png,
--preview-jpg Tools/Blender/Previews/<slug>.jpg (the copy to commit), --report Tools/Meshy/npc/<slug>/blender-report.json.

What it does, in order (each step prints a "CHECK" line; the same facts go into the JSON report):
  1. Imports the file, throws away cameras, lights and every animation, and puts the armature in its rest pose.
  2. Joins all meshes into one (exactly one armature allowed).
  3. Applies rotation and scale, so 1 Blender unit = 1 m and the objects carry no transform.
  4. Turns the character to face -Y (Unity +Z after export), found from the left and right hand bones.
  5. Scales it to --height (rest-pose height, top of the head or hat), then moves the lowest point to z = 0 and the
     feet's middle to x = y = 0, so the origin is at the feet.
  6. Cleans bone names ("mixamorig:Hips" -> "Hips"; no ':', '.', or spaces), drops vertex groups that match no bone,
     limits each vertex to 4 bones and normalizes the weights. Reports vertices with no weight.
  7. Deletes loose debris (islands under 8 vertices or under 1 cm across) and reports every island left.
  8. Makes LOD1 and LOD2 (Decimate, collapse) as extra meshes named <Name>_LOD1/_LOD2 on the same skeleton; Unity
     builds the LOD Group from the names.
  9. Saves the textures as PNGs into <out-dir>/Textures (<slug>_BaseColor.png, _Normal, _MetallicRoughness, _Emission).
 10. Renders preview.py's three views (game camera, front, side, 1.8 m block) of LOD0 with its textures.
 11. Exports one FBX (armature + LOD0..2, Y up, -Z forward, meters, no animation, no leaf bones).
It never animates anything: clips come from Mixamo and Kevin Iglesias, retargeted in Unity.
"""
import argparse
import json
import math
import os
import re
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import preview  # noqa: E402

REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
DEBRIS_VERTS = 8
DEBRIS_SIZE = 0.01
MAX_INFLUENCES = 4
report = {"checks": [], "warnings": []}


def check(message, **facts):
    print("CHECK", message)
    report["checks"].append(message)
    report.update(facts)


def warn(message):
    print("WARNING", message)
    report["warnings"].append(message)


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(prog="build_meshy_character.py")
    parser.add_argument("source")
    parser.add_argument("slug")
    parser.add_argument("--height", type=float, default=1.8)
    parser.add_argument("--out-dir")
    parser.add_argument("--preview")
    parser.add_argument("--preview-jpg")
    parser.add_argument("--blend")
    parser.add_argument("--report")
    parser.add_argument("--lod-ratios", type=float, nargs="*", default=[0.5, 0.25])
    args = parser.parse_args(argv)
    rel = lambda *p: os.path.join(REPO, *p)  # noqa: E731
    args.source = os.path.abspath(args.source)
    args.out_dir = os.path.abspath(args.out_dir or rel("Assets", "_Project", "Art", "Generated", "Characters", args.slug))
    args.preview = os.path.abspath(args.preview or rel("Tools", "Blender", "Previews", args.slug + ".png"))
    args.preview_jpg = os.path.abspath(args.preview_jpg or rel("Tools", "Blender", "Previews", args.slug + ".jpg"))
    args.report = os.path.abspath(args.report or rel("Tools", "Meshy", "npc", args.slug, "blender-report.json"))
    return args


def pascal(slug):
    return "".join(part.capitalize() for part in re.split(r"[-_ ]+", slug) if part)


def select_only(objects, active=None):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = active or (objects[0] if objects else None)


def triangles(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


# ---- 1. Import ----

def import_source(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ext = os.path.splitext(path)[1].lower()
    if ext in (".glb", ".gltf"):
        bpy.ops.import_scene.gltf(filepath=path)
    elif ext == ".fbx":
        bpy.ops.import_scene.fbx(filepath=path, ignore_leaf_bones=True, automatic_bone_orientation=False)
    else:
        raise SystemExit(f"Unsupported file type: {path}")

    for obj in list(bpy.data.objects):
        if obj.type in ("CAMERA", "LIGHT"):
            bpy.data.objects.remove(obj)
    for obj in bpy.data.objects:
        if obj.animation_data:
            obj.animation_data_clear()
        if obj.type == "MESH" and obj.data.shape_keys and obj.data.shape_keys.animation_data:
            obj.data.shape_keys.animation_data_clear()
    actions = len(bpy.data.actions)
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)

    armatures = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    if len(armatures) != 1:
        raise SystemExit(f"Expected exactly one armature, found {len(armatures)}: is the file rigged?")
    armature = armatures[0]
    for bone in armature.pose.bones:
        bone.location = (0, 0, 0)
        bone.rotation_quaternion = (1, 0, 0, 0)
        bone.rotation_euler = (0, 0, 0)
        bone.scale = (1, 1, 1)
    check(f"imported {os.path.basename(path)}: 1 armature, {len(armature.data.bones)} bones, "
          f"{sum(1 for o in bpy.data.objects if o.type == 'MESH')} meshes; removed {actions} animation(s)")
    return armature


# ---- 2. One mesh ----

def join_meshes(armature):
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    if not meshes:
        raise SystemExit("No mesh in the file.")
    # Meshy's rigged GLB carries a stray helper (an unskinned 80-triangle icosphere, no material). A mesh with no
    # skin at all is never part of the character when a skinned one exists, so drop it rather than join it.
    skinned = [o for o in meshes if o.vertex_groups and any(m.type == "ARMATURE" for m in o.modifiers)]
    if skinned:
        helpers = [o for o in meshes if o not in skinned and not o.vertex_groups]
        meshes = [o for o in meshes if o not in helpers]
        for mesh in helpers:
            check(f"removed unskinned helper mesh {mesh.name} ({triangles(mesh)} triangles)")
            bpy.data.objects.remove(mesh)
    # Meshes that the skeleton doesn't deform (a loose prop) would float after joining: warn so it gets checked.
    for mesh in meshes:
        if not any(m.type == "ARMATURE" for m in mesh.modifiers) and mesh.parent_type != "ARMATURE":
            warn(f"mesh {mesh.name} has no Armature modifier; it is joined but will only follow its vertex groups")
    if len(meshes) > 1:
        select_only(meshes, meshes[0])
        bpy.ops.object.join()
    body = bpy.context.view_layer.objects.active if len(meshes) > 1 else meshes[0]
    for empty in [o for o in bpy.data.objects if o.type == "EMPTY"]:
        for child in empty.children:
            matrix = child.matrix_world.copy()
            child.parent = None
            child.matrix_world = matrix
        bpy.data.objects.remove(empty)
    check(f"joined {len(meshes)} mesh(es) into one: {triangles(body)} triangles", source_meshes=len(meshes))
    return body


def ensure_armature_link(body, armature):
    mods = [m for m in body.modifiers if m.type == "ARMATURE"]
    for extra in mods[1:]:
        body.modifiers.remove(extra)
    mod = mods[0] if mods else body.modifiers.new("Armature", "ARMATURE")
    mod.object = armature
    mod.use_vertex_groups = True
    matrix = body.matrix_world.copy()
    body.parent = armature
    body.parent_type = "OBJECT"
    body.matrix_world = matrix


# ---- 3-5. Transforms ----

def apply_all(armature, body, location=True):
    """Applies the transforms of both objects without moving anything (unparent, apply, re-parent)."""
    matrix = body.matrix_world.copy()
    body.parent = None
    body.matrix_world = matrix
    for obj in (armature, body):
        select_only([obj])
        bpy.ops.object.transform_apply(location=location, rotation=True, scale=True)
    ensure_armature_link(body, armature)


def world_bounds(obj):
    points = [obj.matrix_world @ v.co for v in obj.data.vertices]
    lo = Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points)))
    hi = Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points)))
    return lo, hi, points


def find_bone(armature, side, part):
    """A bone by side ('left'/'right') and part ('hand', 'foot'), whatever the naming scheme."""
    tags = {"left": ("left", "_l", ".l", "l_"), "right": ("right", "_r", ".r", "r_")}[side]
    best = None
    for bone in armature.data.bones:
        name = bone.name.split(":")[-1].lower()
        if part not in name or any(w in name for w in ("thumb", "index", "middle", "ring", "pinky", "end", "toe")):
            continue
        if any(name.startswith(t) or name.endswith(t) or t in name.replace(part, "") for t in tags):
            if best is None or len(bone.name) < len(best.name):
                best = bone
    return best


def fix_facing(armature, body):
    left, right = find_bone(armature, "left", "hand"), find_bone(armature, "right", "hand")
    if not left or not right:
        left, right = find_bone(armature, "left", "foot"), find_bone(armature, "right", "foot")
    if not left or not right:
        warn("couldn't find left/right hand or foot bones: facing not checked")
        return
    to_left = armature.matrix_world @ left.head_local - armature.matrix_world @ right.head_local
    to_left.z = 0
    forward = to_left.cross(Vector((0, 0, 1)))
    angle = math.atan2(forward.x, -forward.y)  # 0 when forward is -Y
    turn = round(math.degrees(angle) / 90) * 90
    leftover = math.degrees(angle) - turn
    if turn % 360:
        armature.matrix_world = Matrix.Rotation(math.radians(-turn), 4, "Z") @ armature.matrix_world
        body.matrix_world = Matrix.Rotation(math.radians(-turn), 4, "Z") @ body.matrix_world
        apply_all(armature, body)
    check(f"facing: was {turn % 360} degrees off -Y (turned back), {leftover:.1f} degrees of yaw left untouched "
          f"(bones {left.name} / {right.name})", facing_turned_degrees=turn % 360)


def fix_scale_and_origin(armature, body, height):
    lo, hi, _ = world_bounds(body)
    before = hi.z - lo.z
    if before <= 0:
        raise SystemExit("Mesh has no height.")
    factor = height / before
    if abs(factor - 1) > 0.001:
        scale = Matrix.Scale(factor, 4)
        armature.matrix_world = scale @ armature.matrix_world
        body.matrix_world = scale @ body.matrix_world
        apply_all(armature, body)
    lo, hi, points = world_bounds(body)
    feet = [p for p in points if p.z < lo.z + 0.1 * (hi.z - lo.z)]
    feet_x = (min(p.x for p in feet) + max(p.x for p in feet)) / 2
    feet_y = (min(p.y for p in feet) + max(p.y for p in feet)) / 2
    shift = Matrix.Translation((-feet_x, -feet_y, -lo.z))
    armature.matrix_world = shift @ armature.matrix_world
    body.matrix_world = shift @ body.matrix_world
    apply_all(armature, body)
    lo, hi, _ = world_bounds(body)
    check(f"scale: height {before:.3f} -> {hi.z - lo.z:.3f} m (x{factor:.4f}); feet at origin "
          f"(lowest z {lo.z:.4f}); footprint {hi.x - lo.x:.2f} x {hi.y - lo.y:.2f} m",
          height_before_m=round(before, 4), height_m=round(hi.z - lo.z, 4), scale_factor=round(factor, 5),
          bounds_m=[round(hi.x - lo.x, 3), round(hi.y - lo.y, 3), round(hi.z - lo.z, 3)])


# ---- 6. Bones and weights ----

def clean_bone_names(armature, body):
    renamed = 0
    for bone in armature.data.bones:
        clean = re.sub(r"[.\s]+", "_", bone.name.split(":")[-1]).strip("_")
        if clean != bone.name:
            old = bone.name
            bone.name = clean
            group = body.vertex_groups.get(old)
            if group is not None and body.vertex_groups.get(clean) is None:
                group.name = clean
            renamed += 1
    names = [b.name for b in armature.data.bones]
    dupes = sorted({n for n in names if names.count(n) > 1})
    if dupes:
        warn(f"duplicate bone names after cleaning: {dupes}")
    check(f"bone names: {renamed} renamed, {len(names)} bones", bones=names)


def fix_weights(armature, body):
    bones = {b.name for b in armature.data.bones}
    stray = [g.name for g in body.vertex_groups if g.name not in bones]
    for name in stray:
        body.vertex_groups.remove(body.vertex_groups[name])
    select_only([body])
    bpy.ops.object.mode_set(mode="WEIGHT_PAINT")
    bpy.ops.object.vertex_group_clean(group_select_mode="ALL", limit=0.001)
    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=MAX_INFLUENCES)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    unweighted, worst = 0, 0.0
    for v in body.data.vertices:
        total = sum(g.weight for g in v.groups)
        if total < 1e-4:
            unweighted += 1
        else:
            worst = max(worst, abs(total - 1))
    if unweighted:
        warn(f"{unweighted} vertices have no bone weight (they won't move with the skeleton)")
    weighted_bones = sorted({body.vertex_groups[g.group].name for v in body.data.vertices for g in v.groups})
    check(f"weights: removed {len(stray)} stray groups, max {MAX_INFLUENCES} bones per vertex, normalized "
          f"(largest error {worst:.5f}), {unweighted} unweighted vertices, {len(weighted_bones)} bones carry weight",
          unweighted_vertices=unweighted, stray_vertex_groups=stray, weighted_bones=weighted_bones)


# ---- 7. Loose parts ----

def islands(mesh):
    # glTF splits vertices along UV seams, so a cloth panel arrives as many patches that touch but share no edge.
    # Vertices at the same spot (within 0.01 mm) count as joined, or every small texture patch looks like debris.
    parent = list(range(len(mesh.vertices)))

    def find(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    def union(a, b):
        ra, rb = find(a), find(b)
        if ra != rb:
            parent[ra] = rb

    for e in mesh.edges:
        union(e.vertices[0], e.vertices[1])
    first_at = {}
    for v in mesh.vertices:
        key = (round(v.co.x * 1e5), round(v.co.y * 1e5), round(v.co.z * 1e5))
        if key in first_at:
            union(v.index, first_at[key])
        else:
            first_at[key] = v.index
    groups = {}
    for i in range(len(parent)):
        groups.setdefault(find(i), []).append(i)
    return list(groups.values())


def remove_debris(body):
    parts = islands(body.data)
    debris = []
    for island in parts:
        cos = [body.data.vertices[i].co for i in island]
        size = max((max(c[k] for c in cos) - min(c[k] for c in cos)) for k in range(3))
        if len(island) < DEBRIS_VERTS or size < DEBRIS_SIZE:
            debris.extend(island)
    if debris:
        bm = bmesh.new()
        bm.from_mesh(body.data)
        bm.verts.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[bm.verts[i] for i in debris], context="VERTS")
        bm.to_mesh(body.data)
        bm.free()
    sizes = sorted((len(i) for i in islands(body.data)), reverse=True)
    if len(sizes) > 1:
        warn(f"{len(sizes)} separate pieces remain (vertex counts {sizes[:12]}{'...' if len(sizes) > 12 else ''}): "
             "check the previews for floating parts")
    check(f"loose parts: removed {len(debris)} debris vertices; {len(sizes)} piece(s) left",
          islands=sizes[:50], debris_vertices_removed=len(debris))


# ---- 8. LODs ----

def make_lods(armature, body, name, ratios):
    body.name = body.data.name = f"{name}_LOD0"
    lods = [body]
    for level, ratio in enumerate(ratios, start=1):
        copy = body.copy()
        copy.data = body.data.copy()
        copy.name = copy.data.name = f"{name}_LOD{level}"
        bpy.context.scene.collection.objects.link(copy)
        decimate = copy.modifiers.new("Decimate", "DECIMATE")
        decimate.decimate_type = "COLLAPSE"
        decimate.ratio = ratio
        decimate.use_collapse_triangulate = True
        select_only([copy])
        bpy.ops.object.modifier_move_to_index(modifier="Decimate", index=0)
        bpy.ops.object.modifier_apply(modifier="Decimate")
        bpy.ops.object.mode_set(mode="WEIGHT_PAINT")
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=MAX_INFLUENCES)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
        bpy.ops.object.mode_set(mode="OBJECT")
        lods.append(copy)
    counts = [triangles(o) for o in lods]
    check("LODs: " + ", ".join(f"{o.name} {c} tris" for o, c in zip(lods, counts)), lod_triangles=counts)
    return lods


# ---- 9. Textures ----

SOCKETS = {"Base Color": "BaseColor", "Normal": "Normal", "Metallic": "MetallicRoughness",
           "Roughness": "MetallicRoughness", "Emission Color": "Emission", "Emission": "Emission"}


def image_feeding(socket, depth=0):
    if depth > 4 or not socket.is_linked:
        return None
    node = socket.links[0].from_node
    if node.type == "TEX_IMAGE":
        return node.image
    for inp in node.inputs:
        found = image_feeding(inp, depth + 1)
        if found:
            return found
    return None


def save_textures(body, slug, out_dir):
    folder = os.path.join(out_dir, "Textures")
    os.makedirs(folder, exist_ok=True)
    saved = {}
    for slot in body.material_slots:
        material = slot.material
        if not material or not material.use_nodes:
            continue
        bsdf = next((n for n in material.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if not bsdf:
            continue
        for socket_name, role in SOCKETS.items():
            socket = bsdf.inputs.get(socket_name)
            image = image_feeding(socket) if socket else None
            if image is None or role in saved:
                continue
            suffix = "" if len(body.material_slots) == 1 else f"_{slot.slot_index}"
            path = os.path.join(folder, f"{slug}_{role}{suffix}.png")
            image.filepath_raw = path
            image.file_format = "PNG"
            image.save()
            saved[role] = {"file": os.path.relpath(path, REPO).replace("\\", "/"), "size": list(image.size)}
    if "BaseColor" not in saved:
        warn("no base color texture found on the material")
    listed = ", ".join("%s %dx%d" % (k, v["size"][0], v["size"][1]) for k, v in saved.items()) or "none"
    check(f"textures: {listed}; {len(body.material_slots)} material slot(s)",
          textures=saved, material_slots=len(body.material_slots))


# ---- 11. Export ----

def export_fbx(armature, lods, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    select_only([armature] + lods, armature)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"ARMATURE", "MESH"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z",
                             axis_up="Y", bake_space_transform=False, mesh_smooth_type="FACE",
                             add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
                             armature_nodetype="NULL", use_armature_deform_only=False, bake_anim=False,
                             path_mode="STRIP", embed_textures=False, use_mesh_modifiers=False)
    check(f"exported {os.path.relpath(path, REPO)} ({os.path.getsize(path) // 1024} KB)",
          fbx=os.path.relpath(path, REPO).replace("\\", "/"))


def main():
    args = parse_args()
    name = pascal(args.slug)
    report.update(source=args.source, slug=args.slug)
    armature = import_source(args.source)
    armature.name = armature.data.name = f"{name}_Armature"
    body = join_meshes(armature)
    ensure_armature_link(body, armature)
    apply_all(armature, body)
    check("transforms applied: armature and mesh carry no rotation or scale (1 unit = 1 m)")
    fix_facing(armature, body)
    fix_scale_and_origin(armature, body, args.height)
    clean_bone_names(armature, body)
    fix_weights(armature, body)
    remove_debris(body)
    save_textures(body, args.slug, args.out_dir)
    lods = make_lods(armature, body, name, args.lod_ratios)

    for lod in lods[1:]:
        lod.hide_render = True
    armature.hide_render = True
    lo, hi, _ = world_bounds(lods[0])
    preview.render([lods[0]], args.preview, color_type="TEXTURE", jpg_path=args.preview_jpg,
                   block_offset=(hi.x + 0.6, hi.y + 0.6))
    for lod in lods[1:]:
        lod.hide_render = False
    armature.hide_render = False

    export_fbx(armature, lods, os.path.join(args.out_dir, f"{args.slug}.fbx"))
    if args.blend:
        os.makedirs(os.path.dirname(os.path.abspath(args.blend)), exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.blend), compress=True)
    os.makedirs(os.path.dirname(args.report), exist_ok=True)
    with open(args.report, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    print("REPORT", args.report)
    print("WARNINGS", len(report["warnings"]))


if __name__ == "__main__":
    main()
