"""Cleanup, LODs, previews and FBX export for a rigged Meshy character (docs/art/meshy-pipeline.md, step 3).

    blender --background --factory-startup --python Tools/Blender/build_meshy_character.py -- \
        <rigged .glb or .fbx> <slug> [--height 1.8] [--out-dir <folder>] [--preview <png>] [--preview-jpg <jpg>] \
        [--blend <file.blend>] [--report <file.json>] [--lod-ratios 0.5 0.25] [--skirt] [--skirt-follow 0.7] \
        [--skirt-hem <m>] [--skirt-top <m>] [--pose-preview [<png>]] [--keep-extra-bones]

The source is either the API's rigged GLB or the FBX that meshy.ai's website gives ("..._animate.fbx": one mesh, a
"mixamorig:" skeleton, four packed textures). build_meshy_batch.py runs this for every character in batch 9's table.

Defaults: --out-dir Assets/_Project/Art/Generated/Characters/<slug>, --preview Tools/Blender/Previews/<slug>.png,
--preview-jpg Tools/Blender/Previews/<slug>.jpg (the copy to commit; "none" skips it), --report Tools/Meshy/npc/<slug>/blender-report.json.

What it does, in order (each step prints a "CHECK" line; the same facts go into the JSON report):
  1. Imports the file, throws away cameras, lights and every animation, and puts the armature in its rest pose.
  2. Joins all meshes into one (exactly one armature allowed).
  3. Applies rotation and scale, so 1 Blender unit = 1 m and the objects carry no transform.
  4. Turns the character to face -Y (Unity +Z after export), found from the left and right hand bones.
  5. Scales it to --height (rest-pose height, top of the head or hat), then moves the lowest point to z = 0 and the
     feet's middle to x = y = 0, so the origin is at the feet.
  6. Cleans bone names ("mixamorig:Hips" -> "Hips"; no ':', '.', or spaces). Leaf bones are kept on import (Meshy
     weights the head, toes and finger tips to them); only unweighted "_end" bones go. Unnamed finger chains get
     Mixamo names, and every other non-Mixamo bone (twist, braid, coat helpers) is folded into its nearest Mixamo
     parent, because Unity's Humanoid rig would never move it (--keep-extra-bones leaves them). Then drops vertex
     groups that match no bone, limits each vertex to 4 bones and normalizes the weights. Reports unweighted vertices
     and any Mixamo bone the skeleton lacks.
  7. Welds the UV-seam splits (so debris removal and Decimate see one surface), deletes loose debris (islands under
     8 vertices or under 1 cm across) and reports every island left.
  7b. With --skirt: a long skirt, robe or coat is taken off the leg bones. The hem is found (or given with
     --skirt-hem), the boots are cut loose below it, capped and given a plain shin up to the knee; the cloth hangs
     from the hips and keeps --skirt-follow of each leg's swing, split left/right with a soft falloff. Renders
     <preview>-skirt-before.png and -skirt-after.png in a walking pose. --pose-preview renders that pose without it.
  8. Makes LOD1 and LOD2 (Decimate, collapse) as extra meshes named <Name>_LOD1/_LOD2 on the same skeleton; Unity
     builds the LOD Group from the names.
  9. Saves the textures as PNGs into <out-dir>/Textures (<slug>_BaseColor.png, _Normal, _Emission, and
     _Metallic + _Roughness when the file keeps them apart, as the website FBX does, or _MetallicRoughness).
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
WELD_DISTANCE = 0.00002
STUMP = 0.0  # how far above the hem the cut may follow a leg up inside a skirt (more tears the hem on close coats)
MAX_INFLUENCES = 4
PREVIEW_TILE = 896
report = {"checks": [], "warnings": []}


def check(message, **facts):
    print("CHECK", message)
    report["checks"].append(message)
    report.update(facts)


def warn(message):
    print("WARNING", message)
    report["warnings"].append(message)


def parse_args(argv=None):
    if argv is None:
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
    parser.add_argument("--keep-extra-bones", action="store_true",
                        help="don't fold Meshy's helper bones (Bone_NNN) into their Mixamo parents")
    parser.add_argument("--pose-preview", nargs="?", const="",
                        help="also render the three views in a walking leg pose, as it will be exported (after any "
                             "skirt fix): to this PNG, or to <preview>-walk.png")
    parser.add_argument("--skirt", action="store_true",
                        help="long skirt or coat: make it follow the hips, with a soft share for the thighs; renders "
                             "<preview>-skirt-before.png and -skirt-after.png in a walking pose")
    parser.add_argument("--skirt-follow", type=float, default=0.7,
                        help="how much of the leg's movement the hem keeps (0 = hips only, 1 = as Meshy rigged it)")
    parser.add_argument("--skirt-hem", type=float, help="hem height in metres after scaling (default: found)")
    parser.add_argument("--skirt-top", type=float, help="where the skirt starts, metres (default: the Hips bone)")
    args = parser.parse_args(argv)
    rel = lambda *p: os.path.join(REPO, *p)  # noqa: E731
    args.source = os.path.abspath(args.source)
    args.out_dir = os.path.abspath(args.out_dir or rel("Assets", "_Project", "Art", "Generated", "Characters", args.slug))
    args.preview = os.path.abspath(args.preview or rel("Tools", "Blender", "Previews", args.slug + ".png"))
    if args.preview_jpg == "none":
        args.preview_jpg = None
    else:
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
        # Keep leaf bones: in Meshy's website FBX the Head, the toes and the last finger joints are leaves that carry
        # weight, and "ignore leaf bones" throws them away (39 bones instead of 52, and no Head for Unity's Humanoid).
        # Real end markers (Mixamo's "_End" bones) are dropped later, by drop_end_bones, once the weights are known.
        bpy.ops.import_scene.fbx(filepath=path, ignore_leaf_bones=False, automatic_bone_orientation=False)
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
    # Meshes that the skeleton doesn't deform (a loose prop) would float after joining: refuse instead of guessing.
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


def drop_end_bones(armature, body):
    """Removes end-marker bones: leaves named "..._end" / "...End" that move no vertex. Weighted leaves stay."""
    weighted = {body.vertex_groups[g.group].name for v in body.data.vertices for g in v.groups if g.weight > 0.001}
    select_only([armature])
    bpy.ops.object.mode_set(mode="EDIT")
    removed = []
    while True:
        ends = [b for b in armature.data.edit_bones
                if not b.children and b.name not in weighted and re.search(r"(_end|End|_END|Top)$", b.name)]
        if not ends:
            break
        for bone in ends:
            removed.append(bone.name)
            armature.data.edit_bones.remove(bone)
    bpy.ops.object.mode_set(mode="OBJECT")
    for name in removed:
        group = body.vertex_groups.get(name)
        if group is not None:
            body.vertex_groups.remove(group)
    check(f"end bones: removed {len(removed)} unweighted end marker(s); {len(armature.data.bones)} bones left",
          end_bones_removed=removed)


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

# The Mixamo names of the bones Unity's Humanoid avatar can't do without.
HUMANOID_REQUIRED = ["Hips", "Spine", "Head", "LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm",
                     "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot"]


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
    missing = [n for n in HUMANOID_REQUIRED if n not in names]
    if missing:
        warn(f"bones Unity's Humanoid needs are missing: {missing}")
    check(f"bone names: {renamed} renamed, {len(names)} bones")


def report_bones(armature):
    names = [b.name for b in armature.data.bones]
    absent = sorted(mixamo_names() - set(names))
    check(f"skeleton: {len(names)} bones" + (f"; no {', '.join(absent)}" if absent else ""),
          bones=names, bone_count=len(names), mixamo_bones_absent=absent)


def mixamo_names():
    names = {"Hips", "Spine", "Spine1", "Spine2", "Neck", "Head"}
    for side in ("Left", "Right"):
        names |= {side + part for part in ("Shoulder", "Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot", "ToeBase")}
        names |= {f"{side}Hand{finger}{joint}" for finger in FINGERS for joint in (1, 2, 3)}
    return names


FINGERS = ["Thumb", "Index", "Middle", "Ring", "Pinky"]


def name_fingers(armature):
    """Some Meshy rigs leave the fingers as Bone_141...: give them the Mixamo names, found from where they sit.
    Only when a hand has exactly five unnamed chains: the thumb starts nearest the wrist, the rest go by distance
    from the thumb (index first)."""
    renamed = 0
    for side in ("Left", "Right"):
        hand = armature.data.bones.get(side + "Hand")
        if hand is None or any(c.name.startswith(side + "Hand") for c in hand.children):
            continue
        chains = []
        for child in hand.children:
            chain = [child]
            while len(chain[-1].children) == 1:
                chain.append(chain[-1].children[0])
            if len(chain) >= 2 and not chain[-1].children:
                chains.append(chain)
        if len(chains) != 5:
            continue
        chains.sort(key=lambda c: (c[0].head_local - hand.head_local).length)
        thumb = chains[0]
        rest = sorted(chains[1:], key=lambda c: (c[0].head_local - thumb[0].head_local).length)
        for finger, chain in zip(FINGERS, [thumb] + rest):
            for joint, bone in enumerate(chain[:3], start=1):
                bone.name = f"{side}Hand{finger}{joint}"
                renamed += 1
    if renamed:
        check(f"fingers: named {renamed} unnamed finger bones after the Mixamo fingers", fingers_named=renamed)


def merge_extra_bones(armature, body):
    """Folds every bone that isn't a Mixamo humanoid bone into its nearest Mixamo parent and removes it.

    Meshy adds helper bones to some rigs (Bone_018 twist bones, bones between two spine or finger joints, hair,
    hood and coat chains: 8 to 149 of them). Unity's Humanoid clips only move the mapped bones, so a helper never
    moves against its parent: giving its weight to that parent changes nothing on screen, and leaves the same clean
    skeleton on every character (so the avatar maps by name, and fewer vertices hit the 4-bone limit)."""
    standard = mixamo_names()
    names = {b.name for b in armature.data.bones}
    if any(n not in names for n in HUMANOID_REQUIRED):
        check("extra bones: not a Mixamo skeleton, left as it is")
        return
    target = {}
    for bone in armature.data.bones:
        if bone.name in standard:
            continue
        parent = bone.parent
        while parent is not None and parent.name not in standard:
            parent = parent.parent
        if parent is not None:
            target[bone.name] = parent.name
    if not target:
        check("extra bones: none")
        return
    moved = 0
    for extra, parent in target.items():
        group = body.vertex_groups.get(extra)
        if group is None:
            continue
        keep = body.vertex_groups.get(parent) or body.vertex_groups.new(name=parent)
        index = group.index
        for v in body.data.vertices:
            for g in v.groups:
                if g.group == index and g.weight > 0:
                    keep.add([v.index], g.weight, "ADD")
                    moved += 1
        body.vertex_groups.remove(group)
    select_only([armature])
    bpy.ops.object.mode_set(mode="EDIT")
    edit_bones = armature.data.edit_bones
    for bone in edit_bones:
        if bone.name not in target and bone.parent is not None and bone.parent.name in target:
            bone.use_connect = False
            bone.parent = edit_bones[target[bone.parent.name]]
    for name in target:
        edit_bones.remove(edit_bones[name])
    bpy.ops.object.mode_set(mode="OBJECT")
    check(f"extra bones: folded {len(target)} helper bone(s) into their Mixamo parents ({moved} vertex weights moved); "
          f"{len(armature.data.bones)} bones left", extra_bones_merged=len(target))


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


# ---- 6b. Skirts and long coats ----

def smoothstep(lo, hi, x):
    if hi == lo:
        return 1.0 if x >= hi else 0.0
    t = min(1.0, max(0.0, (x - lo) / (hi - lo)))
    return t * t * (3 - 2 * t)


def pose_walk(armature, on):
    """A mid-stride leg pose for the check renders (left leg forward), or back to the rest pose."""
    for bone in armature.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    if not on:
        return
    # Degrees about the world X axis: negative swings the leg forward (-Y), positive back.
    for name, degrees in (("LeftUpLeg", -32), ("LeftLeg", 20), ("RightUpLeg", 24), ("RightLeg", 36)):
        bone = armature.pose.bones.get(name)
        if bone is None:
            continue
        world = armature.matrix_world @ bone.matrix
        pivot = world.to_translation()
        turn = Matrix.Translation(pivot) @ Matrix.Rotation(math.radians(degrees), 4, "X") @ Matrix.Translation(-pivot)
        bone.matrix = armature.matrix_world.inverted() @ turn @ world
        bpy.context.view_layer.update()


def reweight_skirt(armature, body, follow, hem=None, top=None):
    """Makes a long skirt or coat hang from the hips instead of stretching between the legs.

    Meshy's auto-rig skins the left half of a skirt to the left leg and the right half to the right leg, so a step
    pulls it apart like trousers. Here every vertex between the Hips bone and the hem gives its leg weight to Hips,
    except a share that grows from nothing at the hips to `follow` at the knee and below, so the cloth still swings with a
    stride and the shins stay covered. That share is split between the two thighs by a soft left-to-right blend (the
    middle of the front panel follows both, so it stays put), and below the knee part of it goes to the shin. The
    boots under the hem, and whatever is joined to them inside the skirt, keep Meshy's weights."""
    bones = armature.data.bones
    sides = ("Left", "Right")
    needed = ["Hips"] + [s + p for s in sides for p in ("UpLeg", "Leg", "Foot")]
    if any(bones.get(n) is None for n in needed):
        warn("skirt fix skipped: the skeleton has no Mixamo hips and legs")
        return
    groups = body.vertex_groups
    index_of = {g.name: g.index for g in groups}
    leg_names = [s + p for s in sides for p in ("UpLeg", "Leg", "Foot", "ToeBase") if s + p in index_of]
    leg_index = {index_of[n] for n in leg_names}
    verts = body.data.vertices
    weights = [{g.group: g.weight for g in v.groups} for v in verts]
    leg_weight = [sum(w for g, w in ws.items() if g in leg_index) for ws in weights]

    z_top = top if top is not None else bones["Hips"].head_local.z
    z_knee = bones["LeftLeg"].head_local.z
    z_ankle = bones["LeftFoot"].head_local.z
    separation = abs(bones["LeftUpLeg"].head_local.x - bones["RightUpLeg"].head_local.x)

    def axis_distance(co):
        """Distance in the ground plane from the nearer leg's bone line at this height."""
        best = 1e9
        for side in sides:
            for name in (side + "UpLeg", side + "Leg"):
                bone = bones[name]
                a, b = bone.head_local, bone.tail_local
                if abs(a.z - b.z) < 1e-6:
                    continue
                t = min(1.0, max(0.0, (a.z - co.z) / (a.z - b.z)))
                p = a.lerp(b, t)
                best = min(best, math.hypot(co.x - p.x, co.y - p.y))
        return best

    # Cloth, as opposed to a leg or a boot: between the legs, or further from a leg's bone than a boot's shaft is
    # wide. A shoe's toe and heel are that far out too, so anything low and close to a foot bone counts as the shoe.
    shaft = 0.45 * separation
    feet = []
    for side in sides:
        toe = bones.get(side + "ToeBase")
        feet.append((bones[side + "Foot"].head_local.to_2d(), (toe or bones[side + "Foot"]).tail_local.to_2d()))

    def is_shoe(co):
        if co.z > 1.2 * z_ankle:
            return False
        point = co.to_2d()
        for a, b in feet:
            along = b - a
            t = min(1.15, max(-0.6, (point - a).dot(along) / max(along.length_squared, 1e-9)))  # heel to toe tip
            if (point - (a + along * t)).length < 1.5 * shaft:
                return True
        return False

    def is_cloth(co):
        return not is_shoe(co) and (abs(co.x) < 0.1 * separation or axis_distance(co) > 1.6 * shaft)

    # The hem: going up from the feet, the first height with leg-skinned cloth.
    if hem is None:
        z = 0.02
        while z < z_top and hem is None:
            cloth = sum(1 for v, lw in zip(verts, leg_weight) if lw > 0.5 and abs(v.co.z - z) < 0.01 and is_cloth(v.co))
            if cloth >= 3:
                hem = z
            z += 0.01
        if hem is None or hem > z_top - 0.15:
            warn("skirt fix skipped: found no hem between the ankles and the hips")
            return

    # Legs and boots: everything under the hem, plus what is joined to it inside the skirt and no wider than a
    # boot's shaft (the leg's stump). They are cut loose from the skirt and capped, so a boot that steps out from
    # under the hem doesn't drag a sheet of cloth behind it.
    bm = bmesh.new()
    bm.from_mesh(body.data)
    face_tag = bm.faces.layers.int.new("crpg_leg")  # before any face is looked up: a new layer drops old references
    bm.verts.ensure_lookup_table()
    leg_verts = {v.index for v in bm.verts if v.co.z < hem - 0.015 and not is_cloth(v.co)}
    stack = [bm.verts[i] for i in leg_verts]
    while stack:
        v = stack.pop()
        for edge in v.link_edges:
            other = edge.other_vert(v)
            if other.index not in leg_verts and other.co.z < hem + STUMP and axis_distance(other.co) < shaft:
                leg_verts.add(other.index)
                stack.append(other)
    leg_faces = [f for f in bm.faces if all(v.index in leg_verts for v in f.verts)]
    for face in leg_faces:
        face[face_tag] = 1
    bmesh.ops.split(bm, geom=leg_faces)
    rim = [e for e in bm.edges if e.is_boundary and e.link_faces[0][face_tag] == 1]
    # A plain shin from the cut up to the knee, so a foot that swings out from under the hem has a leg on it
    # (Meshy models nothing inside a skirt). It takes the boot rim's color and moves with the shin bone.
    ring_tag = bm.verts.layers.int.new("crpg_ring")
    rim = [e for e in bm.edges if e.is_boundary and e.link_faces[0][face_tag] == 1]
    rim_top = max((v.co.z for e in rim for v in e.verts), default=0.0)
    if rim and rim_top < z_knee - 0.05:
        # Only each leg's main cut becomes a shin: a ragged cut leaves small extra loops (bits of lining), and
        # pulling those up to the knee as well makes thin streaks.
        loops, seen = [], set()
        for start in rim:
            if start in seen:
                continue
            loop, stack = [], [start]
            seen.add(start)
            while stack:
                edge = stack.pop()
                loop.append(edge)
                for v in edge.verts:
                    for other in v.link_edges:
                        if other not in seen and other.is_boundary and other.link_faces[0][face_tag] == 1:
                            seen.add(other)
                            stack.append(other)
            loops.append(loop)
        main = []
        for sign in (1, -1):
            side_loops = [l for l in loops if sum(v.co.x for e in l for v in e.verts) * sign > 0]
            if side_loops:
                main += max(side_loops, key=len)
        made = bmesh.ops.extrude_edge_only(bm, edges=main)["geom"]
        ring = [g for g in made if isinstance(g, bmesh.types.BMVert)]
        for face in (g for g in made if isinstance(g, bmesh.types.BMFace)):
            face[face_tag] = 1
            face.smooth = True
        for side, sign in (("Left", 1), ("Right", -1)):
            mine = [v for v in ring if v.co.x * sign > 0]
            if not mine:
                continue
            centre = sum((v.co for v in mine), Vector()) / len(mine)
            knee = bones[side + "Leg"].head_local
            for v in mine:
                # A round knee, narrower than the shoe the rim was cut from, so it stays inside the cloth.
                out = Vector((v.co.x - centre.x, v.co.y - centre.y, 0.0))
                out = out.normalized() * (0.25 * separation) if out.length > 1e-6 else out
                v.co = Vector((knee.x + out.x, knee.y + out.y, knee.z))
                v[ring_tag] = sign
        rim = [e for e in bm.edges if e.is_boundary and e.link_faces[0][face_tag] == 1]
    caps = bmesh.ops.holes_fill(bm, edges=rim, sides=0)["faces"]
    uv_layer = bm.loops.layers.uv.active
    for face in caps:
        face[face_tag] = 1
        face.smooth = True
        if uv_layer is not None:
            # The cap takes the color of the boot's rim: each corner copies the UV its vertex already has.
            for loop in face.loops:
                source = next((l for l in loop.vert.link_loops if l.face not in caps), None)
                if source is not None:
                    loop[uv_layer].uv = source[uv_layer].uv
    bmesh.ops.triangulate(bm, faces=[f for f in caps if len(f.verts) > 3])
    bm.verts.index_update()
    is_leg = [any(f[face_tag] == 1 for f in v.link_faces) for v in bm.verts]
    ring_side = [v[ring_tag] for v in bm.verts]
    bm.verts.layers.int.remove(ring_tag)
    bm.faces.layers.int.remove(face_tag)
    bm.to_mesh(body.data)
    bm.free()
    body.data.update()

    verts = body.data.vertices
    weights = [{g.group: g.weight for g in v.groups} for v in verts]
    leg_weight = [sum(w for g, w in ws.items() if g in leg_index) for ws in weights]
    neighbours = [[] for _ in verts]
    for edge in body.data.edges:
        a, b = edge.vertices
        neighbours[a].append(b)
        neighbours[b].append(a)

    hips = index_of["Hips"]
    # The share for the legs is full from the knee down: a knee that swings forward has to push the cloth ahead of it.
    knee_depth = min(1.0, max(0.3, (z_top - z_knee) / (z_top - hem)))
    half_width = 0.6 * separation
    changed = []
    for i, v in enumerate(verts):
        total = leg_weight[i]
        if is_leg[i] or total < 1e-4 or v.co.z >= z_top:
            continue
        depth = (z_top - v.co.z) / (z_top - hem)            # 0 at the hips, 1 at the hem
        share = follow * smoothstep(0.0, knee_depth, depth) * total
        left = smoothstep(-half_width, half_width, v.co.x)  # the character's left is +X
        shin = 0.5 * smoothstep(z_knee, hem, v.co.z) if hem < z_knee else 0.0
        new = {g: w for g, w in weights[i].items() if g not in leg_index}
        new[hips] = new.get(hips, 0.0) + total - share
        for side, part in (("Left", left), ("Right", 1 - left)):
            new[index_of[side + "UpLeg"]] = share * part * (1 - shin)
            new[index_of[side + "Leg"]] = share * part * shin
        weights[i] = new
        changed.append(i)

    # Soften the joins (hem to boots, skirt to waist) by averaging each changed vertex with its neighbours.
    for _ in range(3):
        smoothed = {}
        for i in changed:
            around = [j for j in neighbours[i] if not is_leg[j]] or [i]
            mix = dict.fromkeys(set(weights[i]).union(*[weights[j] for j in around]), 0.0)
            for g in mix:
                mix[g] = 0.5 * weights[i].get(g, 0.0) + 0.5 * sum(weights[j].get(g, 0.0) for j in around) / len(around)
            smoothed[i] = mix
        for i, mix in smoothed.items():
            weights[i] = mix

    for i, sign in enumerate(ring_side):
        if sign:
            weights[i] = {index_of[("Left" if sign > 0 else "Right") + "Leg"]: 1.0}
            changed.append(i)
    by_index = {g.index: g for g in groups}
    for i in changed:
        for g in list(by_index.values()):
            if g.index in weights[i] or any(x.group == g.index for x in verts[i].groups):
                weight = weights[i].get(g.index, 0.0)
                if weight > 0.0005:
                    g.add([i], weight, "REPLACE")
                else:
                    g.remove([i])
    check(f"skirt: {len(changed)} vertices now hang from the hips (hem at {hem:.2f} m, top {z_top:.2f} m, the hem "
          f"keeps {follow:.0%} of the legs' swing); {sum(is_leg)} leg and boot vertices cut loose and capped",
          skirt={"hem_m": round(hem, 3), "top_m": round(z_top, 3), "follow": follow, "vertices": len(changed)})


