"""Create the editable Rainy Worksite model kit and its Unity FBX exports.

From the Unity project root:
blender -b -t 4 -P ArtSource/Mission01/create_models.py
"""
from math import cos, pi, sin
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
SOURCE = Path(__file__).resolve().parent
EXPORT = ROOT / "Assets/ForestRecovery/Art/RainyWorksite"

PALETTE = {
    "Lichen": ("64704D", .62, 0), "Pine green": ("344A3C", .68, 0),
    "Canvas": ("AD8144", .72, 0), "Charcoal": ("2C3437", .70, 0),
    "Rubber": ("272B2C", .86, 0), "Leather": ("584536", .72, 0),
    "Ranger skin": ("A96950", .65, 0), "Crew skin": ("BD825F", .65, 0),
    "Guard skin": ("8E5742", .65, 0), "Manager skin": ("C4997F", .65, 0),
    "Rain yellow": ("EA9F25", .43, 0), "Safety orange": ("E66F2C", .58, 0),
    "Reflective tape": ("E4E5B9", .40, .12), "Guard blue": ("4B6372", .56, 0),
    "Dark blue": ("263847", .67, 0), "Plum": ("654C5B", .62, 0),
    "Garnet": ("9B5949", .68, 0), "Eye ivory": ("DED4C2", .60, 0),
    "Lens": ("82AFAC", .25, .25), "Glazing": ("3E6571", .25, .12),
    "Equipment yellow": ("D69C3C", .38, .18), "Equipment red": ("A74934", .38, .16),
    "Oiled steel": ("4F5759", .38, .58), "Worn steel": ("858783", .44, .49),
    "Primer": ("53473F", .66, .18), "Lamp warm": ("FFE2A3", .28, 0),
    "Lamp red": ("D14330", .33, 0), "End grain": ("CCA273", .75, 0),
    "Log core": ("A37A53", .78, 0), "Log bark": ("655141", .84, 0),
    "Feathers": ("465B64", .72, 0), "Flight feathers": ("35464C", .76, 0),
    "Bird bib": ("CBB598", .74, 0), "Rust feathers": ("A35939", .74, 0),
}


def linear(channel):
    return channel / 12.92 if channel < .04045 else ((channel + .055) / 1.055) ** 2.4


def make_palette():
    for name, (hex_color, roughness, metallic) in PALETTE.items():
        color = tuple(linear(int(hex_color[i:i + 2], 16) / 255) for i in (0, 2, 4)) + (1,)
        material = bpy.data.materials.new(name)
        material.diffuse_color = color
        material.use_nodes = True
        shader = material.node_tree.nodes.get("Principled BSDF")
        shader.inputs["Base Color"].default_value = color
        shader.inputs["Roughness"].default_value = roughness
        shader.inputs["Metallic"].default_value = metallic


def finish(name, color, smooth=False):
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(bpy.data.materials[color])
    if smooth:
        for face in obj.data.polygons:
            face.use_smooth = True
    return obj


def box(name, at, size, color, bevel=.03, tilt=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at)
    obj = finish(name, color)
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if tilt is not None:
        obj.rotation_euler = tilt
    if bevel > 0:
        edge = obj.modifiers.new("Rounded manufactured edges", "BEVEL")
        edge.width = min(bevel, min(size) * .39)
        edge.segments = 2
        edge.harden_normals = True
        normals = obj.modifiers.new("Weighted panel normals", "WEIGHTED_NORMAL")
        normals.keep_sharp = True
    return obj


def ellipsoid(name, at, radii, color, segments=14, rings=8, tilt=None):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segments, ring_count=rings, radius=1, location=at)
    obj = finish(name, color, True)
    obj.scale = radii
    if tilt is not None:
        obj.rotation_euler = tilt
    return obj


def shaft(name, start, end, radius, color, tip=None, sides=12):
    start, end = Vector(start), Vector(end)
    axis = end - start
    bpy.ops.mesh.primitive_cone_add(
        vertices=sides, radius1=radius, radius2=radius if tip is None else tip,
        depth=axis.length, location=(start + end) * .5)
    obj = finish(name, color)
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = axis.to_track_quat("Z", "Y")
    for face in obj.data.polygons:
        face.use_smooth = len(face.vertices) == 4
    return obj


