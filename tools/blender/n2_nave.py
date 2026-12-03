# D-055-N2. Nave de bobinas propia, sin dependencias ni modelos externos.
# Blender 4.5: blender -b --factory-startup -P tools/blender/n2_nave.py -- [--solo-exportar]
# Todo se resuelve respecto a ESTE worktree, nunca respecto al proyecto principal.
# Conversión explícita: Unity (x,y,z) -> Blender (x,-z,y); yaw Unity -> giro Z Blender.
# Los FBX usan el mismo exportador -Z/Y del piloto; origen local (0,0,0), en la base.
import bpy
import math
import json
import sys
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/06_Models/Blender/N2"
BLEND = ROOT / "tools/blender/_blend"
RENDERS = ROOT / "QA_Salida/Codex/D-055/renders"
for directory in (OUT, BLEND, RENDERS):
    directory.mkdir(parents=True, exist_ok=True)

# Las claves son también los nombres exactos de ranura a remapear por Unity.
MATS = {
    "MB_N2_Acero": {"base_hex": "#3A3D44", "metalico": .7, "suavidad": .32},
    "MB_N2_Chapa": {"base_hex": "#454951", "metalico": .7, "suavidad": .28},
    "MB_N2_Grafito": {"base_hex": "#202329", "metalico": .5, "suavidad": .24},
    "MB_N2_Cobre": {"base_hex": "#9A5A2E", "metalico": .65, "suavidad": .25},
    "MB_N2_Herrajes": {"base_hex": "#787D85", "metalico": .7, "suavidad": .38},
    "MB_N2_Suelo": {"base_hex": "#34383D", "metalico": .55, "suavidad": .22},
    "MB_N2_Luminaria": {"base_hex": "#D4D1C9", "metalico": .05, "suavidad": .2,
                          "emision_hex": "#706D65"},
}
A, C, G, CU, H = ("MB_N2_Acero", "MB_N2_Chapa", "MB_N2_Grafito", "MB_N2_Cobre", "MB_N2_Herrajes")


def rgb(value):
    return tuple(int(value.lstrip("#")[i:i+2], 16) / 255 for i in (0, 2, 4))


def lineal(c):
    return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4


def material(name, spec):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    color = tuple(lineal(c) for c in rgb(spec["base_hex"])) + (1,)
    m.diffuse_color = color
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Metallic"].default_value = spec["metalico"]
    bsdf.inputs["Roughness"].default_value = 1 - spec["suavidad"]
    if "emision_hex" in spec:
        bsdf.inputs["Emission Color"].default_value = tuple(lineal(c) for c in rgb(spec["emision_hex"])) + (1,)
        bsdf.inputs["Emission Strength"].default_value = 1
    return m


def xyz(u):
    return (u[0], -u[2], u[1])


