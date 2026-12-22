"""Builds the stick ninja (black body, white eyes, red scarf, gloves, boots) as separate rigid parts.

Run headless:  blender -b -P make_ninja.py -- <out.fbx> <preview.png> [out.blend]
Every part is its own object named Joint__piece__Material with its origin on the joint, so Unity can
hang each mesh on the matching joint of the in-game rig. Character faces -Y, Z is up, units are metres.
"""
import bpy, bmesh, math, os, sys
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT_FBX = os.path.abspath(argv[0]) if len(argv) > 0 else None
OUT_PNG = os.path.abspath(argv[1]) if len(argv) > 1 else None
OUT_BLEND = os.path.abspath(argv[2]) if len(argv) > 2 else None

# ---- proportions (must match RigSpec.StickNinja in Unity) -------------------------------------
HIP_H, TORSO, NECK, HEAD_R = 0.56, 0.30, 0.045, 0.14
UPPER_ARM, LOWER_ARM, UPPER_LEG, LOWER_LEG, ANKLE = 0.20, 0.21, 0.265, 0.295, 0.065
SHOULDER_HALF, HIP_HALF = 0.105, 0.05

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def material(name, color, rough=0.5, emit=0.0):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1.0)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        for key, val in (("Base Color", (*color, 1.0)), ("Roughness", rough), ("Emission Color", (*color, 1.0)), ("Emission Strength", emit)):
            try:
                bsdf.inputs[key].default_value = val
            except Exception:
                pass
    return m


MATS = {
    "Body": material("Body", (0.012, 0.012, 0.016), rough=0.32),
    "Scarf": material("Scarf", (0.80, 0.03, 0.05), rough=0.6),
    "Eye": material("Eye", (1.0, 1.0, 1.0), rough=0.5, emit=4.0),
}

T = Matrix.Translation


def S(x, y, z):
    return Matrix.Diagonal((x, y, z, 1.0))


def sphere(bm, r, m=Matrix.Identity(4), seg=20, rings=12):
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=r, matrix=m)


def cone(bm, r_bottom, r_top, z0, z1, m=Matrix.Identity(4), seg=18):
    """Truncated cone between heights z0 (bottom) and z1 (top)."""
    depth = z1 - z0
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r_bottom, radius2=r_top, depth=depth,
                          matrix=m @ T((0, 0, (z0 + z1) * 0.5)))


def torus(bm, R, r, m=Matrix.Identity(4), seg=24, tube=10):
    rows = []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        row = []
        for j in range(tube):
            b = 2 * math.pi * j / tube
            p = Vector(((R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a), r * math.sin(b)))
            row.append(bm.verts.new(m @ p))
        rows.append(row)
    for i in range(seg):
        for j in range(tube):
            bm.faces.new((rows[i][j], rows[(i + 1) % seg][j], rows[(i + 1) % seg][(j + 1) % tube], rows[i][(j + 1) % tube]))


PARTS = []


def part(name, pivot, build):
    bm = bmesh.new()
    build(bm)
    if "eye" not in name:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = True
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(MATS[name.split("__")[2]])
    ob = bpy.data.objects.new(name, me)
    ob.location = pivot
    scene.collection.objects.link(ob)
    PARTS.append(ob)
    return ob


# ---- torso, pelvis, head -----------------------------------------------------------------------
hips = Vector((0, 0, HIP_H))
part("Hips__pelvis__Body", hips, lambda bm: sphere(bm, 0.058, S(1.12, 0.86, 0.9)))


def torso(bm):
    flat = S(1.0, 0.76, 1.0)
    cone(bm, 0.050, 0.074, 0.0, TORSO - 0.045, flat)
    sphere(bm, 0.050, flat)
    sphere(bm, 0.074, flat @ T((0, 0, TORSO - 0.045)) @ S(1, 1, 0.75))
    for sx in (-1, 1):
        sphere(bm, 0.034, T((sx * SHOULDER_HALF, 0, TORSO - 0.035)), seg=14, rings=8)
        cone(bm, 0.03, 0.03, 0, SHOULDER_HALF - 0.04, T((sx * 0.04, 0, TORSO - 0.035)) @ Matrix.Rotation(sx * math.pi / 2, 4, 'Y'), seg=12)
    cone(bm, 0.030, 0.027, TORSO - 0.03, TORSO + NECK + 0.03, seg=12)


part("Spine__torso__Body", hips, torso)


