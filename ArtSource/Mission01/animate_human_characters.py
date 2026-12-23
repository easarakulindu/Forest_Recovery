"""Bakes idle / walk / run / crouch cycles onto the four MPFB humans and exports skinned FBX files for Unity.

Run create_human_characters.py first, then, from the project root:
    blender -b -P ArtSource/Mission01/animate_human_characters.py [-- Role ...]
Set HUMAN_PREVIEW to a folder to also render a strip of poses per cycle.
"""
import os
import sys
from math import cos, pi, radians, sin
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

ROOT = Path(__file__).resolve().parent
EXPORT = ROOT.parents[1] / "Assets" / "ForestRecovery" / "Art" / "RainyWorksite"
TEXTURES = EXPORT
ROLES = ("Ranger", "Worker", "Guard", "Manager")
FINGERS = ("index", "middle", "ring", "pinky", "thumb")


def sided(name, side):
    return name + ("_l" if side > 0 else "_r")


class Pose:
    """Poses bones by world-axis rotations, so every limb moves the same way whatever its own roll is.

    The characters face -Y, so a positive 'swing' about the (-1, 0, 0) axis swings a hanging limb forward.
    """

    FORWARD = Vector((-1, 0, 0))

    def __init__(self, arm):
        self.arm = arm
        self.rest = {b.name: b.matrix_local.to_3x3() for b in arm.data.bones}
        self.world = {}
        self._total = {}

    def swing(self, bone, degrees, axis=None):
        self.world[bone] = Quaternion(axis or self.FORWARD, radians(degrees)) @ self.world.get(bone, Quaternion())

    def twist(self, bone, degrees):
        self.swing(bone, degrees, Vector((0, 0, 1)))

    def lower_arm(self, bone, side):
        """Bring an A-pose arm down beside the body, leaving a little room for the jacket."""
        arm = self.arm.data.bones[bone]
        direction = (arm.tail_local - arm.head_local).normalized()
        goal = Vector((0.12 * side, 0, -1)).normalized()
        self.world[bone] = direction.rotation_difference(goal) @ self.world.get(bone, Quaternion())

    def move(self, bone, vector):
        self.arm.pose.bones[bone].location = self.rest[bone].inverted() @ Vector(vector)

    def total(self, name):
        """World rotation a bone ends up with: its own rotation on top of everything its parents did."""
        if name in self._total:
            return self._total[name]
        parent = self.arm.data.bones[name].parent
        above = self.total(parent.name) if parent else Quaternion()
        own = self.world.get(name)
        self._total[name] = own @ above if own is not None else above
        return self._total[name]

    def flush(self):
        """Converts the world-axis rotations into each bone's local rotation.

        A child bone inherits its parent's pose, so its local rotation must undo that first; otherwise an elbow
        bends about an axis the shoulder has already tilted.
        """
        self._total = {}
        for name in self.world:
            parent = self.arm.data.bones[name].parent
            above = self.total(parent.name) if parent else Quaternion()
            rest = self.rest[name]
            local = (rest.inverted() @ (above.inverted() @ self.total(name)).to_matrix() @ rest).to_quaternion()
            self.arm.pose.bones[name].rotation_quaternion = local

    def key(self, frame):
        self.flush()
        for bone in self.arm.pose.bones:
            bone.keyframe_insert("rotation_quaternion", frame=frame)
            bone.keyframe_insert("location", frame=frame)

    def reset(self):
        self.world = {}
        for bone in self.arm.pose.bones:
            bone.rotation_mode = "QUATERNION"
            bone.rotation_quaternion = Quaternion()
            bone.location = Vector()


def new_action(arm, name, frames, pose_for):
    pose = Pose(arm)
    action = bpy.data.actions.new(name)
    arm.animation_data_create()
    arm.animation_data.action = action
    for frame in range(frames + 1):
        pose.reset()
        for side in (1, -1):
            pose.lower_arm(sided("upperarm", side), side)
            pose.swing(sided("upperarm", side), -9)  # the A-pose arm sits a little forward once lowered
            for finger in FINGERS:
                for joint in (1, 2, 3):
                    bone = f"{finger}_{joint:02d}" + ("_l" if side > 0 else "_r")
                    if bone in pose.rest:
                        pose.swing(bone, -(14 if finger != "thumb" else 6) * (1 if joint > 1 else .5), Vector((0, 1, 0)) * side)
        pose_for(pose, 2 * pi * frame / frames)
        pose.key(frame + 1)
    action.use_fake_user = True
    track = arm.animation_data.nla_tracks.new()  # one strip per cycle: each becomes its own clip in Unity
    track.name = name
    track.strips.new(name, 1, action)
    arm.animation_data.action = None
    return action


