# Builds the elephant companion that carries the ranger out of the logging site.
# Run from the project root: blender -b -P ArtSource/Mission01/create_elephant.py
# Faces -Y (Unity +Z), feet on Z=0, shoulder about 2.6 m. Legs, trunk, ears and tail are
# separate objects with their origins at the joint so Unity can swing them.
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

ROOT = Path(__file__).resolve().parents[2]
BLEND = ROOT / "ArtSource/Mission01/Elephant.blend"
EXPORT = ROOT / "Assets/ForestRecovery/Art/Elephant"

bpy.ops.wm.read_factory_settings(use_empty=True)
mats = {}


def material(name, rgb):
    if name not in mats:
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
        bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bsdf.inputs["Base Color"].default_value = (*rgb, 1)
        bsdf.inputs["Roughness"].default_value = 0.85
        mats[name] = mat
    return mats[name]


SKIN = material("ElephantSkin", (0.16, 0.145, 0.135))
IVORY = material("ElephantIvory", (0.75, 0.68, 0.52))
EYE = material("ElephantEye", (0.01, 0.008, 0.006))
CLOTH = material("ElephantCloth", (0.35, 0.05, 0.03))


def ball(center, radii):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, location=center)
    obj = bpy.context.object
    obj.scale = radii
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return obj


def chain(points):
    """Overlapping spheres along (position, radius) points: a tapered limb once remeshed."""
    parts = []
    for (a, ra), (b, rb) in zip(points, points[1:]):
        a, b = Vector(a), Vector(b)
        steps = max(2, int((b - a).length / (min(ra, rb) * 0.35)) + 1)
        for i in range(steps + 1):
            t = i / steps
            r = ra + (rb - ra) * t
            parts.append(ball(a.lerp(b, t), (r, r, r)))
    return parts


def join(name, parts, mat, origin, voxel=None, smooth=0):
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = obj.data.name = name
    if voxel:
        mod = obj.modifiers.new("remesh", "REMESH")
        mod.mode = "VOXEL"
        mod.voxel_size = voxel
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if smooth:
        mod = obj.modifiers.new("smooth", "SMOOTH")
        mod.iterations = smooth
        mod.factor = 0.6
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if len(obj.data.polygons) > 2500:
        mod = obj.modifiers.new("decimate", "DECIMATE")
        mod.ratio = 2500 / len(obj.data.polygons)
        bpy.ops.object.modifier_apply(modifier=mod.name)
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    # Move the origin to the joint.
    world = obj.matrix_world.copy()
    obj.data.transform(Matrix.Translation(-Vector(origin)) @ world)
    obj.matrix_world = Matrix.Translation(Vector(origin))
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.cube_project(cube_size=1.6)
    bpy.ops.object.mode_set(mode="OBJECT")
    return obj


# Body, neck and domed head as one skin.
body = [ball((0, 0.35, 1.9), (0.82, 1.25, 0.86)), ball((0, -0.35, 2.02), (0.76, 0.85, 0.82)),
        ball((0, 0.95, 1.85), (0.74, 0.75, 0.78)), ball((0, -1.3, 2.38), (0.55, 0.55, 0.62)),
        ball((-0.18, -1.35, 2.75), (0.3, 0.34, 0.26)), ball((0.18, -1.35, 2.75), (0.3, 0.34, 0.26))]
body += chain([((0, -0.7, 2.2), 0.58), ((0, -1.3, 2.4), 0.5)])
join("Body", body, SKIN, (0, 0, 0), voxel=0.06, smooth=6)

join("Trunk", chain([((0, -1.65, 2.3), 0.3), ((0, -1.98, 1.75), 0.21), ((0, -2.05, 1.15), 0.15),
                     ((0, -2.02, 0.65), 0.11), ((0, -2.22, 0.42), 0.085)]),
     SKIN, (0, -1.65, 2.3), voxel=0.035, smooth=4)
join("Tail", chain([((0, 1.6, 2.15), 0.09), ((0, 1.85, 1.6), 0.05), ((0, 1.86, 1.05), 0.04)])
     + [ball((0, 1.86, 0.95), (0.07, 0.07, 0.15))], SKIN, (0, 1.6, 2.15), voxel=0.025)