def scarf(bm):
    torus(bm, 0.064, 0.040, T((0, 0.004, TORSO + 0.018)) @ S(1.18, 1.05, 0.85))
    torus(bm, 0.058, 0.034, T((0.004, 0.0, TORSO - 0.012)) @ Matrix.Rotation(math.radians(10), 4, 'Y') @ S(1.2, 1.08, 0.8))
    sphere(bm, 0.034, T((0.045, -0.058, TORSO - 0.004)) @ S(1.0, 0.8, 0.9), seg=14, rings=8)   # knot, front
    sphere(bm, 0.03, T((-0.02, 0.07, TORSO + 0.005)) @ S(1.2, 0.8, 0.8), seg=14, rings=8)       # where the tails leave, back


part("Spine__scarf__Scarf", hips, scarf)

head = hips + Vector((0, 0, TORSO + NECK + HEAD_R))
part("Head__skull__Body", head, lambda bm: sphere(bm, HEAD_R, seg=32, rings=20))


def eye(side):
    # outline on a flat sheet facing -Y (x across the face, z up), then wrapped onto the skull
    pts = [(-0.030, -0.014), (-0.031, -0.004), (-0.012, 0.004), (0.014, 0.016), (0.036, 0.027), (0.041, 0.020),
           (0.034, 0.002), (0.020, -0.012), (0.004, -0.019), (-0.014, -0.019)]
    cx, cz = side * 0.054, -0.010
    R = HEAD_R * 1.022
    K = 1.28   # eye size

    def wrap(x, z):
        v = Vector((cx + side * x * K, -HEAD_R, cz + z * K))
        return v.normalized() * R

    def build(bm):
        centre = bm.verts.new(wrap(0.004, 0.0))
        ring = [bm.verts.new(wrap(x, z)) for x, z in pts]
        for i in range(len(ring)):
            a, b, c = centre, ring[i], ring[(i + 1) % len(ring)]
            if (b.co - a.co).cross(c.co - a.co).dot(a.co) < 0:      # wind every triangle to face away from the skull
                b, c = c, b
            bm.faces.new((a, b, c))
    return build


part("Head__eyeL__Eye", head, eye(1))
part("Head__eyeR__Eye", head, eye(-1))


# ---- arms and legs (left = +X when facing -Y) --------------------------------------------------
def upper_arm(bm):
    cone(bm, 0.026, 0.028, -UPPER_ARM, 0.0, seg=14)
    sphere(bm, 0.027, T((0, 0, -UPPER_ARM)), seg=14, rings=8)


def fore_arm(bm):
    wrist = -(LOWER_ARM - 0.075)
    cone(bm, 0.043, 0.026, wrist, 0.0, seg=14)                      # flares into the glove
    cone(bm, 0.052, 0.052, wrist - 0.004, wrist + 0.030, seg=16)   # cuff
    sphere(bm, 1.0, T((0, -0.004, -(LOWER_ARM - 0.03))) @ S(0.043, 0.050, 0.058), seg=16, rings=10)   # mitt
    sphere(bm, 0.020, T((0, -0.044, -(LOWER_ARM - 0.048))), seg=10, rings=6)                         # thumb


def thigh(bm):
    cone(bm, 0.031, 0.038, -UPPER_LEG, 0.0, seg=14)
    sphere(bm, 0.038, seg=14, rings=8)
    sphere(bm, 0.031, T((0, 0, -UPPER_LEG)), seg=14, rings=8)


def shin(bm):
    cone(bm, 0.029, 0.031, -(LOWER_LEG - ANKLE), 0.0, seg=14)


def boot(bm):
    cone(bm, 0.060, 0.054, -0.03, 0.105, seg=18)                                  # shaft
    cone(bm, 0.068, 0.068, 0.088, 0.118, seg=18)                                  # cuff
    sphere(bm, 1.0, T((0, -0.058, -0.022)) @ S(0.066, 0.122, 0.046), seg=20, rings=12)   # foot
    sphere(bm, 1.0, T((0, -0.122, -0.016)) @ S(0.060, 0.064, 0.052), seg=16, rings=10)   # toe cap
    sphere(bm, 1.0, T((0, 0.014, -0.024)) @ S(0.060, 0.064, 0.044), seg=16, rings=10)    # heel
    cone(bm, 1.0, 1.0, -ANKLE, -ANKLE + 0.024, T((0, -0.056, 0)) @ S(0.070, 0.140, 1.0), seg=24)   # sole


for sx, tag in ((1, "L"), (-1, "R")):
    shoulder = hips + Vector((sx * SHOULDER_HALF, 0, TORSO - 0.035))
    part("ArmU%s__upper__Body" % tag, shoulder, upper_arm)
    part("ArmL%s__fore__Body" % tag, shoulder + Vector((0, 0, -UPPER_ARM)), fore_arm)
    hip = hips + Vector((sx * HIP_HALF, 0, 0))
    part("LegU%s__thigh__Body" % tag, hip, thigh)
    part("LegL%s__shin__Body" % tag, hip + Vector((0, 0, -UPPER_LEG)), shin)
    part("Foot%s__boot__Body" % tag, Vector((sx * HIP_HALF, 0, ANKLE)), boot)

