# Builds the hero's katana and exports it for Unity.
#   blender -b -P make_sword.py -- <out.fbx> <-> <out.blend>
# The sword is modelled standing on its grip: the hand holds the origin, the blade runs up +Z,
# the cutting edge faces -Y. Parts are named Katana__piece__Material, like the ninja's parts.
import bpy, bmesh, math, os, sys

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT_FBX = os.path.abspath(argv[0]) if len(argv) > 0 else None
OUT_BLEND = os.path.abspath(argv[2]) if len(argv) > 2 else None

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
PARTS = []


def material(name, color):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1.0)
    return m


def add(name, bm, mat):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh); bm.free()
    o = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(o)
    o.data.materials.append(mat)
    PARTS.append(o)
    return o


STEEL = material("Steel", (0.86, 0.90, 0.96))
GOLD = material("Gold", (0.80, 0.60, 0.20))
WRAP = material("Wrap", (0.10, 0.05, 0.06))

# ---- blade: a gently curved single-edged strip that narrows into the point
LEN, WIDTH, THICK, BASE, CURVE = 0.62, 0.044, 0.011, 0.03, 0.045
bm = bmesh.new()
rings = []
N = 16
for i in range(N + 1):
    u = i / N
    z = BASE + LEN * u
    w = WIDTH * (1.0 if u < 0.8 else max(0.06, 1.0 - ((u - 0.8) / 0.2) ** 1.6))
    y0 = CURVE * u * u + (WIDTH - w) * 0.5          # the back stays a clean line while the edge sweeps up to the tip
    t = THICK * (1.0 if u < 0.8 else max(0.25, 1.0 - (u - 0.8) / 0.2))
    ring = [bm.verts.new((-t / 2, y0 + w / 2, z)), bm.verts.new((t / 2, y0 + w / 2, z)), bm.verts.new((t / 2, y0 - w * 0.12, z)),
            bm.verts.new((0.0, y0 - w / 2, z)), bm.verts.new((-t / 2, y0 - w * 0.12, z))]
    rings.append(ring)
for a, b in zip(rings[:-1], rings[1:]):
    for k in range(5):
        bm.faces.new((a[k], a[(k + 1) % 5], b[(k + 1) % 5], b[k]))
bm.faces.new(rings[0]); bm.faces.new(rings[-1])
add("Katana__blade__Steel", bm, STEEL)

# ---- guard, grip, pommel
def cylinder(name, mat, r, z0, z1, sx=1.0, seg=14):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=z1 - z0)
    for v in bm.verts:
        v.co.x *= sx
        v.co.z += (z0 + z1) / 2
    add(name, bm, mat)

cylinder("Katana__guard__Gold", GOLD, 0.047, 0.016, 0.030)
cylinder("Katana__grip__Wrap", WRAP, 0.017, -0.150, 0.016, 0.8)
cylinder("Katana__pommel__Gold", GOLD, 0.021, -0.163, -0.148, 0.8)

if OUT_FBX:
    os.makedirs(os.path.dirname(OUT_FBX), exist_ok=True)
    for o in bpy.data.objects: o.select_set(False)
    for o in PARTS: o.select_set(True)
    bpy.context.view_layer.objects.active = PARTS[0]
    bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=False, mesh_smooth_type='FACE',
                             use_mesh_modifiers=True, bake_anim=False)
    print("KATANA exported", OUT_FBX)
if OUT_BLEND:
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
