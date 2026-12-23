"""Builds the four Mission 1 characters as parametric MPFB (MakeHuman) humans on the game-engine skeleton.

Run from the project root:  blender -b -P ArtSource/Mission01/create_human_characters.py [-- Role ...]
Writes ArtSource/Mission01/humans/<Role>.blend (rigged, dressed, in the bind pose) and preview renders to
the folder named by the HUMAN_PREVIEW environment variable (if set).
"""
import os
import sys

import addon_utils
import bpy

addon_utils.enable("bl_ext.blender_org.mpfb", default_set=False)
from bl_ext.blender_org.mpfb.services.humanservice import HumanService  # noqa: E402
from bl_ext.blender_org.mpfb.services.locationservice import LocationService  # noqa: E402
from bl_ext.blender_org.mpfb.services.targetservice import TargetService  # noqa: E402

ROOT = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(ROOT, "humans")

# macro values are 0..1 (gender 1 = male, height 0.5 = average).
ROLES = {
    "Ranger": dict(height_m=1.78, macro=dict(gender=1.0, age=0.45, muscle=0.55, weight=0.45, proportions=0.55,
                                             race={"asian": 0.45, "caucasian": 0.05, "african": 0.5}),
                   skin="middleage_asian_male", clothes=["male_casualsuit05", "shoes02", "fedora01"], hair="short02",
                   tint=None),
    "Worker": dict(height_m=1.70, macro=dict(gender=1.0, age=0.5, muscle=0.6, weight=0.5, proportions=0.5,
                                             race={"asian": 0.5, "caucasian": 0.05, "african": 0.45}),
                   skin="middleage_asian_male", clothes=["male_worksuit01", "shoes03"], hair="short04", tint=None),
    "Guard": dict(height_m=1.86, macro=dict(gender=1.0, age=0.5, muscle=0.75, weight=0.6, proportions=0.5,
                                            race={"asian": 0.35, "caucasian": 0.15, "african": 0.5}),
                  skin="middleage_african_male", clothes=["male_elegantsuit01", "shoes03"], hair="short01",
                  tint=None),
    "Manager": dict(height_m=1.74, macro=dict(gender=1.0, age=0.6, muscle=0.35, weight=0.7, proportions=0.45,
                                              race={"asian": 0.2, "caucasian": 0.6, "african": 0.2}),
                    skin="middleage_caucasian_male", clothes=["male_casualsuit01", "shoes01"], hair="short03",
                    tint=None),
}


def data(*parts):
    return os.path.join(LocationService.get_user_data(), *parts)


def mhclo(kind, name):
    return data(kind, name, name + ".mhclo")


def add(human, path, kind):
    before = set(bpy.data.objects)
    HumanService.add_mhclo_asset(path, human, asset_type=kind, subdiv_levels=0, material_type="GAMEENGINE")
    return [obj for obj in bpy.data.objects if obj not in before]


def tint_materials(objects, colour):
    """Multiplies the base colour of each garment so each role reads at a glance (rain gear colours)."""
    if colour is None:
        return
    for obj in objects:
        for slot in obj.material_slots:
            mat = slot.material
            if mat is None or not mat.use_nodes:
                continue
            bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
            if bsdf is None:
                continue
            base = bsdf.inputs["Base Color"]
            if base.links:
                mix = mat.node_tree.nodes.new("ShaderNodeMix")
                mix.data_type = "RGBA"
                mix.blend_type = "MULTIPLY"
                mix.inputs["Factor"].default_value = 1.0
                source = base.links[0].from_socket
                mat.node_tree.links.new(source, mix.inputs["A"])
                mix.inputs["B"].default_value = colour
                mat.node_tree.links.new(mix.outputs["Result"], base)
            else:
                base.default_value = colour


def build(role, height=0.5):
    spec = ROLES[role]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    addon_utils.enable("bl_ext.blender_org.mpfb", default_set=False)
    macro = TargetService.get_default_macro_info_dict()
    macro.update(spec["macro"])
    macro["height"] = height
    human = HumanService.create_human(macro_detail_dict=macro, scale=0.1)
    human.name = role + " Body"
    rig = HumanService.add_builtin_rig(human, "game_engine")
    rig.name = role + " Armature"
    HumanService.set_character_skin(data("skins", spec["skin"], spec["skin"] + ".mhmat"), human,
                                    skin_type="GAMEENGINE")
    parts = [human]
    parts += add(human, mhclo("eyes", "low-poly"), "Eyes")
    parts += add(human, mhclo("eyebrows", "eyebrow001"), "Eyebrows")
    parts += add(human, mhclo("eyelashes", "eyelashes01"), "Eyelashes")
    parts += add(human, mhclo("hair", spec["hair"]), "Hair")
    clothing = []
    for garment in spec["clothes"]:
        clothing += add(human, mhclo("clothes", garment), "Clothes")
    tint_materials(clothing[:1], spec["tint"])
    parts += clothing
    return human, rig, parts


def visible_height(parts):
    """Hair top to shoe sole in metres: what the player sees (the body's own bounding box includes helpers)."""
    hair = next(o for o in parts if "hair" in o.name.lower() or o.name.split(".")[-1].startswith("short"))
    shoes = next(o for o in parts if o.name.split(".")[-1].startswith("shoes"))
    top = max((hair.matrix_world @ v.co).z for v in hair.data.vertices)
    sole = min((shoes.matrix_world @ v.co).z for v in shoes.data.vertices)
    return top - sole


def macro_h(human):
    return round(TargetService.get_macro_info_dict_from_basemesh(human)['height'], 3)


def preview(role, parts, rig):
    folder = os.environ.get("HUMAN_PREVIEW")
    if not folder:
        return
    os.makedirs(folder, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = 380, 700
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.35, 0.37, 0.4, 1)
    scene.world = world
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy = 4
    sun.rotation_euler = (0.9, 0.2, 0.6)
    scene.collection.objects.link(sun)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 2.3
    for tag, loc, rot in (("front", (0, -7.5, 0.95), (1.5708, 0, 0)), ("side", (7.5, 0, 0.95), (1.5708, 0, 1.5708))):
        cam.location, cam.rotation_euler = loc, rot
        scene.render.filepath = os.path.join(folder, f"{role}_{tag}.png")
        bpy.ops.render.render(write_still=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    os.makedirs(OUT, exist_ok=True)
    for role in args or list(ROLES):
        height = 0.5
        for _ in range(4):
            human, rig, parts = build(role, height)
            got = visible_height(parts)
            if abs(got - ROLES[role]["height_m"]) < 0.015:
                break
            height = min(1.0, max(0.0, height + (ROLES[role]["height_m"] - got) / 1.3))
        print("BUILT", role, len(parts), "parts, height", round(got, 3), "macro height", round(height, 3))
        preview(role, parts, rig)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, role + ".blend"))


main()