verts = sum(len(o.data.vertices) for o in PARTS)
tris = sum(len(p.vertices) - 2 for o in PARTS for p in o.data.polygons)
print("NINJA parts=%d verts=%d tris=%d height=%.3f" % (len(PARTS), verts, tris, head.z + HEAD_R))

# ---- export ------------------------------------------------------------------------------------
if OUT_FBX:
    os.makedirs(os.path.dirname(OUT_FBX), exist_ok=True)
    for o in PARTS:
        o.select_set(True)
    bpy.context.view_layer.objects.active = PARTS[0]
    bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=False, mesh_smooth_type='FACE',
                             use_mesh_modifiers=True, bake_anim=False)
    print("NINJA exported", OUT_FBX)
if OUT_BLEND:
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)

# ---- preview render: front, three-quarter, side, back ------------------------------------------
if OUT_PNG:
    def tails(parent):
        # static scarf tails for the still image only (in the game they are simulated cloth strips)
        for k, (length, lift) in enumerate(((0.42, 0.10), (0.30, 0.02))):
            bm = bmesh.new()
            n = 10
            prev = None
            for i in range(n + 1):
                u = i / n
                c = Vector((-0.03 + 0.34 * length / 0.42 * u + 0.02 * k, 0.08 + 0.12 * u, TORSO + 0.01 + lift * math.sin(u * 2.6) - 0.05 * u * k))
                w = 0.035 * (1 - 0.45 * u)
                a, b = bm.verts.new(c + Vector((0, 0, w))), bm.verts.new(c - Vector((0, 0, w)))
                if prev:
                    bm.faces.new((prev[0], a, b, prev[1]))
                prev = (a, b)
            bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.008)
            me = bpy.data.meshes.new("tail")
            bm.to_mesh(me); bm.free()
            me.materials.append(MATS["Scarf"])
            ob = bpy.data.objects.new("Preview_tail", me)
            ob.location = hips
            ob.parent = parent
            scene.collection.objects.link(ob)

    for i, ang in enumerate((0, 40, 90, 180)):
        root = bpy.data.objects.new("Preview%d" % i, None)
        root.location = ((i - 1.5) * 0.85, 0, 0)
        root.rotation_euler = (0, 0, math.radians(ang))
        scene.collection.objects.link(root)
        for o in PARTS:
            c = o.copy()
            c.parent = root
            scene.collection.objects.link(c)
        tails(root)
    for o in PARTS:
        o.hide_render = True

    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 3.5
    cam.location = (0, -8, 0.62)
    cam.rotation_euler = (math.radians(90), 0, 0)
    scene.collection.objects.link(cam)
    scene.camera = cam

    def light(name, kind, loc, energy, color, rot=(0, 0, 0)):
        d = bpy.data.lights.new(name, kind)
        d.energy = energy
        d.color = color
        if kind == 'AREA':
            d.size = 3.0
        o = bpy.data.objects.new(name, d)
        o.location = loc
        o.rotation_euler = rot
        scene.collection.objects.link(o)

    light("Key", 'AREA', (-2.5, -4, 3.0), 500, (1, 1, 1), (math.radians(55), 0, math.radians(-30)))
    light("RimR", 'AREA', (4, 3, 2.0), 900, (0.55, 0.7, 1.0), (math.radians(-70), 0, math.radians(125)))
    light("RimL", 'AREA', (-4, 3, 1.5), 500, (1.0, 0.35, 0.3), (math.radians(-75), 0, math.radians(-125)))

    world = bpy.data.worlds.new("World")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.012, 0.016, 0.028, 1)
    scene.world = world

    floor = bmesh.new()
    bmesh.ops.create_grid(floor, x_segments=1, y_segments=1, size=6)
    fm = bpy.data.meshes.new("floor"); floor.to_mesh(fm); floor.free()
    fm.materials.append(material("Floor", (0.02, 0.025, 0.04), rough=0.25))
    scene.collection.objects.link(bpy.data.objects.new("Floor", fm))

    scene.render.resolution_x, scene.render.resolution_y = 1600, 720
    scene.render.image_settings.file_format = 'PNG'
    scene.render.filepath = OUT_PNG
    for engine in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT', 'BLENDER_WORKBENCH'):
        try:
            scene.render.engine = engine
            bpy.ops.render.render(write_still=True)
            print("NINJA rendered with", engine, OUT_PNG)
            break
        except Exception as e:
            print("render failed with", engine, e)