class Malla:
    """Primitivas en coordenadas Unity locales. Una malla por FBX, sin modificadores ocultos."""
    def __init__(self):
        self.vertices, self.faces, self.materiales = [], [], []

    def geometria(self, vertices, faces, mat):
        offset = len(self.vertices)
        self.vertices.extend(xyz(v) for v in vertices)
        self.faces.extend(tuple(offset + i for i in f) for f in faces)
        self.materiales.extend([list(MATS).index(mat)] * len(faces))

    def caja(self, centro, tam, mat):
        x, y, z = centro
        a, b, c = (v / 2 for v in tam)
        self.geometria([(x-a,y-b,z-c),(x+a,y-b,z-c),(x+a,y+b,z-c),(x-a,y+b,z-c),
                        (x-a,y-b,z+c),(x+a,y-b,z+c),(x+a,y+b,z+c),(x-a,y+b,z+c)],
                       [(3,2,1,0),(4,5,6,7),(0,1,5,4),(2,3,7,6),(1,2,6,5),(3,0,4,7)], mat)

    def cilindro(self, centro, radios, alto, mat, n=32):
        # Eje vertical; radios X/Z distintos permiten bobinas de pared de sólo 14 cm.
        x,y,z = centro
        rx, rz = radios
        vs = [(x + rx*math.cos(i*2*math.pi/n), y+h, z+rz*math.sin(i*2*math.pi/n))
              for h in (-alto/2, alto/2) for i in range(n)]
        fs = [tuple(range(n)), tuple(range(2*n-1,n-1,-1))]
        fs += [(i,i+n,(i+1)%n+n,(i+1)%n) for i in range(n)]
        self.geometria(vs, fs, mat)

    def barra(self, p, q, ancho, fondo, mat):
        # Barra diagonal en el plano X/Y; fondo sobre Z.
        p, q = Vector(p), Vector(q)
        d = (q-p).normalized()
        u = Vector((-d.y,d.x,0))*ancho/2
        v = Vector((0,0,fondo/2))
        self.geometria([tuple(t + a*u + b*v) for t in (p,q) for a,b in ((-1,-1),(1,-1),(1,1),(-1,1))],
                       [(3,2,1,0),(4,5,6,7),(0,1,5,4),(2,3,7,6),(1,2,6,5),(3,0,4,7)], mat)

    def anillo_vertical(self, centro, radio, ancho, profundidad, mat, n=48):
        # Devanado circular frontal: eje Z Unity, sin emisión ni señal de polaridad.
        x,y,z = centro
        vertices = [(x+r*math.cos(i*2*math.pi/n),y+r*math.sin(i*2*math.pi/n),z+d)
                    for d in (-profundidad/2,profundidad/2)
                    for r in (radio-ancho/2,radio+ancho/2) for i in range(n)]
        faces = []
        for i in range(n):
            j = (i+1)%n
            faces.extend([(i,j,n+j,n+i),(2*n+i,3*n+i,3*n+j,2*n+j),
                          (i,2*n+i,2*n+j,j),(n+i,n+j,3*n+j,3*n+i)])
        self.geometria(vertices,faces,mat)

    def objeto(self, nombre):
        mesh = bpy.data.meshes.new(nombre)
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.update()
        usados = sorted(set(self.materiales))
        remapeo = {global_id:local_id for local_id,global_id in enumerate(usados)}
        for indice in usados:
            mesh.materials.append(bpy.data.materials[list(MATS)[indice]])
        for polygon, index in zip(mesh.polygons, self.materiales):
            polygon.material_index = remapeo[index]
        obj = bpy.data.objects.new(nombre, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


def chapa():
    m = Malla()
    m.caja((0,3,.018),(3.98,6,.036),C)
    # Placas verticales, junta negra fina: otro ritmo que el panel claro horizontal.
    for x in (-1.95,-.66,.66,1.95):
        m.caja((x,3,.043),(.035,6,.014),G)
        for y in (.18,2.95,5.82):
            m.caja((x,y,.055),(.065,.065,.025),H)
    for y in (.12,5.88):
        m.caja((0,y,.053),(4,.09,.03),A)
    return m


def pilastra():
    m = Malla()
    m.caja((0,3,.06),(.14,6,.12),A)
    for x in (-.13,.13):
        m.caja((x,3,.1),(.06,6,.08),H)
    for y in (.15,1.9,3.65,5.7):
        m.caja((0,y,.08),(.38,.22,.12),G)
        for x in (-.12,.12):
            m.caja((x,y,.13),(.045,.06,.02),H)
    return m


def torre():
    m = Malla()
    # Monumento de pared: 3,4 x 5,8 m; TODO su relieve está entre 0 y 0,14 m.
    m.caja((0,2.9,.035),(3.15,5.75,.07),G)
    for y in (1.45,4.25):
        m.anillo_vertical((0,y,.08),1.36,.12,.08,A)
        for vuelta in range(9):
            m.anillo_vertical((0,y,.105),.2+.126*vuelta,.08,.05,CU)
        m.anillo_vertical((0,y,.105),.11,.1,.05,H,24)
        for sx in (-1,1):
            m.caja((sx*1.4,y,.12),(.25,.28,.04),H)
    for x in (-1.57,1.57):
        m.caja((x,2.9,.09),(.13,5.8,.10),A)
        for y in (.18,2.9,5.55):
            m.caja((x,y,.12),(.28,.2,.04),H)
    m.caja((0,5.72,.07),(2.0,.16,.12),G)
    return m


def cercha():
    m = Malla()
    for y in (.07,.9):
        for z in (-.17,.17):
            m.caja((0,y,z),(23.7,.12,.1),A)
    for z in (-.17,.17):
        for i in range(12):
            x = -11.8 + i*23.6/12
            m.barra((x,.13,z),(x+23.6/12,.84,z),.065,.065,H)
            m.barra((x,.84,z),(x+23.6/12,.13,z),.065,.065,A)
    return m


def grua():
    m = Malla()
    # Puente fijo sin rieles de juego. Base a 4,65; polipasto y gancho también por encima.
    for z in (-.72,.72):
        for y in (.42,1.12):
            m.caja((0,y,z),(23.7,.14,.48),H)
        m.caja((0,.77,z),(23.7,.62,.09),A)
        for i in range(15):
            m.caja((-11.4+i*1.63,.77,z),(.07,.6,.48),A)
    for x in (-11.1,11.1):
        m.caja((x,.8,0),(1.2,.6,2.45),G)
    # Carro descentrado: despeja el eje de paso y los haces de los estabilizadores.
    m.caja((5,.46,0),(2.5,.25,2.35),G)
    m.cilindro((5,.65,0),(.7,.7),.35,A)
    m.caja((5,.18,0),(.38,.32,.4),H)
    m.caja((4.86,.04,0),(.2,.08,.4),G)
    return m


def caseton():
    m = Malla()
    m.caja((0,.025,0),(3.95,.05,3.95),G)
    for x in (-1.94,1.94):
        m.caja((x,.055,0),(.05,.05,4),A)
    for z in (-1.94,1.94):
        m.caja((0,.055,z),(4,.05,.05),A)
    return m


def luminaria():
    m = Malla()
    m.caja((0,.13,0),(1.9,.26,.8),G)
    m.caja((0,.015,0),(1.65,.03,.58),"MB_N2_Luminaria")
    for x in (-.65,0,.65):
        m.caja((x,.01,0),(.045,.02,.6),H)
    return m


def bobina_suspendida():
    m = Malla()

    def disco(x, longitud, radio, mat):
        n = 32
        vertices = [(x+h,.65+radio*math.cos(i*2*math.pi/n),radio*math.sin(i*2*math.pi/n))
                    for h in (-longitud/2,longitud/2) for i in range(n)]
        faces = [tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
        faces += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
        m.geometria(vertices,faces,mat)

    # El volumen está exclusivamente en la franja alta: base colocada a y=4,55 m.
    # Protagonista visible sobre las coberturas desde las dos cámaras obligatorias de Z2.
    disco(0,3.45,.33,G)
    for x in (-1.72,1.72):
        disco(x,.14,.62,A)
        m.caja((x,1.31,0),(.15,.37,.13),H)
    for i in range(14):
        disco(-1.52+i*3.04/13,.15,.51,CU)
    for z in (-.39,.39):
        m.caja((0,.18,z),(3.6,.1,.1),A)
    return m


PIEZAS = {"Chapa": chapa, "Pilastra": pilastra, "TorreBobina": torre,
          "Cercha": cercha, "GruaPuente": grua, "Caseton": caseton, "Luminaria": luminaria,
          "BobinaSuspendida": bobina_suspendida}


def colocaciones():
    entries = []

    def add(pieza, nombre, pos, yaw=0, escala=(1,1,1), grupo="envolvente"):
        assert pos[2] >= 18.5
        entries.append(dict(fbx=f"Assets/06_Models/Blender/N2/N2_D055_{pieza}.fbx",
                            nombre=nombre, posicion=list(pos), rotacionY=yaw, escala=list(escala), grupo=grupo))

    for lado, x, yaw in (("Oeste",-11.99,90),("Este",11.99,-90)):
        # Primer módulo empieza en z=18,5: Z1 queda completamente intacta.
        for i in range(9):
            add("Chapa",f"Chapa_{lado}_{i}",(x,0,20.5+i*4),yaw)
        for i in range(10):
            add("Pilastra",f"Pilastra_{lado}_{i}",(x,0,18.7+i*4),yaw)
    # Norte: reservar x=-2..2 (salida); recubrir sólo las alas laterales.
    for x in (-10,-6,6,10):
        add("Chapa",f"Chapa_Norte_{x}",(x,0,55.99),180)
    for x in (-11.7,-8,-4.2,4.2,8,11.7):
        add("Pilastra",f"Pilastra_Norte_{x}",(x,0,55.99),180)
    for lado,x,yaw,zs in (("Oeste",-11.99,90,(26.5,46)),("Este",11.99,-90,(34.5,46))):
        for z in zs:
            add("TorreBobina",f"Torre_{lado}_{z}",(x,0,z),yaw,grupo="protagonistas")
    for x in (-7.5,7.5):
        add("TorreBobina",f"Torre_Norte_{x}",(x,0,55.99),180,grupo="protagonistas")
    for z in (20,32,41,53):
        add("Cercha",f"Cercha_{z}",(0,4.9,z),grupo="techo")
    for z in (27.5,46):
        add("GruaPuente",f"Puente_{z}",(0,4.65,z),grupo="protagonistas")
    for x,z in ((-4.3,26.5),(-4.3,35.6),(5.5,51.5)):
        add("BobinaSuspendida",f"BobinaSuspendida_{z}",(x,4.55,z),grupo="protagonistas")
    # Cubierta completa, elevada sobre los muros; no se convierte en superficie de juego.
    for x in (-10,-6,-2,2,6,10):
        for i in range(9):
            add("Caseton",f"Caseton_{x}_{i}",(x,6.03,20.5+4*i),grupo="techo")
    for z in (24,34,48):
        for x in (-8,8):
            add("Luminaria",f"Luminaria_{x}_{z}",(x,5.69,z),grupo="techo")
    return entries


def manifiesto(entries):
    return {
        "version": 1, "nivel": "N2", "base": "f230509",
        "conversion": "Unity (X,Y,Z) = Blender (X,Z,-Y). FBX -Z/Y, metros, yaw Unity = Z Blender. Los PNG se reflejan horizontalmente en composición para mostrar X derecha al mirar +Z, por el cambio de lateralidad Unity/Blender; no se modifica geometría ni cámaras.",
        "entradas": entries, "materiales": MATS,
        "envolvente": {
            "aplicar_automaticamente": False,
            "restriccion": "SOLO renderers íntegramente en z>=18.5; clonar material antes de asignar. Si una malla cruza Z1, omitir: no recolorear material compartido ni recortar geometría en este encargo.",
            "propuestas": [
                {"ruta": "Decoracion_F5-10/Muros/*", "material": C,
                 "nota": "Sustituir visual de panel claro y franjas cobre emisivas por acero. Mantener impactos y señalética de juego; sólo Z2/Z3."},
                {"ruta": "Entorno/Suelo/*", "material": "MB_N2_Suelo",
                 "nota": "Acero laminado mate; usar juntas/textura existentes si disponibles, sin geometría ni texturas descargadas. No tocar foso/rejillas ni renderers compartidos con Z1."},
                {"ruta": "Entorno/Paredes/Pared_*", "material": A,
                 "nota": "Sólo tramos que no abarquen Z1; norte se puede aplicar, laterales completos se omiten si son una única malla. Chapa FBX cubre sólo z>=18.5."},
                {"ruta": "Decoracion_F5-10/Pasarelas/*", "material": A,
                 "nota": "Validar ruta real manualmente; retirar acentos naranjas decorativos existentes en Z2/Z3, conservando señales auténticas."}
            ]
        },
        "luces": {
            "aplicar_automaticamente": False, "kelvin": 3500, "color_srgb_aproximado": "#FFC18D",
            "cenitales": [{"posicion": [x,5.6,z], "tipo": "Point", "intensidad_urp": 3.0,
                            "rango_m": 10, "sombras": False} for z in (24,34,48) for x in (-8,8)],
            "direccion_principal": {"intensidad_urp": .35, "kelvin": 3500, "sombras": True,
                                    "nota": "Reutilizar la direccional existente, no sumar otra. Evitar que el cambio global altere Z1: conservarla si no se puede aislar."},
            "ambiente": {"sky_hex": "#555962", "equator_hex": "#41444A", "ground_hex": "#29282A",
                         "nota": "Objetivo de relleno para Z2/Z3; no modificar RenderSettings global si perjudica D-053. Luz horneada/probes sólo por Claude."},
            "niebla": {"modo": "Linear", "color_hex": "#414247", "inicio_m": 32, "fin_m": 115,
                       "nota": "Opcional y muy leve: sin volúmenes ni partículas. Es global en Unity: requiere aprobación visual de D-053/Z1. Desactivar si pierde legibilidad la salida."},
            "posprocesado": {"tonemapping": "ACES", "temperatura": 10, "contraste": 10,
                              "vineta": .2, "bloom_umbral_min": 1},
            "advertencia": "Valores URP iniciales, no equivalentes a los W de Blender; ajustar con exposición real. No introducir emisión en cobre. El render no simula niebla ni postprocesado URP."
        },
        "sustitucion_piloto": "Retirar manualmente las 28 instancias D-054 de Z2/Z3 antes de evaluar; conservar las pasarelas y bobinas horizontales originales del nivel. El colocador sólo reemplaza Blender_N2, nunca busca ni borra otros grupos.",
    }


def exportar():
    resumen, objetos = {}, {}
    for pieza, fabrica in PIEZAS.items():
        nombre = "N2_D055_" + pieza
        obj = fabrica().objeto(nombre)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        # Origen ya es cero: no heredar el centro del primer componente del piloto.
        bpy.ops.export_scene.fbx(filepath=str(OUT/(nombre+".fbx")), use_selection=True,
            object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
            axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE",
            use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
        obj.data.calc_loop_triangles()
        resumen[pieza] = {"triangulos":len(obj.data.loop_triangles), "instancias":0}
        objetos[pieza] = obj
        obj.hide_render = True
        obj.hide_set(True)
    return resumen, objetos


def caja_mundo(nombre, pos, tam, mat):
    m = Malla()
    m.caja((0,0,0),tam,mat)
    obj = m.objeto(nombre)
    obj.location = xyz(pos)
    return obj


def material_proxy(obj, nombre):
    obj.data.materials.clear()
    obj.data.materials.append(bpy.data.materials[nombre])
    for face in obj.data.polygons:
        face.material_index = 0


def maqueta(objetos, entries):
    # Los proxies de juego NO se exportan: son contexto para probar composición.
    for name, color in (("MB_Proxy_Objetivo","#FF8C19"),("MB_Proxy_Peligro","#E62619"),
                        ("MB_Proxy_Manipulable","#198CFF"),("MB_Proxy_Claro","#C9CED6")):
        spec = {"base_hex":color,"metalico":0,"suavidad":.2}
        m = material(name,spec)
        # Malla usa índices de MATS, por lo que las señales se asignan después.
    for entry in entries:
        pieza = Path(entry["fbx"]).stem.removeprefix("N2_D055_")
        obj = objetos[pieza].copy()
        obj.name = entry["nombre"]
        bpy.context.scene.collection.objects.link(obj)
        obj.hide_render = False
        obj.hide_set(False)
        obj.location = xyz(entry["posicion"])
        obj.rotation_euler[2] = math.radians(entry["rotacionY"])
        sx,sy,sz = entry["escala"]
        obj.scale = (sx,sz,sy)
    # Suelo con hueco zigzag (su trazado exacto no fue facilitado; caja envolvente sí).
    for z0,z1,xmin in ((0,19,12),(19,23,8),(23,27,6),(27,32,8),(32,56,12)):
        caja_mundo("Suelo_Contexto",((-12+xmin)/2,-.1,(z0+z1)/2),(xmin+12,.2,z1-z0),"MB_N2_Suelo")
        if xmin < 12:
            o = caja_mundo("Foso_Contexto",((xmin+12)/2,-1.1,(z0+z1)/2),(12-xmin,.2,z1-z0),G)
            material_proxy(o,"MB_Proxy_Peligro")
    for name,pos,tam in (
        ("Pared_Oeste",(-12.5,3,28),(1,6,56)),("Pared_Este",(12.5,3,28),(1,6,56)),
        ("Pared_Sur",(0,3,-.5),(26,6,1)),("Pared_Norte",(0,3,56.5),(26,6,1)),
        ("Z1Z2_A",(-11.5,2,18),(1,4,.35)),("Z1Z2_C",(7,2,18),(10,4,.35)),
        ("Muro_Cobertura",(2,1.25,22),(6,2.5,.35)),("Pantalla_Z2",(-7,1.5,25),(.35,3,9)),
        ("Pantalla_Puesto",(-2,1.25,30.7),(8,2.5,.35)),
        ("G_Tabique_Oeste",(-6.75,3,38),(10.5,6,.4)),("G_Tabique_Este",(6.75,3,38),(10.5,6,.4)),
        ("Cobertura_Z3",(-8,1.25,49),(3,2.5,.4)),("Refugio_CP1",(-9.5,.5,40.5),(5,1,3)),
        ("Bandeja_Receptor",(0,.25,33.8),(3,.5,3)),("Iman",(0,1,36.5),(4,2,3)),
        ("Compuerta",(0,2,55.4),(4,4,.4))):
        o = caja_mundo(name,pos,tam,A)
        if name.startswith("Z1Z2"):
            material_proxy(o,"MB_Proxy_Claro")
        elif name == "Compuerta":
            material_proxy(o,"MB_Proxy_Peligro")
        elif name == "Iman":
            material_proxy(o,"MB_Proxy_Manipulable")
    # Rampa entre z29 y36, cota aproximada 0..2,5; mismos límites X de la asignación.
    m = Malla()
    m.geometria([(2,0,29),(5,0,29),(5,0,36),(2,0,36),(2,2.5,36),(5,2.5,36)],
               [(0,3,2,1),(0,1,5,4),(0,4,3),(1,2,5),(3,4,5,2)],A)
    m.objeto("Rampa_M5_Contexto")
    for x,z in ((-6,23),(-3,49)):
        o = caja_mundo("Estabilizador_Contexto",(x,.65,z),(.7,1.3,.7),A)
        m = Malla(); m.cilindro((0,3,0),(.1,.1),6,A,16)
        o = m.objeto("Columna_Luz_Contexto"); o.location = xyz((x,0,z))
        material_proxy(o,"MB_Proxy_Objetivo")
    for x in (-11.5,11.5):
        caja_mundo("Pasarela_Existente",(x,3.6,37),(.9,.15,37),A)
        for z in (28,47):
            # Bobina horizontal original simplificada, no añadida al manifiesto.
            m = Malla(); m.cilindro((0,0,0),(.325,.4),4,CU)
            o = m.objeto("Bobina_Horizontal_Existente")
            o.location = xyz((x,4.25,z)); o.rotation_euler[0] = math.pi/2
    # Sin cambio a Z1: únicamente proxy claro de su tramo lateral en la maqueta.
    for x in (-11.98,11.98):
        caja_mundo("Z1_Reservada_Referencia",(x,3,9),(.025,6,18),C)


def camara(nombre, posicion, destino, lente=24):
    data = bpy.data.cameras.new(nombre)
    obj = bpy.data.objects.new(nombre,data)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = xyz(posicion)
    obj.rotation_euler = (Vector(xyz(destino))-obj.location).to_track_quat("-Z","Y").to_euler()
    data.lens, data.clip_end = lente, 200
    return obj


def iluminar():
    scene = bpy.context.scene
    world = bpy.data.worlds.new("Relleno_Industrial")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (.28,.31,.36,1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = .85
    scene.world = world
    for z in (24,34,48):
        for x in (-8,8):
            data = bpy.data.lights.new(f"Cenital_{x}_{z}","AREA")
            data.energy, data.color, data.shape, data.size = 1250,(1,.78,.59),"DISK",5
            obj = bpy.data.objects.new(data.name,data)
            scene.collection.objects.link(obj); obj.location = xyz((x,5.6,z))
            # Área mira -Z local, ya apunta hacia el suelo Blender.
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1440,900
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.view_settings.exposure = .5
    scene.render.image_settings.file_format = "PNG"
    # La conversión de ejes del piloto conserva la lateralidad matemática Blender;
    # Unity mira +Z con X derecha. Reflejar sólo la imagen evita presentar la sala al revés.
    scene.use_nodes = True
    nodes = scene.node_tree.nodes
    nodes.clear()
    source = nodes.new("CompositorNodeRLayers")
    flip = nodes.new("CompositorNodeFlip"); flip.axis = "X"
    output = nodes.new("CompositorNodeComposite")
    scene.node_tree.links.new(source.outputs["Image"],flip.inputs["Image"])
    scene.node_tree.links.new(flip.outputs["Image"],output.inputs["Image"])


def validar(resumen, entries):
    total = 0
    for e in entries:
        pieza = Path(e["fbx"]).stem.removeprefix("N2_D055_")
        resumen[pieza]["instancias"] += 1
        # Verificación real de la malla transformada, no sólo del pivote.
        obj = bpy.data.objects[e["nombre"]]
        vs = [obj.matrix_world @ v.co for v in obj.data.vertices]
        zs = [-v.y for v in vs]
        assert min(zs) >= 18.5-1e-5, (e["nombre"],min(zs))
        ys = [v.z for v in vs]
        if min(ys) < 4.5:
            # Todas las piezas bajas deben estar dentro de la banda de 15 cm del muro.
            assert all(abs(v.x) >= 11.84-1e-5 or -v.y >= 55.84-1e-5 for v in vs), e["nombre"]
        assert max(zs) <= 56.001, e["nombre"]
    for stats in resumen.values():
        stats["triangulos_colocados"] = stats["triangulos"]*stats["instancias"]
        total += stats["triangulos_colocados"]
    assert total <= 150000, total
    return {"piezas":resumen,"instancias":len(entries),"triangulos_total":total,
            "validacion":"Malla transformada: Z>=18.5, decoración baja dentro de banda mural <=0.15m, total <=150000.",
            "proxies":"No exportados. Espesor de tabiques, altura Cobertura_Z3, rampa y zigzag del foso aproximados donde el encargo no da detalle. Sin enemigos, rejillas o HUD: requieren recorrido Unity."}


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1
    for name,spec in MATS.items():
        material(name,spec)
    resumen,objetos = exportar()
    entries = colocaciones()
    (OUT/"colocacion_N2.json").write_text(json.dumps(manifiesto(entries),ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    maqueta(objetos,entries)
    bpy.context.view_layer.update()
    stats = validar(resumen,entries)
    (RENDERS.parent/"geometria_N2.json").write_text(json.dumps(stats,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    iluminar()
    vistas = [
        ("01_entrada_Z2",(0,1.7,19),(0,1.7,39),20),
        ("02_centro_Z2",(-3,1.7,28),(-3,1.7,48),20),
        ("03_entrada_Z3",(0,1.7,39),(0,1.7,56),20),
        ("04_general_alta",(27,34,9),(0,0,37),38),
        ("05_paso_Z2",(5.8,1.7,32.5),(10,2.9,35),22),
    ]
    cams = [camara(*v) for v in vistas]
    bpy.context.scene.camera = cams[0]
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND/"D055_N2_nave.blend"))
    if "--solo-exportar" not in sys.argv:
        for cam in cams:
            # Corte arquitectónico sólo en vista alta: no falsear vistas de ojos.
            hidden = []
            if cam.name == "04_general_alta":
                hidden = [o for o in bpy.context.scene.objects if o.name.startswith(("Caseton_","Pared_Este","Chapa_Este","Pilastra_Este","Torre_Este"))]
            for o in hidden: o.hide_render = True
            bpy.context.scene.camera = cam
            bpy.context.scene.render.filepath = str(RENDERS/(cam.name+".png"))
            bpy.ops.render.render(write_still=True)
            for o in hidden: o.hide_render = False
    print("[D-055]",json.dumps(stats,ensure_ascii=False))


if __name__ == "__main__":
    main()
