"""T-2 prop kit helpers for Blender 5.x (run in the background; see build_kit.py).

Every prop is built from simple parts (boxes, cylinders, cones, wedges, lumps) made with bmesh, painted with
per-vertex colors (a base color, a gentle bottom-to-top gradient and a little noise, which reads as hand-painted
under the game's Crpg/World/Painted shader), joined into one object with its origin at the base center, and exported
as FBX for Unity (Y up, 1 unit = 1 meter). Two material slots: "Paint" (lit) and "Glow" (windows, lanterns, runes),
which Unity remaps to the kit materials by name.
"""
import math
import os
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

PAINT = "Paint"
GLOW = "Glow"
RUNE = "Rune"
WARD = "Ward"  # T-6: cold blue-white Elder ward-light

_rng = random.Random(7)


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for name in (PAINT, GLOW, RUNE, WARD):
        if name not in bpy.data.materials:
            bpy.data.materials.new(name)


def seed(value):
    _rng.seed(value)


def jitter(amount):
    return (_rng.random() * 2.0 - 1.0) * amount


def rgb(hex_or_tuple):
    if isinstance(hex_or_tuple, str):
        h = hex_or_tuple.lstrip("#")
        return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))
    return hex_or_tuple


class Part:
    """One piece of a prop: a bmesh, its color and which material slot it uses."""

    def __init__(self, bm, color, material=PAINT, gradient=0.25, noise=0.06):
        self.bm = bm
        self.color = rgb(color)
        self.material = material
        self.gradient = gradient
        self.noise = noise

    def transform(self, matrix):
        bmesh.ops.transform(self.bm, matrix=matrix, verts=self.bm.verts)
        return self

    def move(self, x=0.0, y=0.0, z=0.0):
        return self.transform(Matrix.Translation((x, y, z)))

    def rotate(self, degrees, axis="Z"):
        return self.transform(Matrix.Rotation(math.radians(degrees), 4, axis))

    def scale(self, x, y=None, z=None):
        y = x if y is None else y
        z = x if z is None else z
        return self.transform(Matrix.Diagonal((x, y, z, 1.0)))


def box(sx, sy, sz, color, material=PAINT, base=True, **kw):
    """A box sx by sy by sz; with base=True its bottom sits on z = 0."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
    if base:
        bmesh.ops.translate(bm, vec=(0, 0, sz / 2.0), verts=bm.verts)
    return Part(bm, color, material, **kw)


def cylinder(radius, height, color, segments=10, material=PAINT, radius_top=None, base=True, **kw):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segments, radius1=radius,
                          radius2=radius if radius_top is None else radius_top, depth=height)
    if base:
        bmesh.ops.translate(bm, vec=(0, 0, height / 2.0), verts=bm.verts)
    return Part(bm, color, material, **kw)


def cone(radius, height, color, segments=8, **kw):
    return cylinder(radius, height, color, segments=segments, radius_top=0.0, **kw)


def sphere(radius, color, subdivisions=1, material=PAINT, squash=1.0, **kw):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdivisions, radius=radius)
    bmesh.ops.scale(bm, vec=(1, 1, squash), verts=bm.verts)
    return Part(bm, color, material, **kw)


def lump(radius, color, roughness=0.25, subdivisions=2, squash=0.7, **kw):
    """A rock: an icosphere pushed in and out at random, flattened a little, sitting on the ground."""
    part = sphere(radius, color, subdivisions=subdivisions, squash=squash, **kw)
    for v in part.bm.verts:
        v.co *= 1.0 + jitter(roughness)
    lowest = min(v.co.z for v in part.bm.verts)
    bmesh.ops.translate(part.bm, vec=(0, 0, -lowest - radius * 0.12), verts=part.bm.verts)
    return part


def wedge(sx, sy, sz, color, **kw):
    """A gable roof shape: a triangular prism along X, sx long, sy wide, sz tall, its base on z = 0."""
    bm = bmesh.new()
    hx, hy = sx / 2.0, sy / 2.0
    points = [(-hx, -hy, 0), (hx, -hy, 0), (hx, hy, 0), (-hx, hy, 0), (-hx, 0, sz), (hx, 0, sz)]
    v = [bm.verts.new(p) for p in points]
    for face in ((0, 1, 2, 3), (0, 4, 5, 1), (3, 2, 5, 4), (0, 3, 4), (1, 5, 2)):
        bm.faces.new([v[i] for i in face])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return Part(bm, color, **kw)


def plank_ring(radius, height, color, planks=12, thickness=0.05, **kw):
    """Staves around a barrel or a tub: thin boxes on a circle."""
    parts = []
    for i in range(planks):
        angle = 360.0 * i / planks
        width = 2 * math.pi * radius / planks * 1.05
        parts.append(box(thickness, width, height, color, **kw).move(radius, 0, 0).rotate(angle))
    return parts


def paint(parts):
    """Vertex colors: base color, darker at the bottom and lighter at the top, plus per-face noise."""
    for part in parts:
        bm = part.bm
        layer = bm.loops.layers.color.get("Col") or bm.loops.layers.color.new("Col")
        zs = [v.co.z for v in bm.verts] or [0.0]
        low, high = min(zs), max(zs)
        span = max(high - low, 0.001)
        for face in bm.faces:
            face_noise = jitter(part.noise)
            for loop in face.loops:
                t = (loop.vert.co.z - low) / span
                shade = 1.0 - part.gradient * 0.5 + part.gradient * t + face_noise
                r, g, b = (max(0.0, min(1.0, c * shade)) for c in part.color)
                loop[layer] = (r, g, b, 1.0)


def build(name, parts, folder, glow_strength=None):
    """Joins the parts into one mesh object named after the prop and returns it."""
    paint(parts)
    mesh = bpy.data.meshes.new(name)
    combined = bmesh.new()
    layer = combined.loops.layers.color.new("Col")
    slots = []
    for part in parts:
        if part.material not in slots:
            slots.append(part.material)
    for part in parts:
        src_layer = part.bm.loops.layers.color.get("Col")
        vert_map = {}
        for v in part.bm.verts:
            vert_map[v] = combined.verts.new(v.co)
        for face in part.bm.faces:
            try:
                new_face = combined.faces.new([vert_map[v] for v in face.verts])
            except ValueError:
                continue
            new_face.material_index = slots.index(part.material)
            new_face.smooth = False
            for new_loop, old_loop in zip(new_face.loops, face.loops):
                new_loop[layer] = old_loop[src_layer]
        part.bm.free()
    bmesh.ops.remove_doubles(combined, verts=combined.verts, dist=0.0001)
    combined.to_mesh(mesh)
    combined.free()
    for slot in slots:
        mesh.materials.append(bpy.data.materials[slot])
    obj = bpy.data.objects.new(name, mesh)
    collection = bpy.data.collections.get(folder) or bpy.data.collections.new(folder)
    if collection.name not in bpy.context.scene.collection.children:
        bpy.context.scene.collection.children.link(collection)
    collection.objects.link(obj)
    unwrap(obj)
    return obj


def unwrap(obj):
    bpy.context.view_layer.objects.active = obj
    for other in bpy.context.view_layer.objects:
        other.select_set(other == obj)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")


def export(obj, path):
    """One object to one FBX: Y up, -Z forward, meters, no animation, the vertex colors kept."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    for other in bpy.context.view_layer.objects:
        other.select_set(other == obj)
    bpy.context.view_layer.objects.active = obj
    location = obj.location.copy()
    obj.location = (0, 0, 0)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="FACE", colors_type="LINEAR",
                             add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=True)
    obj.location = location


def triangles(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)