for side, name in ((-1, "L"), (1, "R")):
    ear = [ball((side * 0.95, -1.02, 2.3), (0.45, 0.07, 0.62)), ball((side * 0.78, -1.05, 2.55), (0.4, 0.09, 0.4)),
           ball((side * 0.82, -1.0, 1.9), (0.3, 0.06, 0.42))]
    join("Ear" + name, ear, SKIN, (side * 0.5, -1.1, 2.45), voxel=0.03, smooth=8)
    # A quadratic curve gives the tusk a smooth upward sweep.
    a, b, c = Vector((side * 0.27, -1.7, 1.98)), Vector((side * 0.42, -2.15, 1.05)), Vector((side * 0.28, -2.7, 1.62))
    curve = [(a.lerp(b, t).lerp(b.lerp(c, t), t), 0.085 - 0.07 * t) for t in (i / 8 for i in range(9))]
    join("Tusk" + name, chain(curve),
         IVORY, (side * 0.27, -1.7, 1.98), voxel=0.014)
    join("Eye" + name, [ball((side * 0.475, -1.6, 2.42), (0.045, 0.045, 0.045))], EYE, (side * 0.475, -1.6, 2.42))
    for y, end in ((-0.55, "Front"), (0.95, "Back")):
        x = side * 0.48
        leg = chain([((x, y, 1.75), 0.34), ((x, y - 0.03, 0.9), 0.24), ((x, y, 0.28), 0.22)])
        leg += [ball((x, y - 0.02, 0.17), (0.27, 0.29, 0.17))]
        join("Leg" + end + name, leg, SKIN, (x, y, 1.75), voxel=0.04, smooth=3)
        nails = [ball((x + dx, y - 0.27, 0.09), (0.065, 0.045, 0.075)) for dx in (-0.14, 0, 0.14)]
        nail = join("Nails" + end + name, nails, IVORY, (x, y, 1.75))
        nail.parent = bpy.data.objects["Leg" + end + name]
        nail.matrix_parent_inverse = nail.parent.matrix_world.inverted()


# Saddle cloth: a sheet draped over the back.
def cloth_point(u, v):
    x = u * 0.92
    return (x, 0.15 + v * 0.75, 2.83 - 0.75 * abs(u) ** 2.6)


n = 14
verts = [cloth_point(i / n * 2 - 1, j / n * 2 - 1) for j in range(n + 1) for i in range(n + 1)]
faces = [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i)
         for j in range(n) for i in range(n)]
mesh = bpy.data.meshes.new("Saddle")
mesh.from_pydata(verts, [], faces)
saddle = bpy.data.objects.new("Saddle", mesh)
bpy.context.collection.objects.link(saddle)
bpy.context.view_layer.objects.active = saddle
mod = saddle.modifiers.new("thick", "SOLIDIFY")
mod.thickness = 0.05
mod.offset = 1
bpy.ops.object.modifier_apply(modifier=mod.name)
mesh.materials.append(CLOTH)

print("Elephant triangles:", sum(len(p.vertices) - 2 for o in bpy.data.objects for p in o.data.polygons))
EXPORT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str(BLEND))
bpy.ops.export_scene.fbx(
    filepath=str(EXPORT / "Elephant.fbx"), object_types={"MESH"}, bake_anim=False,
    apply_scale_options="FBX_SCALE_NONE", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    mesh_smooth_type="FACE",
)

# Preview render for review (path given after "--").
import sys
if "--" in sys.argv:
    scene = bpy.context.scene
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    cam.location = (6.2, -5.4, 2.8)
    cam.rotation_euler = (Vector((0, -0.3, 1.6)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy = 3.5
    sun.rotation_euler = (0.8, 0.4, 0.5)
    scene.collection.objects.link(sun)
    scene.world = bpy.data.worlds.new("w")
    scene.world.color = (0.25, 0.3, 0.35)
    scene.render.resolution_x, scene.render.resolution_y = 900, 700
    scene.render.filepath = sys.argv[sys.argv.index("--") + 1]
    bpy.ops.render.render(write_still=True)