def shell(name, rings, color, sides=14):
    """Shape a closed surface from horizontal elliptical sections."""
    vertices = []
    for z, x, y, width, depth in rings:
        vertices.extend((x + width * cos(2*pi*i/sides),
                         y + depth * sin(2*pi*i/sides), z) for i in range(sides))
    faces = [tuple(reversed(range(sides)))]
    for row in range(len(rings) - 1):
        for i in range(sides):
            j = (i + 1) % sides
            low, high = row * sides, (row + 1) * sides
            faces.append((low+i, low+j, high+j, high+i))
    faces.append(tuple(range(len(vertices) - sides, len(vertices))))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(bpy.data.materials[color])
    for face in mesh.polygons:
        face.use_smooth = len(face.vertices) == 4
    return obj


def beam(name, start, end, width, depth, color, bevel=.025):
    start, end = Vector(start), Vector(end)
    axis = end - start
    obj = box(name, (start + end) * .5, (width, depth, axis.length), color, bevel)
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = axis.to_track_quat("Z", "Y")
    return obj


def head(skin, trim):
    shell("Face and jaw", [
        (1.49, 0, .035, .052, .065), (1.53, 0, .024, .082, .083),
        (1.60, 0, .003, .102, .093), (1.66, 0, -.004, .105, .103),
        (1.73, 0, -.006, .089, .090), (1.767, 0, -.006, .051, .053),
    ], skin, 16)
    ellipsoid("Nose", (0, .097, 1.607), (.023, .034, .028), skin, 10, 6)
    ellipsoid("Mouth", (0, .105, 1.551), (.030, .006, .005), "Leather", 10, 5)
    for side in (-1, 1):
        ellipsoid("Ear", (side*.101, -.005, 1.600), (.021, .027, .035), skin, 10, 6)
        ellipsoid("Eye", (side*.043, .085, 1.627), (.022, .009, .010), "Eye ivory", 10, 6)
        ellipsoid("Pupil", (side*.042, .093, 1.627), (.008, .004, .009), "Charcoal", 8, 5)
        ellipsoid("Brow", (side*.044, .084, 1.649), (.029, .012, .009), trim, 10, 5)