# ---- 7. Loose parts ----

def islands(mesh):
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    seen, result = set(), []
    for start in bm.verts:
        if start.index in seen:
            continue
        stack, island = [start], []
        seen.add(start.index)
        while stack:
            v = stack.pop()
            island.append(v.index)
            for e in v.link_edges:
                other = e.other_vert(v)
                if other.index not in seen:
                    seen.add(other.index)
                    stack.append(other)
        result.append(island)
    bm.free()
    return result


def weld_seams(body):
    """Merges vertices that sit on the same spot. Meshy's FBX splits the surface along every UV seam (about 13,500
    vertices for 20,000 triangles), which made each UV patch count as a loose piece, let the debris step eat small
    patches (holes), and lets Decimate open cracks along the seams in the LODs. UVs live on face corners, so they stay."""
    before = len(body.data.vertices)
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=WELD_DISTANCE)
    bm.to_mesh(body.data)
    bm.free()
    body.data.update()
    after = len(body.data.vertices)
    check(f"welded seams: {before} -> {after} vertices, {triangles(body)} triangles",
          vertices_welded=before - after)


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

SOCKETS = {"Base Color": "BaseColor", "Normal": "Normal", "Metallic": "Metallic",
           "Roughness": "Roughness", "Emission Color": "Emission", "Emission": "Emission"}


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
        found = {}
        for socket_name, role in SOCKETS.items():
            socket = bsdf.inputs.get(socket_name)
            image = image_feeding(socket) if socket else None
            if image is not None and role not in found:
                found[role] = image
        # A GLB packs metal and roughness into one image (one file, as before); Meshy's website FBX has two.
        if found.get("Metallic") is not None and found.get("Metallic") == found.get("Roughness"):
            found["MetallicRoughness"] = found.pop("Metallic")
            del found["Roughness"]
        for role, image in found.items():
            if role in saved:
                continue
            suffix = "" if len(body.material_slots) == 1 else f"_{slot.slot_index}"
            path = os.path.join(folder, f"{slug}_{role}{suffix}.png")
            image.file_format = "PNG"
            image.save(filepath=path)
            # Point the image at the saved PNG and drop the packed copy, so the .blend stays small and every file
            # carries the character's own name (Meshy calls them all Material_0_baseColor.png).
            if image.packed_file:
                image.unpack(method="REMOVE")
            image.filepath = path
            image.name = os.path.basename(path)
            image.reload()
            saved[role] = {"file": os.path.relpath(path, REPO).replace("\\", "/"), "size": list(image.size)}
    if "BaseColor" not in saved:
        warn("no base color texture found on the material")
    listed = ", ".join("%s %dx%d" % (k, v["size"][0], v["size"][1]) for k, v in saved.items()) or "none"
    check(f"textures: {listed}; {len(body.material_slots)} material slot(s)",
          textures=saved, material_slots=len(body.material_slots))


