# Builds the gorge rock fin (the shimmy crossing) and exports it for Unity. Realistic style:
# the rock uses a Poly Haven photo-scanned texture (CC0).
# Run from the project root: blender -b -P ArtSource/Mission01/create_rock_fin.py
# Origin = centre of the ledge face at rim height. The face is the plane Y=0 and looks down -Y;
# the rock sits behind it (+Y). The ledge shelf's top is at Z=0.2 and spans X -5.7..5.7.
# Run inside a live Blender session it only builds the model (no reset, save or export).
import math
import random
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

ROOT = Path(__file__).resolve().parents[2] if "__file__" in globals() else Path.cwd()
BLEND = ROOT / "ArtSource/Mission01/RockFin.blend"
EXPORT = ROOT / "Assets/ForestRecovery/Art/RockFin"
LIVE = not bpy.app.background
rng = random.Random(11)

if LIVE:
    for name in ("RockFin",):
        if name in bpy.data.objects:
            bpy.data.objects.remove(bpy.data.objects[name])
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name, rgb):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*rgb, 1)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*rgb, 1)
    bsdf.inputs["Roughness"].default_value = 0.9
    return mat


TEX = ROOT / "Assets/ForestRecovery/Art/Textures/PolyHaven/aerial_rocks_02"  # Poly Haven, CC0