def uniform(role):
    jacket, trim, trousers, skin, breadth = {
        "Ranger": ("Lichen", "Pine green", "Pine green", "Ranger skin", .228),
        "Worker": ("Rain yellow", "Safety orange", "Charcoal", "Crew skin", .23),
        "Guard": ("Guard blue", "Dark blue", "Dark blue", "Guard skin", .267),
        "Manager": ("Plum", "Garnet", "Charcoal", "Manager skin", .213),
    }[role]
    for side in (-1, 1):
        x = side * .117
        box("Treaded sole", (x, .043, .048), (.178, .285, .071), "Rubber", .025)
        box("Waterproof boot", (x, .118, .054), (.165, .268, .142), "Leather", .042)
        shell("Trouser leg", [
            (.14, x, -.002, .076, .070), (.27, x, -.006, .080, .079),
            (.49, x, .017, .084, .090), (.68, x*.9, .001, .098, .105),
            (.87, x*.80, -.005, .105, .112),
        ], trousers, 12)
        ellipsoid("Knee reinforcement", (x, .079, .49), (.067, .031, .087), trim, 10, 6)
        box("Cargo pocket flap", (side*.194, .017, .665), (.036, .106, .075), trousers, .012)
    shell("Tailored rain jacket", [
        (.742, 0, -.014, .171, .120), (.88, 0, -.010, .187, .132),
        (1.018, 0, -.009, breadth*.88, .132), (1.208, 0, -.010, breadth, .154),
        (1.338, 0, -.022, breadth*.97, .125), (1.398, 0, -.026, .116, .101),
    ], jacket, 16)
    shaft("Collar lining", (0, -.009, 1.37), (0, -.009, 1.49), .099, trim, .086, 14)
    shaft("Neck", (0, .004, 1.44), (0, .004, 1.53), .060, skin)
    head(skin, "Leather")

    for side in (-1, 1):
        shoulder = (side*breadth*.88, -.014, 1.29)
        elbow = (side*(breadth+.064), -.034, 1.06)
        wrist = (side*(breadth+.087), .015, .839)
        shaft("Upper rain sleeve", shoulder, elbow, .088, jacket, .075)
        ellipsoid("Shoulder panel", shoulder, (.109, .103, .090), jacket)
        ellipsoid("Elbow seam", elbow, (.076, .075, .078), jacket, 12, 7)
        shaft("Forearm sleeve", elbow, wrist, .074, jacket, .055)
        shaft("Waterproof cuff", Vector(wrist) + Vector((0, -.01, .059)), wrist, .061, trim, .055)
        ellipsoid("Glove", (wrist[0], .029, .788), (.052, .042, .072), "Leather", 10, 7)
        ellipsoid("Thumb", (wrist[0] - side*.037, .058, .794), (.022, .027, .039), "Leather", 10, 6)
        box("Chest pocket", (side*.099, .123, 1.075), (.118, .040, .105), trim, .017)

    box("Storm zipper", (0, .136, 1.105), (.022, .016, .445), trim, .005)
    box("Zipper pull", (.013, .15, 1.295), (.024, .010, .041), "Oiled steel", .004)
    if role == "Ranger":
        ellipsoid("Field hat brim", (0, .010, 1.73), (.209, .191, .023), "Canvas", 20, 7)
        shell("Waxed hat crown", [
            (1.73, 0, -.012, .119, .117), (1.755, 0, -.013, .120, .115),
            (1.829, 0, -.020, .108, .100), (1.858, 0, -.023, .077, .076),
        ], "Canvas", 18)
        ellipsoid("Hat band", (0, -.012, 1.753), (.123, .120, .015), "Leather", 18, 6)
        box("Field pack", (0, -.196, 1.113), (.342, .217, .481), "Pine green", .072)
        box("Pack rain flap", (0, -.253, 1.306), (.348, .153, .126), "Canvas", .041)
        box("Pack bottom pocket", (0, -.309, 1.006), (.264, .072, .134), "Lichen", .027)
        for side in (-1, 1):
            beam("Webbing harness", (side*.131, -.09, 1.35),
                 (side*.145, .152, 1.066), .047, .034, "Canvas", .01)
            box("Pack buckle", (side*.097, -.333, 1.15), (.041, .024, .061), "Leather", .008)
        box("Survey camera body", (.195, .108, .813), (.178, .102, .109), "Charcoal", .017)
        shaft("Camera lens barrel", (.195, .150, .813), (.195, .214, .813), .047, "Oiled steel")
        shaft("Camera glass", (.195, .214, .813), (.195, .222, .813), .036, "Lens")
    elif role == "Worker":
        ellipsoid("Hard hat brim", (0, .025, 1.722), (.143, .158, .021), "Safety orange", 18, 6)
        shell("Hard hat shell", [
            (1.724, 0, -.004, .130, .116), (1.782, 0, -.006, .122, .112),
            (1.831, 0, -.006, .086, .083), (1.851, 0, -.004, .037, .051),
        ], "Rain yellow", 18)
        box("Helmet crest", (0, -.010, 1.843), (.047, .121, .025), "Safety orange", .01)
        for side in (-1, 1):
            beam("Vest vertical stripe", (side*.126, .121, 1.29),
                 (side*.130, .128, .95), .047, .018, "Reflective tape", .005)
            beam("Rear vertical stripe", (side*.120, -.132, 1.30),
                 (side*.127, -.136, .95), .048, .018, "Reflective tape", .005)
        box("Front waist stripe", (0, .127, .947), (.318, .025, .044), "Reflective tape", .009)
        box("Rear waist stripe", (0, -.143, .947), (.318, .021, .044), "Reflective tape", .009)
    elif role == "Guard":
        ellipsoid("Patrol cap crown", (0, -.010, 1.737), (.119, .113, .106), "Dark blue")
        ellipsoid("Patrol cap visor", (0, .109, 1.706), (.118, .087, .016), "Charcoal", 16, 6)
        box("Cap patch", (0, .102, 1.757), (.061, .021, .031), "Guard blue", .009)
        ellipsoid("Rain hood resting behind neck", (0, -.115, 1.336), (.155, .075, .099), "Dark blue")
        box("Back rain yoke", (0, -.134, 1.226), (.330, .040, .109), "Dark blue", .018)
        box("Radio", (-.140, .155, 1.227), (.073, .045, .124), "Charcoal", .011)
        shaft("Radio antenna", (-.158, .159, 1.28), (-.172, .158, 1.421), .008, "Charcoal", .005)
        box("Radio screen", (-.14, .181, 1.243), (.050, .009, .023), "Lens", .004)
        shaft("Clipped torch", (.149, .163, 1.050), (.169, .177, 1.198), .026, "Oiled steel")
        shaft("Torch lens", (.168, .177, 1.193), (.171, .179, 1.210), .034, "Lamp warm")
    else:
        shell("Side swept hair", [
            (1.68, 0, -.022, .106, .087), (1.73, -.004, -.022, .100, .099),
            (1.78, -.013, -.020, .078, .078), (1.805, -.025, -.014, .043, .054),
        ], "Leather", 16)
        for side in (-1, 1):
            beam("Office lanyard", (side*.077, .067, 1.414),
                 (0, .149, 1.124), .018, .013, "Garnet", .003)
        box("Staff badge", (0, .152, 1.09), (.071, .014, .090), "Eye ivory", .008)
        box("Badge insert", (0, .162, 1.101), (.044, .008, .031), "Garnet", .004)