# ---- 10. Previews ----

def render_preview(body, path, jpg_path=None):
    """preview.py's three views with the 1.8 m block behind and beside the figure, at a larger tile size than the
    props use (a face or a hand is a few pixels at 640)."""
    lo, hi, _ = world_bounds(body)
    size = preview.SIZE
    preview.SIZE = PREVIEW_TILE
    try:
        preview.render([body], path, color_type="TEXTURE", jpg_path=jpg_path, block_offset=(hi.x + 0.35, hi.y + 0.4))
    finally:
        preview.SIZE = size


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
    run(parse_args())


def run(args):
    """Builds one character. build_meshy_batch.py calls this once per character in one Blender process."""
    report.clear()
    report.update(checks=[], warnings=[])
    name = pascal(args.slug)
    report.update(source=args.source, slug=args.slug, target_height_m=args.height)
    armature = import_source(args.source)
    armature.name = armature.data.name = f"{name}_Armature"
    body = join_meshes(armature)
    ensure_armature_link(body, armature)
    drop_end_bones(armature, body)
    apply_all(armature, body)
    check("transforms applied: armature and mesh carry no rotation or scale (1 unit = 1 m)")
    fix_facing(armature, body)
    fix_scale_and_origin(armature, body, args.height)
    clean_bone_names(armature, body)
    name_fingers(armature)
    if not args.keep_extra_bones:
        merge_extra_bones(armature, body)
    report_bones(armature)
    fix_weights(armature, body)
    weld_seams(body)
    remove_debris(body)
    stem = os.path.splitext(args.preview)[0]
    if args.skirt:
        pose_walk(armature, True)
        render_preview(body, stem + "-skirt-before.png")
        pose_walk(armature, False)
        reweight_skirt(armature, body, args.skirt_follow, args.skirt_hem, args.skirt_top)
        fix_weights(armature, body)
        pose_walk(armature, True)
        render_preview(body, stem + "-skirt-after.png")
        pose_walk(armature, False)
    if args.pose_preview is not None:
        pose_walk(armature, True)
        render_preview(body, os.path.abspath(args.pose_preview) if args.pose_preview else stem + "-walk.png")
        pose_walk(armature, False)
    save_textures(body, args.slug, args.out_dir)
    lods = make_lods(armature, body, name, args.lod_ratios)

    for lod in lods[1:]:
        lod.hide_render = True
    armature.hide_render = True
    render_preview(lods[0], args.preview, args.preview_jpg)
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
    return dict(report)


if __name__ == "__main__":
    main()
