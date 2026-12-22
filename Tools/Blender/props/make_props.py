# Builds the Little Ninja props.   blender -b -P Tools/Blender/props/make_props.py -- [all | Name,Name,...]
# 3D props are written to Assets/_Game/Models/, flat ones are rendered to Assets/_Game/Art/Sprites/.
# Building "all" also saves Tools/Blender/Props.blend with every model laid out in rows.
import sys, os
here = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, here)
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
import proplib
for module in ("props_objects", "props_level", "props_hazards", "props_scenery", "props_swords"):
    try: __import__(module)
    except ModuleNotFoundError as e:
        if module not in str(e): raise
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
names = argv[0].split(",") if argv and argv[0] != "all" else []
project = os.path.abspath(os.path.join(here, "..", "..", ".."))
proplib.run(os.path.join(project, "Assets", "_Game"), names, None if names else os.path.join(project, "Tools", "Blender", "Props.blend"))