def bird():
    ellipsoid("Rust-backed forest bird", (0, 0, 0), (.109, .216, .111), "Feathers")
    ellipsoid("Pale throat", (0, .126, -.043), (.077, .110, .068), "Bird bib")
    ellipsoid("Head", (0, .168, .076), (.085, .097, .086), "Feathers")
    ellipsoid("Rust cap", (0, .160, .141), (.074, .072, .030), "Rust feathers")
    shaft("Tapered beak", (0, .236, .066), (0, .389, .046), .032, "Oiled steel", .003, 8)
    for side in (-1, 1):
        ellipsoid("Eye", (side*.064, .215, .101), (.020, .021, .019), "Charcoal", 10, 6)
        ellipsoid("Eye highlight", (side*.077, .225, .107), (.006, .006, .006), "Eye ivory", 8, 5)
        ellipsoid("Fold of flight wing", (side*.192, -.012, .018), (.225, .101, .034),
                  "Feathers", tilt=(0, side*.12, side*-.19))
        for i in range(5):
            ellipsoid("Outer flight feather", (side*(.25 + i*.045), -.06 - i*.009, .012 + i*.004),
                      (.172, .034, .014), "Flight feathers", 10, 6, (0, side*.10, side*-.40))
        for i in range(3):
            ellipsoid("Tail feather", (side*(.016 + i*.02), -.194, -.026), (.019, .134, .013),
                      "Flight feathers", 10, 6, (0, 0, -side*i*.13))
        shaft("Tucked foot", (side*.042, .029, -.079), (side*.05, -.013, -.135), .011, "Leather")


def wheel(side, at, radius, width):
    x, y, z = at
    inner, outer = x - width/2, x + width/2
    shaft("Rubber tire shoulders", (inner, y, z), (outer, y, z), radius*.92, "Rubber", sides=24)
    shaft("Raised tire tread belt", (inner+.035, y, z), (outer-.035, y, z),
          radius*.99, "Charcoal", sides=24)
    for i in range(16):
        angle = i * 2*pi / 16
        box("Staggered tire lug", (x, y + sin(angle)*radius*.974, z + cos(angle)*radius*.974),
            (width*.89, .075, .037), "Rubber", .009, (-angle, 0, .11*(-1)**i))
    x += side*(width/2 + .004)
    shaft("Pressed rim", (x, y, z), (x+side*.035, y, z), radius*.53, "Worn steel", sides=20)
    shaft("Recessed axle cap", (x+side*.037, y, z), (x+side*.063, y, z),
          radius*.28, "Oiled steel", sides=14)
    for i in range(5):
        angle = i * 2*pi / 5
        point = Vector((x+side*.039, y + cos(angle)*radius*.38, z + sin(angle)*radius*.38))
        shaft("Wheel stud", point, point + Vector((side*.016, 0, 0)), .023, "Oiled steel", sides=6)


