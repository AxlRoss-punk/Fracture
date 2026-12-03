# D-054 — Render de vista previa de los FBX de una carpeta (no forma parte del juego).
# blender -b --factory-startup -P tools/blender/vista_previa.py -- <carpeta_fbx> <salida.png>
import bpy, os, sys, math, glob
a = sys.argv[sys.argv.index("--") + 1:]
carpeta, salida = a[0], a[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
x = 0.0
for f in sorted(glob.glob(os.path.join(carpeta, "*.fbx"))):
    bpy.ops.import_scene.fbx(filepath=f)
    o = bpy.context.selected_objects[0]
    w = o.dimensions.x
    o.location.x = x + w / 2
    x += w + 0.8
bpy.ops.mesh.primitive_plane_add(size=60, location=(x / 2, 0, 0))
cx = x / 2
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
bpy.context.scene.collection.objects.link(cam)
cam.location = (cx, -9.5, 4.2)
cam.rotation_euler = (math.radians(72), 0, 0)
cam.data.lens = 28
bpy.context.scene.camera = cam
for pos, e, c in (((cx - 4, -6, 8), 900, (1, 0.85, 0.7)), ((cx + 6, 3, 5), 500, (0.7, 0.8, 1))):
    l = bpy.data.objects.new("L", bpy.data.lights.new("L", "AREA"))
    l.data.energy, l.data.color, l.data.size = e, c, 4
    l.location = pos
    l.rotation_euler = (math.radians(45), 0, math.radians(-20))
    bpy.context.scene.collection.objects.link(l)
w = bpy.data.worlds.new("W"); w.color = (0.03, 0.03, 0.035); bpy.context.scene.world = w
s = bpy.context.scene
s.render.engine = "BLENDER_EEVEE_NEXT"
s.render.resolution_x, s.render.resolution_y = 1600, 700
s.render.filepath = salida
bpy.ops.render.render(write_still=True)
print("[D-054] vista previa ->", salida)
