import bpy
s = bpy.context.scene
for eng in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
    try:
        s.render.engine = eng; print("ENGINE", eng); break
    except Exception as e: print("no", eng)
print("EEVEE", [a for a in dir(s.eevee) if not a.startswith('_') and not callable(getattr(s.eevee, a))])
m = bpy.data.materials.new("x")
print("MAT", [a for a in dir(m) if 'cull' in a or 'shadow' in a or 'blend' in a or 'node' in a])
print("SCENE", [a for a in dir(s) if 'node' in a or 'compos' in a])
l = bpy.data.lights.new("s", 'SUN'); print("SUN", [a for a in dir(l) if not a.startswith('_') and ('shadow' in a or 'angle' in a)])