def cab(y, width, length, base, roof, paint):
    box("Cab base", (0, y, base), (width, length, .26), paint, .071)
    box("Cab window block", (0, y, (base+roof)/2), (width*.91, length*.92, roof-base-.02),
        "Glazing", .094)
    for side in (-1, 1):
        for end in (-1, 1):
            start = (side*width*.45, y+end*length*.45, base+.07)
            tip = (side*width*.46, y+end*length*.45, roof)
            beam("Cab pillar", start, tip, .075, .085, paint)
        box("Cab side window mullion", (side*width*.462, y-.045, (base+roof)/2),
            (.045, .063, roof-base-.05), "Oiled steel")
        box("Door handle", (side*width*.508, y-.17, base+.07), (.057, .16, .043), "Oiled steel")
        box("Grip step", (side*width*.57, y-.06, base-.32), (.27, .51, .080), "Worn steel")
        shaft("Mirror stay", (side*width*.42, y+length*.35, roof-.16),
              (side*width*.65, y+length*.35, roof-.16), .026, "Oiled steel")
        box("Cab mirror", (side*width*.65, y+length*.35, roof-.16),
            (.17, .081, .24), "Charcoal", .036)
        box("Mirror face", (side*width*.65, y+length*.35-.044, roof-.16),
            (.131, .014, .20), "Glazing", .014)
    box("Pressed cab roof", (0, y, roof), (width*1.10, length*1.08, .15), paint, .044)
    wiper_z = base + (roof-base)*.34
    beam("Windshield wiper", (-.22, y+length*.475, wiper_z-.12),
         (.19, y+length*.475, wiper_z+.12), .026, .026, "Charcoal", .007)


def loader():
    paint = "Equipment yellow"
    box("Articulated chassis", (0, -.11, .67), (1.50, 3.60, .57), "Oiled steel", .10)
    box("Engine counterweight", (0, -1.37, 1.02), (1.96, 1.22, .86), paint, .16)
    box("Radiator grille", (0, -1.99, 1.06), (1.22, .055, .48), "Charcoal", .046)
    for i in range(5):
        box("Radiator slat", (0, -2.028, .88+i*.087), (1.07, .021, .028), "Worn steel", .007)
    cab(-.52, 1.30, 1.17, 1.36, 2.18, paint)
    box("Front axle enclosure", (0, .90, .78), (1.45, 1.37, .53), paint, .088)
    for side in (-1, 1):
        for y in (-1.27, 1.07):
            wheel(side, (side*1.008, y, .49), .48, .43)
            box("Mudguard", (side*1.02, y, .985), (.55, .78, .13), paint, .061)
        box("Front lamp casing", (side*.62, .035, 2.161), (.245, .21, .135), "Charcoal", .042)
        box("Work light glass", (side*.62, .14, 2.161), (.182, .032, .085), "Lamp warm", .017)
        beam("Grapple arm", (side*.57, .14, 1.46), (side*.59, 1.99, .49), .186, .24, paint, .043)
        shaft("Hydraulic ram", (side*.53, .43, .80), (side*.55, 1.18, 1.06), .072, "Oiled steel")
        shaft("Hydraulic piston", (side*.55, 1.15, 1.05), (side*.57, 1.62, .90), .042, "Worn steel")
        beam("Lower grapple claw", (side*.52, 1.80, .42), (side*.51, 2.31, .19), .17, .15, "Oiled steel")
        beam("Upper grapple claw", (side*.51, 1.82, .61), (side*.51, 2.28, .43), .15, .15, "Worn steel")
        beam("Hook face", (side*.51, 2.28, .43), (side*.51, 2.29, .23), .15, .13, "Worn steel")
    box("Grapple mounting plate", (0, 1.78, .47), (1.35, .20, .49), "Oiled steel", .065)
    shaft("Exhaust stack", (.47, -1.13, 1.34), (.47, -1.13, 2.04), .069, "Oiled steel")
    shaft("Rolled exhaust tip", (.47, -1.13, 2.02), (.47, -1.13, 2.10), .083, "Charcoal")


