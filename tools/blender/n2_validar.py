# D-056/057-N2: ida/vuelta FBX y guardas geométricas, sin abrir Unity.
# blender -b --factory-startup --python-exit-code 1 -P tools/blender/n2_validar.py
import bpy
import bmesh
import json
import math
import sys
import importlib.util
import hashlib
from pathlib import Path
from mathutils import Vector, Matrix

ROOT = Path(__file__).resolve().parents[2]
sys.dont_write_bytecode = True
spec = importlib.util.spec_from_file_location("n2_caverna", ROOT/"tools/blender/n2_caverna.py")
kit = importlib.util.module_from_spec(spec)
spec.loader.exec_module(kit)

# X,Y,Z Unity. Se conservan las trece exclusiones de iteración 1. Las pieles
# ocupan sólo las caras exteriores/canto, nunca el volumen físico del tabique.
EXCLUSIONES = {
    "haz_estabilizador_Z2": [[-6.15,-5.85],[0,6],[22.85,23.15]],
    "haz_estabilizador_Z3": [[-3.15,-2.85],[0,6],[48.85,49.15]],
    "iman": [[-2,2],[0,4.5],[35,38]],
    "salida": [[-2,2],[0,4.5],[54,56]],
    "receptor": [[-1.5,1.5],[0,4.5],[32.3,35.3]],
    "rampa_M5": [[2,5],[0,4.5],[29,36]],
    "compuerta_y_senal": [[-2.25,2.25],[0,4.65],[53.0,53.72]],
    "tabique_Z2_Z3_oeste": [[-11.70,-1.5],[0,6],[37.8,38.2]],
    "tabique_Z2_Z3_este": [[1.5,11.70],[0,6],[37.8,38.2]],
    "muro_cobertura": [[-1,5],[0,2.5],[21.825,22.175]],
    "pantalla_Z2": [[-7.175,-6.825],[0,3],[20.5,29.5]],
    "pantalla_puesto": [[-6,2],[0,2.5],[30.525,30.875]],
    "cobertura_Z3": [[-9.5,-6.5],[0,2.5],[48.8,49.2]],
}


def limites(puntos):
    return [[min(v[i] for v in puntos), max(v[i] for v in puntos)] for i in range(3)]


def intersecta(a, b):
    return all(a[i][0] < b[i][1]-1e-4 and a[i][1] > b[i][0]+1e-4 for i in range(3))


def validar_region(puntos, grupo, pieza):
    """Por triángulo: la AABB del arco completo contiene un hueco vacío."""
    b=limites(puntos)
    assert b[2][0]>=18.5-1e-4 and b[2][1]<=56.0001, "Z1 o fuera de N2"
    suelo_min=-.1001 if grupo=="bloques_suelo" else -1e-4
    assert b[0][0]>=-12.0001 and b[0][1]<=12.0001 and b[1][0]>=suelo_min, "fuera de sala"
    if grupo=="techo":
        assert b[1][0]>6, "techo por debajo de 6m"
    elif grupo=="colgantes":
        assert pieza in ("ColgantesMagnetita","ColgantesFacetas","CrestaMagnetita"),"colgante desconocido"
        assert b[1][0]>=4.5, "colgante por debajo de 4.5m"
    elif grupo in ("formaciones_murales","bloques_suelo"):
        assert b[0][1]<=-11.4+1e-4 or b[0][0]>=11.4-1e-4,"relieve mural mayor de 0.6m"
        assert any(b[2][0]>=z0-1e-4 and b[2][1]<=z1+1e-4 for z0,z1 in kit.FRANJAS_LIBRES),"fuera de franjas libres"
        if grupo=="bloques_suelo": assert b[1][1]<=.4001,"bloque parece cobertura: mayor de 0.4m"
    elif grupo=="piel_tabique":
        assert pieza.startswith("Piel_") and pieza[5:] in kit.TABIQ,"piel no autorizada"
        pos,w,h,d,yaw,_=kit.TABIQ[pieza[5:]]
        dx,dz=(w/2,d/2) if yaw==0 else (d/2,w/2)
        caja=[[pos[0]-dx,pos[0]+dx],[0,h],[pos[2]-dz,pos[2]+dz]]
        assert all(b[i][0]>=caja[i][0]-(0 if i==1 else .08)-1e-4 and
                   b[i][1]<=caja[i][1]+.0801 for i in range(3)),"piel altera contorno mas de 0.08m"
        assert all(sum(max(caja[i][0]-v[i],0,v[i]-caja[i][1])**2 for i in range(3))<=.0801**2
                   for v in puntos),"esquina de piel supera 0.08m euclídeos"
        assert not intersecta(b,caja),"piel dentro del tabique físico"
    elif grupo=="marco_portal":
        assert pieza=="ArcoPortal" and b[2][0]>=52.9 and b[2][1]<=53.30, "marco fuera de banda"
        assert b[0][1]<=-2.25 or b[0][0]>=2.25 or b[1][0]>=4.65, "marco invade hueco/señal"
    elif grupo=="portal":
        assert pieza=="PortalPlano", "excepción sólo para plano exportado"
        assert b[0][0]>=-1.921 and b[0][1]<=1.921 and b[1][0]>=.079 and b[1][1]<=3.921, "plano fuera de hueco"
        assert all(abs(v.z-53.85)<1e-4 for v in puntos), "plano debe quedar detrás de compuerta"
    else:
        assert grupo in ("envolvente","restos"), "grupo desconocido"
        assert b[0][1]<=-11.70+1e-4 or b[0][0]>=11.70-1e-4 or b[2][0]>=55.70-1e-4, "fuera de banda mural 30cm"
    for nombre,volumen in EXCLUSIONES.items():
        assert not intersecta(b,volumen), nombre