def limb_pose(pose, t, leg, thigh, knee, arm_swing, elbow, bob, lean, twist, hip_drop=0.0, crouch=False):
    """One frame of a gait. t is the phase of the cycle, 0 to 2*pi."""
    for side, phase in ((1, 0.0), (-1, pi)):
        a = t + phase
        thigh_deg = thigh * sin(a) + (55 if crouch else 0)
        knee_deg = knee * max(0.0, cos(a)) + (110 if crouch else 6)
        pose.swing(sided("thigh", side), thigh_deg)
        pose.swing(sided("calf", side), -knee_deg)
        pose.swing(sided("foot", side), (knee_deg - thigh_deg) * .55)
        pose.swing(sided("upperarm", side), -arm_swing * sin(a) + (14 if crouch else 0))
        pose.swing(sided("lowerarm", side), elbow + arm_swing * .35 * max(0.0, sin(a)))
    pose.move("pelvis", (0.012 * sin(t) * (0 if crouch else 1), 0, hip_drop + bob * cos(2 * t)))
    pose.swing("spine_01", -lean * .4 - (14 if crouch else 0))
    pose.swing("spine_02", -lean * .3 - (8 if crouch else 0))
    pose.swing("spine_03", -lean * .3)
    pose.swing("head", lean * .9 + (22 if crouch else 0))
    pose.twist("spine_02", twist * sin(t))
    pose.twist("spine_03", twist * .8 * sin(t))
    pose.twist("head", -twist * 1.4 * sin(t))


def make_actions(arm):
    thigh = arm.data.bones["thigh_l"].length
    calf = arm.data.bones["calf_l"].length
    # Lowering the hips so the crouched legs (thigh 55 deg forward, knee 110 deg) still reach the floor.
    drop = -(thigh + calf - (thigh + calf) * cos(radians(55)))

    def idle(pose, t):
        breath = sin(t)
        pose.swing("spine_02", -1.4 * breath)
        pose.swing("spine_03", -1.6 * breath)
        pose.swing("head", 1.2 * breath + 1.5 * sin(t * 2))
        for side in (1, -1):
            pose.swing(sided("upperarm", side), 2.5 + 1.8 * breath * side * .5)
            pose.swing(sided("lowerarm", side), 4 + 2 * breath)
        pose.move("pelvis", (0, 0, -.004 * breath))

    def walk(pose, t):
        limb_pose(pose, t, 0, thigh=29, knee=42, arm_swing=22, elbow=18, bob=.016, lean=3, twist=5)

    def run(pose, t):
        limb_pose(pose, t, 0, thigh=47, knee=95, arm_swing=46, elbow=70, bob=.045, lean=13, twist=9)

    def crouch_idle(pose, t):
        limb_pose(pose, t, 0, thigh=0, knee=0, arm_swing=0, elbow=24, bob=0, lean=0, twist=0, hip_drop=drop, crouch=True)
        pose.swing("spine_03", -1.2 * sin(t))

    def crouch_walk(pose, t):
        limb_pose(pose, t, 0, thigh=24, knee=26, arm_swing=14, elbow=26, bob=.012, lean=2, twist=4,
                  hip_drop=drop, crouch=True)

    for name, frames, fn in (("Idle", 90, idle), ("Walk", 30, walk), ("Run", 21, run),
                             ("CrouchIdle", 60, crouch_idle), ("CrouchWalk", 27, crouch_walk)):
        new_action(arm, name, frames, fn)
    arm.animation_data.action = None


def prepare(role):
    bpy.ops.wm.open_mainfile(filepath=str(ROOT / "humans" / (role + ".blend")))
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    # Same skeleton path in every character, so one set of clips and one controller serve all four.
    arm.name = arm.data.name = "Armature"
    for mesh in meshes:
        # The body keeps hundreds of body-shape targets as shape keys: bake them in, Unity needs none of them.
        if mesh.data.shape_keys:
            bpy.context.view_layer.objects.active = mesh
            bpy.ops.object.shape_key_remove(all=True, apply_mix=True)
    return arm, meshes