def hauler():
    paint = "Equipment red"
    box("Hauler chassis", (0, 0, .61), (1.72, 4.40, .25), "Oiled steel", .065)
    cab(1.12, 1.63, 1.72, .95, 2.05, paint)
    box("Engine grille frame", (0, 2.005, .945), (1.41, .12, .43), "Oiled steel", .057)
    for i in range(5):
        box("Inset grille bar", (0, 2.072, .79+i*.074), (1.21, .019, .027), "Worn steel", .007)
    box("Front bumper", (0, 2.195, .54), (1.89, .19, .22), "Dark blue", .054)
    box("Rear bumper", (0, -2.21, .58), (1.95, .16, .22), "Oiled steel", .049)
    box("Timber bed", (0, -.97, .81), (2.04, 2.58, .20), "Oiled steel", .047)
    for side in (-1, 1):
        for y in (-1.69, -.77, 1.28):
            wheel(side, (side*1.00, y, .392), .389, .33)
        for y in (-2.02, -.04):
            beam("Paired timber stake", (side*.91, y, .84),
                 (side*1.04, y, 1.73), .105, .116, "Worn steel")
        box("Marker strip", (side*1.03, -1.00, .867), (.032, 1.99, .057), "Equipment yellow", .009)
        box("Headlight block", (side*.72, 2.055, .92), (.258, .087, .187), "Charcoal", .032)
        box("Headlight glass", (side*.72, 2.104, .92), (.190, .029, .121), "Lamp warm", .019)
        box("Tail light", (side*.743, -2.299, .60), (.199, .037, .108), "Lamp red", .017)
    for i, (x, z, radius) in enumerate([
        (-.58, 1.09, .233), (-.18, 1.055, .216), (.23, 1.065, .235),
        (.64, 1.081, .191), (-.38, 1.404, .206), (.011, 1.410, .208), (.45, 1.387, .201),
    ]):
        end = -2.10 + (i%3)*.046
        start = .22 - (i%4)*.127
        shaft("Bark on timber load", (x, end, z), (x+.023, start, z-.04),
              radius, "Log bark", radius*.90, 12)
        shaft("Pale saw cut", (x, end-.014, z), (x, end+.009, z), radius*.91, "End grain", sides=15)
        shaft("Dark heartwood", (x+.017, end-.020, z+.009),
              (x+.017, end-.012, z+.009), radius*.49, "Log core", sides=14)
        for j in range(4):
            angle = j*2*pi/4 + i*.27
            offset = Vector((cos(angle)*radius*.953, 0, sin(angle)*radius*.953))
            shaft("Bark ridge", Vector((x, end+.04, z))+offset,
                  Vector((x+.023, start-.19, z-.035))+offset*.94, .019, "Primer", .012, 6)


def generator():
    paint = "Equipment yellow"
    box("Generator main case", (0, 0, .65), (1.45, 2.19, .98), paint, .16)
    box("Skid base", (0, 0, .195), (1.54, 2.22, .18), "Oiled steel", .041)
    box("Folded roof panel", (0, 0, 1.18), (1.47, 2.15, .13), paint, .049)
    box("Operator panel", (.74, -.27, .94), (.072, .55, .34), "Charcoal", .046)
    box("Status display", (.782, -.325, .984), (.014, .23, .088), "Lens", .009)
    shaft("Panel isolator", (.78, -.104, .965), (.811, -.104, .965), .044, "Lamp red")
    for side in (-1, 1):
        box("Engine intake recess", (side*.725, .525, .66), (.053, .69, .47), "Oiled steel")
        for i in range(5):
            box("Pressed intake slat", (side*.756, .525, .50+i*.079),
                (.032, .58, .035), "Charcoal", .006)
        for end in (-1, 1):
            box("Vibration foot", (side*.47, end*.78, .09), (.15, .25, .17), "Rubber", .026)
    box("Fuel hatch", (0, .629, 1.247), (.36, .38, .027), "Primer", .018)
    shaft("Fuel cap", (0, .629, 1.254), (0, .629, 1.285), .065, "Charcoal")