def guardas_negativas():
    casos=[([Vector((11.8,0,18.49))]*3,"envolvente","MagnetitaA"),
           ([Vector((0,6,25))]*3,"techo","BovedaMagnetita"),
           ([Vector((0,3,53.2))]*3,"marco_portal","ArcoPortal"),
           ([Vector((0,1,36))]*3,"envolvente","MagnetitaA"),
           ([Vector((11.69,2,25))]*3,"envolvente","MagnetitaA"),
           ([Vector((0,2,53.5))]*3,"portal","PortalPlano"),
           ([Vector((8,4.49,25))]*3,"colgantes","ColgantesMagnetita"),
           ([Vector((11.39,2,24.5))]*3,"formaciones_murales","ContrafuerteMagnetita"),
           ([Vector((11.7,.41,24.5))]*3,"bloques_suelo","BloquesMagnetita"),
           ([Vector((11.7,2,30))]*3,"formaciones_murales","ContrafuerteMagnetita"),
           ([Vector((2,2,21.70))]*3,"piel_tabique","Piel_Muro_Cobertura"),
           ([Vector((2,2,22))]*3,"piel_tabique","Piel_Muro_Cobertura"),
           ([Vector((0,1,18))]*3,"piel_tabique","Piel_Z1Z2_A"),
           ([Vector((-6,5,23))]*3,"colgantes","ColgantesMagnetita"),
           ([Vector((5.07,2.57,22.24))]*3,"piel_tabique","Piel_Muro_Cobertura"),
           ([Vector((11.7,-.11,24.5))]*3,"bloques_suelo","BloquesMagnetita"),
           ([Vector((2.02,1,30.7))]*3,"piel_tabique","Piel_Pantalla_Puesto")]
    for puntos,grupo,pieza in casos:
        try: validar_region(puntos,grupo,pieza)
        except AssertionError: continue
        raise AssertionError(("guardia negativa no rechazó",grupo,pieza))
    return len(casos)


