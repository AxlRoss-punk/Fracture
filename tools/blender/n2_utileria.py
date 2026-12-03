# D-054 — Kit de utilería de N2 «Campo Magnético», modelado propio por script.
# Uso (Blender 4.5 LTS, sin interfaz):
#   blender -b --factory-startup -P tools/blender/n2_utileria.py -- <carpeta_salida>
# Genera un FBX por pieza (origen en el centro de la base, 1 unidad = 1 m, Y arriba en Unity)
# y un .blend de referencia. Sin cámaras, luces ni colliders: en Unity son mallas visuales.
# Los materiales llevan nombres fijos (MB_*) que Unity sustituye por materiales URP propios.
import bpy, bmesh, math, os, sys

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.abspath(argv[0] if argv else "Assets/06_Models/Blender/N2")
os.makedirs(OUT, exist_ok=True)
# Fuentes .blend fuera de Assets/ (evidencia de autoría, D-054 p. 1)
BLEND = os.path.join(os.path.dirname(os.path.abspath(__file__)), "_blend")
os.makedirs(BLEND, exist_ok=True)

# Paleta (guía F5-10 §2/§3 N2): cobre desaturado, sin emisión fuerte; acero oscuro.
PALETA = {
    "MB_Acero_Oscuro": (0.228, 0.239, 0.267, 0.70, 0.45),  # #3A3D44
    "MB_Grafito":      (0.078, 0.086, 0.102, 0.50, 0.60),  # #14161A
    "MB_Cobre":        (0.604, 0.353, 0.180, 0.85, 0.40),  # #9A5A2E
    "MB_Gris_Claro":   (0.549, 0.565, 0.600, 0.30, 0.55),  # #8C9099
    "MB_Pantalla":     (0.050, 0.090, 0.120, 0.00, 0.20),  # pantalla apagada; emisión débil en Unity
}


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(nombre):
    m = bpy.data.materials.get(nombre)
    if m:
        return m
    r, g, b, metal, rug = PALETA[nombre]
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (r, g, b, 1)
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = rug
    return m


def asignar(obj, nombre_mat):
    obj.data.materials.clear()
    obj.data.materials.append(material(nombre_mat))


def biselar(obj, ancho=0.02, segmentos=2):
    mod = obj.modifiers.new("Bisel", "BEVEL")
    mod.width = ancho
    mod.segments = segmentos
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(40)
    mod.harden_normals = True


def caja(nombre, tam, pos, mat, bisel=0.02):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos)
    o = bpy.context.active_object
    o.name = nombre
    o.scale = tam
    bpy.ops.object.transform_apply(scale=True)
    asignar(o, mat)
    if bisel:
        biselar(o, bisel)
    return o


def cilindro(nombre, radio, alto, pos, mat, lados=24, bisel=0.015, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=lados, radius=radio, depth=alto, location=pos, rotation=rot)
    o = bpy.context.active_object
    o.name = nombre
    asignar(o, mat)
    if bisel:
        biselar(o, bisel)
    return o


def toro(nombre, r_mayor, r_menor, pos, mat, seg=24, seg_menor=6):
    bpy.ops.mesh.primitive_torus_add(major_radius=r_mayor, minor_radius=r_menor, major_segments=seg,
                                     minor_segments=seg_menor, location=pos)
    o = bpy.context.active_object
    o.name = nombre
    asignar(o, mat)
    return o


def pernos(prefijo, radio_anillo, z, n, mat, r=0.035, h=0.04):
    objs = []
    for i in range(n):
        a = 2 * math.pi * i / n
        objs.append(cilindro(f"{prefijo}_{i}", r, h, (radio_anillo * math.cos(a), radio_anillo * math.sin(a), z),
                             mat, lados=6, bisel=0))
    return objs