def conveyor():
    paint = "Equipment yellow"
    for side in (-1, 1):
        box("Continuous roller rail", (0, side*.749, 1.293), (10.75, .134, .18), paint, .027)
        box("Roller rail inset", (0, side*.718, 1.211), (10.57, .104, .078), "Oiled steel", .014)
        for x in (-4.64, -2.36, 0, 2.36, 4.64):
            box("Structural leg", (x, side*.540, .64), (.14, .14, 1.23), "Oiled steel", .027)
            box("Support foot", (x, side*.54, .057), (.40, .29, .068), "Primer", .017)
            box("Fastening plate", (x, side*.791, 1.292), (.27, .034, .10), "Worn steel", .013)
        for x in (-3.5, -1.18, 1.18, 3.5):
            beam("Frame cross brace", (x-.88, side*.545, .26), (x+.86, side*.545, 1.18),
                 .080, .071, "Oiled steel", .016)
    for side in (-1, 1):
        box("Dark splash shield", (0, side*.594, .663), (10.64, .042, 1.06),
            "Charcoal", .022)
    for x in (-4.64, 0, 4.64):
        box("Frame crossmember", (x, 0, .44), (.12, 1.11, .12), "Oiled steel", .024)
    box("Drive gearbox", (4.76, .646, 1.00), (.70, .26, .35), "Charcoal", .065)
    shaft("Drive motor", (4.57, .585, .97), (4.04, .585, .97), .156, "Guard blue", sides=16)
    for i in range(5):
        x = 4.07 + .09*i
        shaft("Motor cooling rib", (x, .585, .97), (x+.023, .585, .97),
              .169, "Oiled steel", sides=16)
    box("Stop switch mount", (.20, -.824, 1.17), (.45, .149, .51), "Oiled steel", .031)
    box("Caution stripe under controls", (.20, -.905, 1.245), (.36, .018, .082), paint, .005)
    for x in (.075, .19, .305):
        box("Diagonal caution stripe", (x, -.917, 1.246), (.045, .013, .09),
            "Charcoal", .004, (0, .45, 0))


def create_collection(name, create):
    bpy.ops.object.select_all(action="DESELECT")
    create()
    collection = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(collection)
    for obj in list(bpy.context.scene.collection.objects):
        collection.objects.link(obj)
        bpy.context.scene.collection.objects.unlink(obj)
    return collection


def export_collection(collection):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in collection.objects:
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.convert(target="MESH")
        obj.select_set(False)
    for obj in collection.objects:
        obj.select_set(True)
    mesh = bpy.context.view_layer.objects.active
    bpy.ops.object.join()
    mesh.name = collection.name + " Mesh"
    mesh.data.name = collection.name
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # All materials are embedded; the source palette and original parts live in the Blender file.
    bpy.ops.export_scene.fbx(
        filepath=str(EXPORT / (collection.name + ".fbx")), use_selection=True,
        object_types={"MESH"}, bake_anim=False, apply_scale_options="FBX_SCALE_NONE",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="OFF", colors_type="LINEAR",
    )
    triangles = sum(len(p.vertices)-2 for p in mesh.data.polygons)
    print(f"{collection.name}: {triangles} triangles, {len(mesh.data.materials)} materials")


def main():
    EXPORT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_palette()
    models = [
        ("Ranger", lambda: uniform("Ranger")), ("Worker", lambda: uniform("Worker")),
        ("Guard", lambda: uniform("Guard")), ("Manager", lambda: uniform("Manager")),
        ("Bird", bird), ("Loader", loader), ("Hauler", hauler),
        ("Generator", generator), ("Conveyor", conveyor),
    ]
    collections = [create_collection(name, create) for name, create in models]
    for collection in collections:
        collection.hide_viewport = collection.name != "Ranger"
        collection.hide_render = collection.name != "Ranger"
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type != "VIEW_3D":
                continue
            view = area.spaces.active
            view.shading.color_type = "MATERIAL"
            view.region_3d.view_location = (0, 0, .91)
            view.region_3d.view_distance = 3.2
            view.region_3d.view_rotation = Vector((3, 5, 1.55)).to_track_quat("Z", "Y")
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "RainyWorksiteModels.blend"), compress=True)
    for collection in collections:
        collection.hide_viewport = False
        bpy.context.view_layer.update()
        export_collection(collection)
        collection.hide_viewport = True


if __name__ == "__main__":
    main()