def simplify_materials(meshes):
    """Rebuilds each MPFB material as plain texture -> Principled BSDF, which is all the FBX exporter understands."""
    for mesh in meshes:
        for slot in mesh.material_slots:
            mat = slot.material
            if mat is None or not mat.use_nodes:
                continue
            images = [n.image for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and n.image is not None]
            normal = next((i for i in images if "normal" in i.name.lower()), None)
            colour = next((i for i in images if i is not normal and not any(k in i.name.lower() for k in ("ao", "bump", "spec", "mask"))), None)
            tree = mat.node_tree
            tree.nodes.clear()
            out = tree.nodes.new("ShaderNodeOutputMaterial")
            bsdf = tree.nodes.new("ShaderNodeBsdfPrincipled")
            bsdf.inputs["Roughness"].default_value = 0.75
            tree.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
            if colour is not None:
                tex = tree.nodes.new("ShaderNodeTexImage")
                tex.image = colour
                tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
                tree.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
            if normal is not None:
                tex = tree.nodes.new("ShaderNodeTexImage")
                tex.image = normal
                tex.image.colorspace_settings.name = "Non-Color"
                nmap = tree.nodes.new("ShaderNodeNormalMap")
                tree.links.new(tex.outputs["Color"], nmap.inputs["Color"])
                tree.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])


def copy_textures(meshes):
    """Unity finds textures by file name, so copy every texture the characters use into one shared folder."""
    import shutil
    TEXTURES.mkdir(parents=True, exist_ok=True)
    for mesh in meshes:
        for slot in mesh.material_slots:
            if slot.material is None or not slot.material.use_nodes:
                continue
            for node in slot.material.node_tree.nodes:
                if node.type == "TEX_IMAGE" and node.image is not None:
                    source = bpy.path.abspath(node.image.filepath)
                    if os.path.isfile(source):
                        shutil.copy2(source, TEXTURES / os.path.basename(source))


def export(role, arm, meshes):
    simplify_materials(meshes)
    copy_textures(meshes)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in [arm] + meshes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=str(EXPORT / (role + ".fbx")), use_selection=True, object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=True, add_leaf_bones=False, apply_scale_options="FBX_SCALE_NONE", global_scale=1.0,
        axis_forward="-Z", axis_up="Y", bake_space_transform=False, mesh_smooth_type="OFF",
        path_mode="STRIP", embed_textures=False,
        bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=True,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, bake_anim_step=1.0)


def preview(role, arm, strips):
    folder = os.environ.get("HUMAN_PREVIEW")
    if not folder:
        return
    os.makedirs(folder, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = 1500, 420
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (.35, .37, .4, 1)
    scene.world = world
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy = 4
    sun.rotation_euler = (.9, .2, .6)
    scene.collection.objects.link(sun)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 7.0
    if os.environ.get("HUMAN_VIEW") == "back":
        cam.location = (0, 7, .95)
        cam.rotation_euler = (radians(90), 0, radians(180))
    else:
        cam.location = (7, 0, .95)
        cam.rotation_euler = (radians(90), 0, radians(90))
    scene.collection.objects.link(cam)
    scene.camera = cam
    for name, count in strips:
        for track in arm.animation_data.nla_tracks:
            track.mute = track.name != name
        for i in range(5):
            scene.frame_set(1 + round(i * count / 5))
            bpy.context.view_layer.update()
            scene.render.filepath = os.path.join(folder, f"{role}_{name}_{os.environ.get('HUMAN_VIEW', 'side')}_{i}.png")
            bpy.ops.render.render(write_still=True)
    for track in arm.animation_data.nla_tracks:
        track.mute = False


def main():
    only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for role in only or ROLES:
        arm, meshes = prepare(role)
        make_actions(arm)
        if role == (only[0] if only else None):
            preview(role, arm, (("Walk", 30), ("Run", 21), ("CrouchIdle", 60), ("CrouchWalk", 27), ("Idle", 90)))
        export(role, arm, meshes)
        print(f"ANIMATED {role}: {len(meshes)} meshes, {len(arm.data.bones)} bones, {len(bpy.data.actions)} actions")


main()