def unir_y_exportar(nombre, objs):
    """Une las partes en una sola malla (un draw call por material), suaviza y exporta."""
    for o in objs:
        for m in list(o.modifiers):
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = nombre
    obj.data.name = nombre
    # Sombreado: suave por ángulo (las normales endurecidas del bisel se conservan)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    ruta = os.path.join(OUT, nombre + ".fbx")
    bpy.ops.export_scene.fbx(filepath=ruta, use_selection=True, object_types={"MESH"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False,
                             bake_anim=False, path_mode="STRIP")
    print(f"[D-054] {nombre}: {tris} triángulos -> {ruta}")
    return obj, tris


# ---------------------------------------------------------------- piezas
def bobina_industrial():
    """Bobina de 1,6 m de diámetro y 2,4 m de alto: zócalo, núcleo, devanados de cobre, mordazas y tapa."""
    p = []
    p.append(cilindro("Zocalo", 1.0, 0.25, (0, 0, 0.125), "MB_Grafito", lados=8, bisel=0.03))
    p.append(cilindro("Plato_Inf", 0.85, 0.12, (0, 0, 0.31), "MB_Acero_Oscuro", lados=32))
    p.append(cilindro("Nucleo", 0.42, 2.0, (0, 0, 1.3), "MB_Acero_Oscuro", lados=24, bisel=0))
    # Devanados: paquetes de cobre separados por discos aislantes
    z = 0.45
    for i in range(4):
        p.append(cilindro(f"Devanado_{i}", 0.72, 0.36, (0, 0, z + 0.18), "MB_Cobre", lados=32, bisel=0.02))
        for k in range(2):
            p.append(toro(f"Espira_{i}_{k}", 0.72, 0.025, (0, 0, z + 0.09 + 0.18 * k), "MB_Cobre"))
        z += 0.36
        if i < 3:
            p.append(cilindro(f"Separador_{i}", 0.78, 0.05, (0, 0, z + 0.025), "MB_Grafito", lados=32, bisel=0))
            z += 0.05
    p.append(cilindro("Plato_Sup", 0.85, 0.12, (0, 0, z + 0.06), "MB_Acero_Oscuro", lados=32))
    p.append(cilindro("Tapa", 0.5, 0.18, (0, 0, z + 0.21), "MB_Grafito", lados=16, bisel=0.02))
    p += pernos("Perno_Sup", 0.7, z + 0.14, 12, "MB_Gris_Claro")
    p += pernos("Perno_Inf", 0.7, 0.39, 12, "MB_Gris_Claro")
    # Cuatro mordazas verticales que sujetan los platos
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        x, y = 0.86 * math.cos(a), 0.86 * math.sin(a)
        m = caja(f"Mordaza_{i}", (0.10, 0.10, z - 0.2), (x, y, (z + 0.45) / 2), "MB_Acero_Oscuro", 0.015)
        m.rotation_euler[2] = a
        p.append(m)
    # Caja de bornes lateral con dos cables cortos
    p.append(caja("Bornes", (0.35, 0.25, 0.4), (0, -0.95, 0.55), "MB_Grafito", 0.02))
    for s in (-1, 1):
        p.append(cilindro(f"Cable_{s}", 0.04, 0.5, (0.08 * s, -0.95, 0.95), "MB_Grafito", lados=8, bisel=0))
    return unir_y_exportar("N2_Bobina_Industrial", p)


def viga_i(largo=4.0):
    """Viga en I de 4 m (eje X) con cartelas remachadas en los extremos."""
    p = []
    h, b, e = 0.4, 0.25, 0.03
    p.append(caja("Alma", (largo, e, h - 2 * e), (0, 0, h / 2), "MB_Acero_Oscuro", 0.005))
    p.append(caja("Ala_Inf", (largo, b, e), (0, 0, e / 2), "MB_Acero_Oscuro", 0.008))
    p.append(caja("Ala_Sup", (largo, b, e), (0, 0, h - e / 2), "MB_Acero_Oscuro", 0.008))
    for sx in (-1, 1):
        x = sx * (largo / 2 - 0.25)
        for sy in (-1, 1):
            p.append(caja(f"Cartela_{sx}_{sy}", (0.35, 0.012, h - 2 * e), (x, sy * 0.021, h / 2), "MB_Grafito", 0.004))
            for k in range(3):
                for j in range(2):
                    p.append(cilindro(f"Remache_{sx}_{sy}_{k}_{j}", 0.018, 0.02,
                                      (x - 0.1 + 0.1 * k, sy * 0.03, 0.12 + 0.16 * j), "MB_Gris_Claro",
                                      lados=6, bisel=0, rot=(math.pi / 2, 0, 0)))
    # Rigidizadores cada metro
    for i in range(1, int(largo)):
        x = -largo / 2 + i
        for sy in (-1, 1):
            p.append(caja(f"Rigid_{i}_{sy}", (0.015, b / 2 - e, h - 2 * e), (x, sy * (b / 4 + e / 4), h / 2),
                          "MB_Acero_Oscuro", 0))
    return unir_y_exportar("N2_Viga_I", p)


def consola_control():
    """Consola de control inclinada (1,4 × 0,8 × 1,1 m) con pantalla y diales."""
    p = []
    p.append(caja("Cuerpo", (1.4, 0.7, 0.85), (0, 0, 0.425), "MB_Acero_Oscuro", 0.03))
    p.append(caja("Zocalo", (1.44, 0.74, 0.08), (0, 0, 0.04), "MB_Grafito", 0.01))
    tablero = caja("Tablero", (1.4, 0.55, 0.06), (0, 0.05, 0.95), "MB_Grafito", 0.02)
    tablero.rotation_euler[0] = math.radians(-25)
    p.append(tablero)
    pant = caja("Pantalla", (0.7, 0.04, 0.42), (0, 0.27, 1.3), "MB_Grafito", 0.02)
    pant.rotation_euler[0] = math.radians(-10)
    p.append(pant)
    vidrio = caja("Vidrio", (0.62, 0.01, 0.34), (0, 0.245, 1.305), "MB_Pantalla", 0)
    vidrio.rotation_euler[0] = math.radians(-10)
    p.append(vidrio)
    p.append(caja("Mastil", (0.10, 0.08, 0.40), (0, 0.30, 1.0), "MB_Acero_Oscuro", 0.01))
    for i in range(4):
        d = cilindro(f"Dial_{i}", 0.05, 0.04, (-0.45 + 0.3 * i, -0.08, 0.99), "MB_Gris_Claro", lados=12, bisel=0.005,
                     rot=(math.radians(-25), 0, 0))
        p.append(d)
    for i in range(6):
        p.append(caja(f"Rejilla_{i}", (1.1, 0.01, 0.025), (0, -0.355, 0.2 + 0.06 * i), "MB_Grafito", 0))
    return unir_y_exportar("N2_Consola_Control", p)


def panel_remachado():
    """Placa de pared 2 × 2 m con marco y remaches (cara hacia -Y)."""
    p = []
    p.append(caja("Placa", (2.0, 0.06, 2.0), (0, 0, 1.0), "MB_Acero_Oscuro", 0.01))
    for z in (0.06, 1.94):
        p.append(caja(f"Marco_H_{z}", (2.0, 0.09, 0.12), (0, -0.015, z), "MB_Grafito", 0.01))
    for x in (-0.94, 0.94):
        p.append(caja(f"Marco_V_{x}", (0.12, 0.09, 2.0), (x, -0.015, 1.0), "MB_Grafito", 0.01))
    p.append(caja("Franja", (1.6, 0.075, 0.18), (0, -0.01, 1.35), "MB_Cobre", 0.008))
    for i in range(8):
        for z in (0.06, 1.94):
            p.append(cilindro(f"Rem_{i}_{z}", 0.022, 0.03, (-0.84 + 0.24 * i, -0.06, z), "MB_Gris_Claro", lados=6,
                              bisel=0, rot=(math.pi / 2, 0, 0)))
    return unir_y_exportar("N2_Panel_Remachado", p)


if __name__ == "__main__":
    resumen = []
    for fn in (bobina_industrial, viga_i, consola_control, panel_remachado):
        limpiar()
        _, t = fn()
        resumen.append((fn.__name__, t))
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND, fn.__name__ + ".blend"))
    print("[D-054] RESUMEN", resumen)
