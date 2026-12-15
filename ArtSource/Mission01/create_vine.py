# Builds the gorge swing vine and exports it for Unity.
# Run from the project root: blender -b -P ArtSource/Mission01/create_vine.py
# The vine hangs from its origin (the branch pivot) straight down for LENGTH metres.
import math
import random
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

ROOT = Path(__file__).resolve().parents[2]
BLEND = ROOT / "ArtSource/Mission01/SwingVine.blend"
EXPORT = ROOT / "Assets/ForestRecovery/Art/SwingVine"
LENGTH = 6.0
rng = random.Random(7)

bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name, rgb):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*rgb, 1)
    mat.use_nodes = True
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*rgb, 1)
    return mat


BARK = material("VineBark", (0.30, 0.42, 0.12))
LEAF = material("VineLeaf", (0.35, 0.72, 0.18))
GRIP = material("VineGrip", (0.80, 0.62, 0.30))
BLOOM = material("VineBloom", (1.00, 0.55, 0.18))


def strand(name, radius, phase, turns, thickness, top=0.0, bottom=LENGTH):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = thickness
    curve.bevel_resolution = 4
    curve.resolution_u = 6
    curve.use_fill_caps = True
    spline = curve.splines.new("BEZIER")
    count = 24
    spline.bezier_points.add(count - 1)
    for i, point in enumerate(spline.bezier_points):
        t = i / (count - 1)
        z = -(top + (bottom - top) * t)
        a = phase + t * turns * math.tau
        wobble = 0.015 * math.sin(t * 17 + phase)
        point.co = (math.cos(a) * radius + wobble, math.sin(a) * radius, z)
        point.handle_left_type = point.handle_right_type = "AUTO"
    obj = bpy.data.objects.new(name, curve)
    obj.data.materials.append(BARK)
    bpy.context.collection.objects.link(obj)
    return obj


def to_mesh(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.convert(target="MESH")
    return obj


def leaf_mesh(bm, at, out, size, mat_index):
    # A pointed leaf with a folded midrib, built along +X then turned to face outward.
    outline = [(0.0, 0.0), (0.25, 0.16), (0.55, 0.2), (0.8, 0.12), (1.0, 0.0),
               (0.8, -0.12), (0.55, -0.2), (0.25, -0.16)]
    rot = Vector((1, 0, 0)).rotation_difference(out).to_matrix().to_4x4()
    tilt = Matrix.Rotation(rng.uniform(-0.6, 0.3), 4, "Y") @ Matrix.Rotation(rng.uniform(-0.4, 0.4), 4, "X")
    m = Matrix.Translation(at) @ rot @ tilt @ Matrix.Scale(size, 4)
    verts = []
    for x, y in outline:
        fold = 0.12 * abs(y)  # the leaf halves lift away from the midrib
        verts.append(bm.verts.new(m @ Vector((x, y, fold))))
    rib = [bm.verts.new(m @ Vector((x, 0, -0.01))) for x in (0.25, 0.55, 0.8)]
    tris = [(0, 1, rib[0]), (1, 2, rib[1]), (1, rib[1], rib[0]), (2, 3, rib[2]), (2, rib[2], rib[1]),
            (3, 4, rib[2]), (4, 5, rib[2]), (5, 6, rib[1]), (5, rib[1], rib[2]), (6, 7, rib[0]),
            (6, rib[0], rib[1]), (7, 0, rib[0])]
    for tri in tris:
        face = bm.faces.new([verts[v] if isinstance(v, int) else v for v in tri])
        face.material_index = mat_index
        face.smooth = True


def bloom(bm, at, size, mat_index):
    # Five round petals around a centre: a bright readable cue on the dark canopy.
    for p in range(5):
        a = p / 5 * math.tau
        centre = at + Vector((math.cos(a), math.sin(a), 0)) * size * 0.55
        ret = bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=size * 0.45,
                                        matrix=Matrix.Translation(centre) @ Matrix.Diagonal((1, 1, 0.45, 1)))
        for face in {f for v in ret["verts"] for f in v.link_faces}:
            face.material_index = mat_index
            face.smooth = True


parts = [
    strand("Vine strand A", 0.05, 0.0, 3.5, 0.045),
    strand("Vine strand B", 0.05, math.pi, 3.5, 0.04),
    strand("Vine tendril", 0.11, 1.2, 1.6, 0.018, 0.0, 3.8),
]
parts = [to_mesh(p) for p in parts]

# Leaves, blooms, the grip wrap and the end knot go into one mesh with four material slots.
mesh = bpy.data.meshes.new("Vine dressing")
for mat in (BARK, LEAF, GRIP, BLOOM):
    mesh.materials.append(mat)
bm = bmesh.new()
for i in range(46):
    t = (i + rng.random() * 0.6) / 46
    z = -0.2 - t * (LENGTH - 1.6)  # leave the grip clear
    a = i * 2.4
    out = Vector((math.cos(a), math.sin(a), rng.uniform(-0.35, 0.05))).normalized()
    size = 0.26 * (1.25 - 0.55 * t) * rng.uniform(0.8, 1.15)
    leaf_mesh(bm, Vector((math.cos(a) * 0.06, math.sin(a) * 0.06, z)), out, size, 1)
# A leafy cluster where the vine meets the branch.
for i in range(14):
    a = i / 14 * math.tau
    out = Vector((math.cos(a), math.sin(a), rng.uniform(-0.5, 0.2))).normalized()
    leaf_mesh(bm, Vector((0, 0, -0.05)), out, rng.uniform(0.3, 0.42), 1)
for z, a in ((-0.9, 0.3), (-1.9, 2.4), (-2.8, 4.1), (-3.7, 1.0), (-4.2, 5.2)):
    bloom(bm, Vector((math.cos(a) * 0.12, math.sin(a) * 0.12, z)), 0.11, 3)
# Grip wrap: lighter fibre rings where the hands go, then a knot to finish the end.
for k in range(9):
    z = -(LENGTH - 1.25) - k * 0.09
    ret = bmesh.ops.create_cone(bm, cap_ends=False, segments=16, radius1=0.085, radius2=0.085, depth=0.07,
                                matrix=Matrix.Translation((0, 0, z)) @ Matrix.Rotation(0.15 * (k % 2 * 2 - 1), 4, "X"))
    for face in {f for v in ret["verts"] for f in v.link_faces}:
        face.material_index = 2
        face.smooth = True
ret = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=0.13,
                                matrix=Matrix.Translation((0, 0, -LENGTH + 0.08)) @ Matrix.Diagonal((1, 1, 0.8, 1)))
for face in {f for v in ret["verts"] for f in v.link_faces}:
    face.material_index = 2
    face.smooth = True
bm.to_mesh(mesh)
bm.free()
dressing = bpy.data.objects.new("Vine dressing", mesh)
bpy.context.collection.objects.link(dressing)

bpy.ops.object.select_all(action="DESELECT")
for obj in parts + [dressing]:
    obj.select_set(True)
bpy.context.view_layer.objects.active = dressing
bpy.ops.object.join()
dressing.name = dressing.data.name = "SwingVine"
bpy.ops.object.shade_smooth()

EXPORT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str(BLEND))
bpy.ops.export_scene.fbx(
    filepath=str(EXPORT / "SwingVine.fbx"), use_selection=True, object_types={"MESH"}, bake_anim=False,
    apply_scale_options="FBX_SCALE_NONE", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    mesh_smooth_type="FACE",
)
print("SwingVine triangles:", sum(len(p.vertices) - 2 for p in dressing.data.polygons))