def main():
    manifest=json.loads((kit.OUT/"colocacion_N2.json").read_text(encoding="utf-8"))
    assert manifest["base"]=="19666b7"
    assert manifest["limites_visuales"]["colliders"] is False
    for ambiente in manifest["ambientes"].values():
        assert len(ambiente["luz"]["puntos"])<=4
        tonos=[manifest["materiales"][n] for n in ambiente["materiales"]]
        assert len({m["base_hex"] for m in tonos})>=3
        assert len({m["rugosidad"] for m in tonos})>=3
        assert all(abs(m["rugosidad"]+m["suavidad"]-1)<1e-6 for m in tonos)
    piezas,referencias,caras={}, {}, {}
    for nombre in kit.PIEZAS:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        for n,s in kit.MATS.items(): kit.material(n,s)
        original=kit.objeto_pieza(nombre)
        original.data.calc_loop_triangles()
        esperado_tris=len(original.data.loop_triangles)
        esperados=[v.co.copy() for v in original.data.vertices]
        bpy.data.objects.remove(original,do_unlink=True)
        bpy.ops.import_scene.fbx(filepath=str(kit.OUT/(kit.PREFIJO+nombre+".fbx")),use_anim=False)
        objetos=[o for o in bpy.context.scene.objects if o.type=="MESH"]
        assert len(objetos)==1,nombre
        obj=objetos[0]; bpy.context.view_layer.update()
        puntos=[obj.matrix_world@v.co for v in obj.data.vertices]
        obj.data.calc_loop_triangles()
        tris=[tuple(t.vertices) for t in obj.data.loop_triangles]
        assert len(tris)==esperado_tris,(nombre,len(tris),esperado_tris)
        a,b=limites(esperados),limites(puntos)
        error=max(abs(a[i][j]-b[i][j]) for i in range(3) for j in range(2))
        assert error<1e-4,(nombre,error)
        assert obj.location.length<1e-5,(nombre,tuple(obj.location))
        assert all(mat.name.removesuffix(".001") in kit.MATS for mat in obj.data.materials),nombre
        islas=0
        if nombre=="PortalPlano":
            assert len(tris)==2 and obj.data.uv_layers.active is not None
            assert all((obj.matrix_world.to_3x3()@poly.normal).y>.99 for poly in obj.data.polygons),"portal orientado hacia sala"
            uv=[v.uv for v in obj.data.uv_layers.active.data]
            assert max(v.x for v in uv)>.999 and min(v.x for v in uv)<.001
            assert max(v.y for v in uv)>.999 and min(v.y for v in uv)<.001
        else:
            bm=bmesh.new(); bm.from_mesh(obj.data)
            pendientes=set(bm.faces)
            while pendientes:
                primera=pendientes.pop(); faces,cola=[primera],[primera]
                while cola:
                    face=cola.pop()
                    for edge in face.edges:
                        assert len(edge.link_faces)==2,(nombre,"malla abierta/no manifold")
                        for vecina in edge.link_faces:
                            if vecina in pendientes:
                                pendientes.remove(vecina); faces.append(vecina); cola.append(vecina)
                volumen=0
                for face in faces:
                    vs=[v.co for v in face.verts]
                    for i in range(1,len(vs)-1): volumen+=vs[0].dot(vs[i].cross(vs[i+1]))/6
                assert volumen>1e-9,(nombre,"normales invertidas",volumen)
                islas+=1
            bm.free()
        referencias[nombre]=puntos; caras[nombre]=tris
        piezas[nombre]=dict(triangulos=len(tris),error_limites_m=error,limites_blender=b,
                            sha256_fbx=hashlib.sha256((kit.OUT/(kit.PREFIJO+nombre+".fbx")).read_bytes()).hexdigest(),
                            islas_cerradas_normales_correctas=islas,origen_blender=list(obj.location))
    total=0; limites_instancias={}; nombres=set()
    for e in manifest["entradas"]:
        assert e["nombre"] not in nombres; nombres.add(e["nombre"])
        assert e["posicion"][2]>=18.5
        assert all(math.isfinite(v) for v in e["posicion"]+e["escala"]+[e["rotacionY"]])
        assert all(v>0 for v in e["escala"])
        p=Path(e["fbx"]).stem.removeprefix(kit.PREFIJO)
        yaw=Matrix.Rotation(math.radians(e["rotacionY"]),4,"Z")
        sx,sy,sz=e["escala"]
        transform=Matrix.Translation(Vector(kit.xyz(e["posicion"])))@yaw@Matrix.Diagonal((sx,sz,sy,1))
        vs=[transform@v for v in referencias[p]]
        unity=[Vector((v.x,v.z,-v.y)) for v in vs]
        for tri in caras[p]:
            try: validar_region([unity[i] for i in tri],e["grupo"],p)
            except AssertionError as error: raise AssertionError((e["nombre"],str(error))) from error
        total+=piezas[p]["triangulos"]
        limites_instancias[e["nombre"]]=limites(unity)
    assert 60000<=total<=120000,total
    assert len({e["fbx"] for e in manifest["entradas"]})<len(nombres),"sin reutilización"
    assert len([e for e in manifest["entradas"] if e["grupo"]=="piel_tabique"])==6
    result=dict(resultado="PASA",piezas=piezas,instancias=len(nombres),triangulos_total=total,
        sha256_manifiesto=hashlib.sha256((kit.OUT/"colocacion_N2.json").read_bytes()).hexdigest(),
        pruebas_negativas_rechazadas=guardas_negativas(),exclusiones_verificadas=EXCLUSIONES,
        iteracion=2,objetivo_triangulos=[60000,120000],maximo_absoluto=150000,
        franjas_murales_libres_z=kit.FRANJAS_LIBRES,
        limites_instancias_unity=limites_instancias,
        alcance="FBX reimportados en Blender: escala/origen/normales/UV, triángulos transformados y exclusiones. No prueba importación Unity, LOS reales, foso/rejillas ni 1P/2P.")
    (kit.RENDERS.parent/"validacion_fbx_N2.json").write_text(json.dumps(result,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    print("[D-056] IDA/VUELTA PASA",total,"triángulos",len(nombres),"instancias")


if __name__=="__main__": main()