def scanned(name, stem):
    """Photo-scanned PBR rock on the mesh UVs (box-projected, one tile per 12 m)."""
    mat = material(name, (0.4, 0.4, 0.4))
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    def image(kind, colour):
        node = nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(str(TEX / f"{stem}_{kind}_2k.jpg"), check_existing=True)
        node.image.colorspace_settings.name = colour
        return node
    links.new(image("Diffuse", "sRGB").outputs["Color"], bsdf.inputs["Base Color"])
    links.new(image("Rough", "Non-Color").outputs["Color"], bsdf.inputs["Roughness"])
    normal = nodes.new("ShaderNodeNormalMap")
    links.new(image("nor_gl", "Non-Color").outputs["Color"], normal.inputs["Color"])
    links.new(normal.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


ROCK = scanned("FinRock", "aerial_rocks_02")
DARK = LIGHT = ROCK
LEDGE = material("FinLedge", (0.72, 0.63, 0.44))

tex = bpy.data.textures.get("FinNoise") or bpy.data.textures.new("FinNoise", "CLOUDS")
tex.noise_scale = 0.45
tex.noise_depth = 3


def slab(x0, x1, z0, z1, y0, y1, mat, bevel=0.22, disp=0.22, tilt=0.0):
    """A rounded, lumpy stone block filling the given box."""
    mesh = bpy.data.meshes.new("slab")
    bm = bmesh.new()
    size = Matrix.Diagonal(((x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2, 1))
    bmesh.ops.create_cube(bm, size=2, matrix=Matrix.Translation(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)) @ size)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("slab", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.rotation_euler = (0, tilt, 0)
    b = obj.modifiers.new("bevel", "BEVEL")
    b.width = min(bevel, (z1 - z0) * 0.45, (y1 - y0) * 0.45)
    b.segments = 3
    s = obj.modifiers.new("subd", "SUBSURF")
    s.levels = s.render_levels = 2
    d = obj.modifiers.new("disp", "DISPLACE")
    d.texture = tex
    d.texture_coords = "GLOBAL"
    d.strength = disp
    bpy.context.view_layer.objects.active = obj
    for mod in list(obj.modifiers):
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj


def band(x0, x1, z0, z1, y_front, y_back, mats, pieces):
    """A stratum cracked into blocks of uneven width, each slightly tilted and set back."""
    cuts = sorted(rng.uniform(x0 + 1.2, x1 - 1.2) for _ in range(pieces - 1))
    edges = [x0, *cuts, x1]
    for a, b in zip(edges, edges[1:]):
        parts.append(slab(a + .04, b - .04, z0 + rng.uniform(-.08, .08), z1 + rng.uniform(-.08, .12),
                          y_front + rng.uniform(0, .1), y_back + rng.uniform(-.1, .15), rng.choice(mats),
                          bevel=rng.uniform(.22, .38), tilt=rng.uniform(-.03, .03)))


parts = []
STRATA = (-5.6, -3.0, -1.1, 2.0, 3.7, 5.1)  # crease heights on the face, bottom to top


def crease(x, z):
    """0..1: how deep in a strata crack this point is (cracks wobble and tilt across the fin)."""
    return max(math.exp(-((z + 0.05 * x + 0.25 * noise.noise(Vector((x * .4, h, 0))) - h) / 0.3) ** 2)
               for h in STRATA)


def fin_body():
    """One sculpted mass: tapered, lumpy silhouette with strata creases cut into the face.
    The front stays behind Y=0.05 so the shimmying ranger never clips the rock."""
    mesh = bpy.data.meshes.new("body")
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=31, use_grid_fill=True)
    seed = Vector((3.1, 7.7, 1.3))
    for v in bm.verts:
        u, d, w = v.co.x, (v.co.y + 1) / 2, (v.co.z + 1) / 2  # across, depth (0 = face), height
        n1 = noise.noise(Vector((u * 1.4, 0, w * 2.5)) + seed)
        top = 6.0 + 0.7 * noise.noise(Vector((u * 2.2, 5, 0)) + seed)
        z = -9 + w * (top + 9)
        half = 6.6 - 2.2 * w ** 2.2 + 0.6 * n1
        x = u * half
        # Strata: shallow grooves at fixed heights, tilted a little across the fin.
        groove = crease(x, z)
        lump = noise.noise(Vector((x * .5, d * 2, z * .5)) + seed)
        front = 0.1 + 0.3 * max(0, w - .55) + 0.22 * abs(lump) + 0.3 * groove
        back = 1.5 + 0.7 * (1 - w) + 0.4 * lump
        v.co = Vector((x, front + d * (back - front), z))
    for f in bm.faces:
        z = f.calc_center_median().z
        c = f.calc_center_median()
        f.material_index = 1 if crease(c.x, c.z) > 0.45 or c.z < -6 else 0
        f.smooth = True
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("body", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(LIGHT)
    obj.data.materials.append(DARK)  # same scanned rock; slots kept so strata can differ later
    s = obj.modifiers.new("subd", "SUBSURF")
    s.levels = 1
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=s.name)
    return obj


parts.append(fin_body())
# The ledge: a pale, flat-topped shelf that sticks out of the face so it reads as grabbable.
# Four worn pieces with hairline joints; their tops stay at 0.2 m where the hands go.
ledge_cuts = [-5.8, -2.6, 0.4, 3.1, 5.8]
for a, b in zip(ledge_cuts, ledge_cuts[1:]):
    parts.append(slab(a + .03, b - .03, -0.2 + rng.uniform(-.05, .05), 0.19, -0.24, 0.8, LEDGE, bevel=0.09, disp=0.05))
# A few boulders tumbling off the ends at rim height, to tuck the fin into the terrain.
for x in (-6.6, -6.1, 6.3, 6.8):
    y = rng.uniform(0.3, 0.8)
    r = rng.uniform(0.45, 0.7)
    parts.append(slab(x - r, x + r, -0.4, -0.4 + r * 1.6, y - r * .8, y + r * .8, DARK, bevel=r * .45, disp=0.3))

bpy.ops.object.select_all(action="DESELECT")
for obj in parts:
    obj.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.join()
fin = parts[0]
fin.name = fin.data.name = "RockFin"
bpy.ops.object.shade_smooth()
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.cube_project(cube_size=12, scale_to_bounds=False, correct_aspect=True)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.material_slot_remove_unused()
print("RockFin triangles:", sum(len(p.vertices) - 2 for p in fin.data.polygons))

if not LIVE:
    EXPORT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND))
    bpy.ops.export_scene.fbx(
        filepath=str(EXPORT / "RockFin.fbx"), use_selection=True, object_types={"MESH"}, bake_anim=False,
        apply_scale_options="FBX_SCALE_NONE", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE",
    )
