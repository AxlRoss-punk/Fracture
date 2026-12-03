# D-056/057-N2. Kit mineral propio, reproducible con Blender 4.5 en background.
# blender -b --factory-startup --python-exit-code 1 -P tools/blender/n2_caverna.py
# -- --solo-exportar omite renders; --vistas 01,03 permite iterar cámaras concretas.
# Se reutiliza la fábrica/exportación de D-055, nunca sus instancias industriales.
import bpy
import bmesh
import importlib.util
import json
import math
import random
import sys
from pathlib import Path
from mathutils import Vector

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location("n2_base", ROOT / "tools/blender/n2_nave.py")
base = importlib.util.module_from_spec(spec)
spec.loader.exec_module(base)
OUT, BLEND = base.OUT, base.BLEND
RENDERS = ROOT / "QA_Salida/Codex/D-056/renders"
RENDERS.mkdir(parents=True, exist_ok=True)
PREFIJO = "N2_D056_"
MATS = {
    "MB_N2_Magnetita": dict(base_hex="#3C3530", metalico=.08, suavidad=.09),
    "MB_N2_RocaOscura": dict(base_hex="#242323", metalico=.02, suavidad=.04),
    "MB_N2_Cresta": dict(base_hex="#665547", metalico=.10, suavidad=.16),
    "MB_N2_HierroMate": dict(base_hex="#785641", metalico=.18, suavidad=.07),
    "MB_N2_Faceta": dict(base_hex="#3B4654", metalico=.08, suavidad=.28),
    "MB_N2_FacetaSombra": dict(base_hex="#242B36", metalico=.03, suavidad=.12),
    "MB_N2_Grieta": dict(base_hex="#23202B", metalico=0, suavidad=.05),
    "MB_N2_SueloRoca": dict(base_hex="#414746", metalico=.02, suavidad=.08),
    "MB_N2_RestoAcero": dict(base_hex="#424747", metalico=.45, suavidad=.18),
    "MB_N2_Portal": dict(base_hex="#6B4FA0", metalico=0, suavidad=.12,
                         emision_hex="#6B4FA0", emision_intensidad=1.25),
}
MAG, OSC, CRE, FE, FAC, SOM, GRI, SUE, ACE, POR = MATS
CLARA = "MB_N2_FacetaClara"
MATS[CLARA] = dict(base_hex="#5F6978", metalico=.12, suavidad=.38)
for receta in MATS.values(): receta["rugosidad"] = round(1-receta["suavidad"], 3)

# Propuesta única compartida entre manifiesto y maqueta. W Cycles y URP son
# magnitudes diferentes; se documentan ambos puntos de partida, sin equivalencia.
AMBIENTES = {
    "Z2": dict(materiales=[OSC,MAG,CRE,FE],
        luz=dict(color_hex="#E5D5C1", intensidad_urp_inicial=2.8, potencia_cycles_w=1400,
            rango_m=14, radio_fuente_m=.65, sombras=True,
            puntos=[[3,4.2,19.6],[-2.5,4.9,28],[-8,5.6,32.8],[7,5.8,35.2]]),
        niebla=dict(modo="Linear",color_hex="#403832",inicio_m=25,fin_m=115,densidad_cycles_m_1=.002)),
    "Z3": dict(materiales=[SOM,FAC,CLARA],
        luz=dict(color_hex="#DBDEE5", intensidad_urp_inicial=3.0, potencia_cycles_w=1600,
            rango_m=14, radio_fuente_m=.8, sombras=True,
            puntos=[[-8,5.8,41.5],[8,6.1,44],[-6,6.2,51.5],[6,5.8,53]]),
        niebla=dict(modo="Linear",color_hex="#343D4C",inicio_m=29,fin_m=125,densidad_cycles_m_1=.002)),
}
# Sólo franjas murales sin ninguna exclusión de juego. No se declara libre el
# resto del perímetro. Las rutas interiores quedan fuera de estas AABB.
FRANJAS_LIBRES = [(19.05,20.15),(24.0,25.8),(32.0,33.8),
                  (39.5,41.1),(44.0,45.6),(51.0,52.6),(54.6,55.95)]
TABIQ = {
    "Muro_Cobertura": ((2,0,22),6,2.5,.35,0,False),
    "Pantalla_Z2": ((-7,0,25),9,3,.35,90,False),
    "Pantalla_Puesto": ((-2,0,30.7),8,2.5,.35,0,False),
    # Retraer 60 cm el extremo junto al imán: no revestir su volumen protegido.
    "G_Tabique_Oeste": ((-6.9,0,38),9.6,6,.4,0,True),
    "G_Tabique_Este": ((6.9,0,38),9.6,6,.4,0,True),
    "Cobertura_Z3": ((-8,0,49),3,2.5,.4,0,True),
}
# Malla y maqueta de D-055 consultan este catálogo; los proxies no se exportan.
base.MATS = MATS
base.A, base.C, base.G, base.CU, base.H = ACE, MAG, OSC, ACE, FE
Malla, xyz, material = base.Malla, base.xyz, base.material


def solido_superficie(puntos, caras, eje, fondo, materiales, m=None):
    """Cierra una superficie triangulada, conservando todas las aristas del borde."""
    if m is None: m = Malla()
    n = len(puntos)
    atras = [tuple(fondo if k == eje else p[k] for k in range(3)) for p in puntos]
    vertices = puntos + atras
    caras_totales = list(caras) + [tuple(n+i for i in reversed(f)) for f in caras]
    edges = {}
    for f in caras:
        for a, b in zip(f, f[1:]+f[:1]):
            key = tuple(sorted((a,b)))
            edges[key] = edges.get(key, []) + [(a,b)]
    for pares in edges.values():
        if len(pares) == 1:
            a,b = pares[0]
            caras_totales.append((a,n+a,n+b,b))
    # Cada cara puede llevar un tono mate distinto: no depende de un shader de Blender.
    for i, face in enumerate(caras_totales):
        m.geometria([vertices[j] for j in face], [tuple(range(len(face)))], materiales[i % len(materiales)])
    # Soldar en objeto() evita duplicar vértices entre caras.
    return m


def pared(seed=21, facetada=False):
    """Placas de roca Voronoi convexas, no una rejilla de paneles triangulares."""
    rng = random.Random(seed)
    nx,ny=(3,3) if facetada else (12,14)
    alto=7.0  # solape sobre techo irregular: no se ve skybox en la junta alta.
    semillas=[(-3.25+6.5*(i+rng.uniform(.14,.86))/nx,
               alto*(j+rng.uniform(.14,.86))/ny) for j in range(ny) for i in range(nx)]
    m=Malla(); m.caja((0,alto/2,.008),(6.5,alto,.016),OSC)
    for cx,cy in semillas:
        poly=[(-3.25,0),(3.25,0),(3.25,alto),(-3.25,alto)]
        for qx,qy in semillas:
            if (cx,cy)==(qx,qy): continue
            nxp,nyp=qx-cx,qy-cy; d=(qx*qx+qy*qy-cx*cx-cy*cy)/2
            clipped=[]
            for p,q in zip(poly,poly[1:]+poly[:1]):
                dp=p[0]*nxp+p[1]*nyp-d; dq=q[0]*nxp+q[1]*nyp-d
                if dp<=0: clipped.append(p)
                if (dp<0<dq) or (dq<0<dp):
                    t=dp/(dp-dq); clipped.append((p[0]+t*(q[0]-p[0]),p[1]+t*(q[1]-p[1])))
            poly=clipped
        n=len(poly); inset=.008 if facetada else .016
        anillo=[(x+(cx-x)*inset,y+(cy-y)*inset,rng.uniform(.045,.10)) for x,y in poly]
        vs=anillo+[(cx,cy,rng.uniform(.22,.29))]+[(x,y,.016) for x,y,z in anillo]
        tono=rng.choices([FAC,SOM,CLARA],[6,3,1])[0] if facetada else rng.choices([MAG,OSC,CRE],[7,2,1])[0]
        for i in range(n):
            # Parches planos en las crestas: vetas de hierro fragmentadas sin varillas.
            mat=FE if not facetada and rng.random()<.065 else tono
            m.geometria([vs[i],vs[(i+1)%n],vs[n]],[(0,1,2)],mat)
        fs=[tuple(range(n+1,2*n+1))]
        fs += [(i,(i+1)%n,(i+1)%n+n+1,i+n+1) for i in range(n)]
        m.geometria(vs,fs,tono)
    return m


def techo_magnetita():
    rng = random.Random(46)
    nx, nz = 12,5
    puntos=[]
    for j in range(nz+1):
        for i in range(nx+1):
            x = -12+24*i/nx; z=6.5*j/nz
            if 0 < i < nx and 0 < j < nz: x += rng.uniform(-.6,.6)
            if 0 < j < nz: z += rng.uniform(-.35,.35)
            y = .22+2.35*(1-abs(x)/12)+rng.uniform(-.16,.48)
            if j in (0,nz): y=.22+2.35*(1-abs(x)/12)+.16*math.sin(i*1.9)
            puntos.append((x,y,z))
    caras=[]
    for j in range(nz):
        for i in range(nx):
            a=j*(nx+1)+i; b=a+1; c=a+nx+2; d=a+nx+1
            caras.extend([(a,b,c),(a,c,d)] if (i+j)%2 else [(a,b,d),(b,c,d)])
    return solido_superficie(puntos,caras,1,3.5,[MAG,MAG,MAG,OSC,MAG])


def techo_radial():
    # Dos anillos irregulares convergen en la salida (x0,z15.5 local).
    # El borde rectangular cierra toda Z3: nunca se ve cielo sobre un techo físico.
    borde=[(-12,0),(-8,0),(-3,0),(3,0),(8,0),(12,0),(12,5),(12,11),
           (12,18),(6,18),(0,18),(-6,18),(-12,18),(-12,11),(-12,5)]
    centro=(0,15.5)
    puntos=[]
    rng=random.Random(57)
    for t in (1,.52):
        for x,z in borde:
            px=centro[0]+t*(x-centro[0]); pz=centro[1]+t*(z-centro[1])
            y=.12+rng.uniform(0,.45) if t==1 else 1.8+rng.uniform(-.65,.85)
            puntos.append((px,y,pz))
    n=len(borde); puntos.append((0,2.75,15.5))
    caras=[]
    for i in range(n):
        j=(i+1)%n
        caras += [(i,j,n+j),(i,n+j,n+i),(n+i,n+j,2*n)]
    return solido_superficie(puntos,caras,1,3.6,[FAC,FAC,FAC,SOM,FAC,FAC])


def costura():
    # Fractura alta, sin luz ni partículas: banda dentada transversal sobre y6.
    puntos=[]
    rng=random.Random(56)
    for z in (0,.55):
        for i in range(17):
            x=-12+1.5*i
            puntos.append((x,rng.uniform(0,.14),z+rng.uniform(0,.16)))
    caras=[]
    for i in range(16): caras += [(i,i+1,18+i),(i,18+i,17+i)]
    return solido_superficie(puntos,caras,1,.20,[GRI,OSC,GRI,GRI])


def fisura_mural():
    m=Malla()
    for p,q in (((-.18,.08,.286),(.12,2,.286)),((.12,2,.286),(-.05,3.8,.286)),
                ((-.05,3.8,.286),(.17,6.3,.286))):
        m.barra(p,q,.12,.018,GRI)
    return m


def arco_portal():
    m=Malla()
    # Tres cuerpos cerrados, contorno interior limpio x+-2.25 hasta y4.70.
    # Separación de 25 cm respecto a compuerta y margen para su señal roja.
    for signo in (-1,1):
        contorno=[(2.30,0),(3.38,0),(3.64,1.05),(3.27,2.25),(3.72,3.4),
                  (3.20,4.62),(2.72,5.28),(2.30,4.74),(2.47,3.43),(2.27,2.04)]
        puntos=[(signo*x,y,-.18+random.Random(60+i).uniform(-.06,.04)) for i,(x,y) in enumerate(contorno)]
        puntos += [(signo*x,y,.02) for x,y in contorno]
        n=len(contorno)
        puntos.append((signo*2.95,2.7,-.31))
        caras=[(i,(i+1)%n,2*n) for i in range(n)]+[tuple(range(n,2*n))]
        caras += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
        m.geometria(puntos,caras,FAC)
    # Dintel facetado; todo por encima de y4.72, sin una punta en el hueco.
    puntos=[(-2.75,4.78,-.22),(0,4.72,-.30),(2.75,4.78,-.22),
            (-3.15,5.30,-.10),(-1.2,5.95,-.12),(1.5,5.70,-.08),(3.15,5.28,-.10),
            (-2.75,4.78,.02),(0,4.72,.02),(2.75,4.78,.02),
            (-3.15,5.30,.02),(-1.2,5.95,.02),(1.5,5.70,.02),(3.15,5.28,.02)]
    caras=[(0,1,4),(1,5,4),(1,2,5),(2,6,5),(0,4,3),
           (7,11,8),(8,11,12),(8,12,9),(9,12,13),(7,10,11),
           (0,7,8,1),(1,8,9,2),(2,9,13,6),(6,13,12,5),
           (5,12,11,4),(4,11,10,3),(3,10,7,0)]
    m.geometria(puntos,caras,FAC)
    return m


def portal_plano():
    m=Malla()
    m.geometria([(-1.92,.08,0),(1.92,.08,0),(1.92,3.92,0),(-1.92,3.92,0)],
                [(3,2,1,0)],POR)
    return m


def resto():
    # Fragmento de pilastra de D-055: secundario e incrustado en la banda mural.
    m=Malla()
    m.caja((0,1.1,.09),(.15,2.2,.10),ACE)
    m.barra((-.10,.12,.13),(.36,1.68,.13),.08,.06,ACE)
    for y in (.22,1.0,1.88): m.caja((0,y,.16),(.3,.12,.04),ACE)
    return m


def mineral(m, centro, radios, perfil, seed, tonos, lados=10):
    """Roca cerrada de anillos quebrados, con facetas y cambios de silueta reales.

    Coordenadas Unity locales; perfil contiene (altura normalizada, radio).
    Nunca se usa displacement de shader para fingir el volumen.
    """
    rng=random.Random(seed); vs=[]
    angulos=[2*math.pi*i/lados+rng.uniform(-.12,.12) for i in range(lados)]
    nervios=[rng.uniform(.78,1) for _ in angulos]
    for j,(h,r) in enumerate(perfil):
        for i,a in enumerate(angulos):
            ruido=rng.uniform(.92,1) if lados>7 else 1
            radio=r*nervios[i]*ruido
            vs.append((centro[0]+radios[0]*radio*math.cos(a),
                       centro[1]+radios[1]*h,
                       centro[2]+radios[2]*radio*math.sin(a)))
    fs=[tuple(reversed(range(lados)))]
    for j in range(len(perfil)-1):
        for i in range(lados):
            a=j*lados+i; b=j*lados+(i+1)%lados
            fs.append((a,b,b+lados,a+lados))
    fs.append(tuple(range((len(perfil)-1)*lados,len(perfil)*lados)))
    bandas=[rng.choices(tonos,[6]+[1]*(len(tonos)-1))[0] for _ in angulos]
    for i,f in enumerate(fs):
        m.geometria([vs[k] for k in f],[tuple(range(len(f)))],bandas[(i-1)%lados])


def colgantes(facetado=False):
    m=Malla(); rng=random.Random(289 if facetado else 219)
    cantidad=9 if facetado else 15
    for i in range(cantidad):
        x=rng.uniform(-2.6,2.6); z=rng.uniform(-1.5,1.5)
        if facetado:
            # Hojas minerales anchas: grandes planos, nada de agujas emisivas.
            perfil=[(0,.07),(.25,.55),(.65,.9),(1,1)]
            mineral(m,(x,rng.uniform(0,.6),z),(.8,3.2,.32),perfil,
                    900+i,[FAC,SOM,CLARA],6)
        else:
            perfil=[(j/10, .025+.975*(j/10)**.65) for j in range(11)]
            mineral(m,(x,rng.uniform(0,.65),z),(rng.uniform(.25,.62),3.15,rng.uniform(.26,.55)),
                    perfil,500+i,[MAG,OSC,CRE,FE],12)
    return m


def contrafuerte(facetado=False):
    m=Malla()
    for i,(x,alto) in enumerate(((-.46,5.5),(.22,6.7),(.65,4.7))):
        mineral(m,(x,0,.29),(.7,alto,.285),
                [(0,.8),(.14,1),(.40,.65),(.70,.85),(1,.35)],
                701+i,[FAC,SOM,CLARA] if facetado else [MAG,OSC,CRE,FE],7 if facetado else 13)
    return m


def cresta_colgante():
    m=Malla()
    for i,x in enumerate((-1.4,-.2,.9)):
        mineral(m,(x,.25*i,-.2+.2*i),(1.4,3.0,.58),
                [(0,.3),(.2,.65),(.45,.92),(.7,.85),(1,1)],
                1120+i,[MAG,OSC,CRE],10)
    return m


def bloques(facetado=False):
    m=Malla()
    for i,x in enumerate((-.58,.07,.62)):
        mineral(m,(x,-.10,.29),(.62,.48-i*.045,.285),
                [(0,.88),(.20,1),(.65,.85),(1,.38)],
                801+i,[FAC,SOM,CLARA] if facetado else [MAG,OSC,CRE],7 if facetado else 11)
    return m


def esquina(facetado=False):
    m=Malla()
    for i,(x,h) in enumerate(((-.85,3.7),(-.32,5.4),(.34,4.6),(.9,2.9))):
        mineral(m,(x,0,.29),(.67,h,.285),[(0,.95),(.18,1),(.75,.7),(1,.08)],
                1000+i,[FAC,SOM,CLARA] if facetado else [MAG,CRE,FE],6 if facetado else 12)
    return m


def piel(nombre):
    """Dos caras y canto superior; relieve real 6–72 mm, sin tocar el collider.

    Las caras conservan el rectángulo existente. La fractura a z38 tiene cara
    parda hacia Z2 y cara azul gris hacia Z3. El extremo próximo al imán se omite.
    """
    _,w,h,d,_,frio=TABIQ[nombre]
    m=Malla(); rng=random.Random(344+int(w*100))
    nx,ny=math.ceil(w/.17),math.ceil(h/.17)
    for signo in (-1,1):
        cara_fria=frio and not (nombre.startswith("G_Tabique") and signo<0)
        tonos,pesos=([FAC,SOM,CLARA],[8,4,1]) if cara_fria else ([MAG,OSC,CRE,FE],[14,3,2,1])
        semillas=[(rng.uniform(-w/2,w/2),rng.uniform(0,h),
                   rng.choices(tonos,pesos)[0])
                  for _ in range(max(12,int(w*h/ .35)))]
        def tono_en(x,y):
            return min(semillas,key=lambda s:(s[0]-x)**2+(s[1]-y)**2)[2]
        vs=[]
        for j in range(ny+1):
            for i in range(nx+1):
                # Redes desalineadas y aristas rotas: no cuadrícula robótica.
                x=-w/2+w*i/nx; y=h*j/ny
                if 0<i<nx: x+=rng.uniform(-.035,.035)
                if 0<j<ny: y+=rng.uniform(-.035,.035)
                distancias=sorted((s[0]-x)**2+(s[1]-y)**2 for s in semillas)
                # Cresta convexa por placa, valle en la unión Voronoi. El
                # color acompaña ese mismo volumen; no es un estampado plano.
                relieve=.010+.058*(1-math.sqrt(distancias[0]/max(distancias[1],1e-8)))+rng.uniform(-.002,.002)
                vs.append((x,y,signo*(d/2+relieve)))
        fs=[]
        for j in range(ny):
            for i in range(nx):
                a=j*(nx+1)+i; b=a+1; c=a+nx+2; e=a+nx+1
                fs += [(a,b,c),(a,c,e)] if rng.random()<.5 else [(a,b,e),(b,c,e)]
        # Grupos de caras con la misma roca, no confeti de tonos por triángulo.
        mats=[tono_en(sum(vs[i][0] for i in f)/3,sum(vs[i][1] for i in f)/3) for f in fs]
        solido_superficie(vs,fs,2,signo*(d/2+.001),mats,m)
    # Canto superior cerrado: no cubre rótulos ni cambia la altura >72 mm.
    pts=[]
    for z in (-d/2-.072,d/2+.072):
        # El ángulo superior también queda a distancia euclídea <80 mm del
        # collider: no sumar 72 mm horizontal y 68 mm vertical en la esquina.
        pts.extend([(-w/2+w*i/nx,h+rng.uniform(.012,.032),z) for i in range(nx+1)])
    fs=[(i,i+1,nx+2+i,nx+1+i) for i in range(nx)]
    solido_superficie(pts,fs,1,h+.002,[tono_en(-w/2+w*(i+.5)/nx,h) for i in range(nx)],m)
    if not nombre.startswith("G_Tabique"):
        for signo in (-1,1):
            if nombre=="Pantalla_Puesto" and signo==1: continue  # rampa M5 toca este canto
            vs=[]
            for z in (-d/2,d/2):
                vs.extend([(signo*(w/2+rng.uniform(.015,.06)),h*j/ny,z) for j in range(ny+1)])
            fs=[(j,j+1,ny+2+j,ny+1+j) for j in range(ny)]
            solido_superficie(vs,fs,0,signo*(w/2+.001),[tono_en(signo*w/2,h*(i+.5)/ny) for i in range(ny)],m)
    return m


PIEZAS={"MagnetitaA":pared,"MagnetitaB":lambda:pared(63),
        "Faceta":lambda:pared(57,True),"BovedaMagnetita":techo_magnetita,
        "BovedaRadial":techo_radial,"CosturaFractura":costura,
        "FisuraMural":fisura_mural,"ArcoPortal":arco_portal,
        "PortalPlano":portal_plano,"RestoViga":resto}
PIEZAS.update(ColgantesMagnetita=colgantes,ColgantesFacetas=lambda:colgantes(True),
              ContrafuerteMagnetita=contrafuerte,ContrafuerteFacetas=lambda:contrafuerte(True),
              BloquesMagnetita=bloques,BloquesFacetas=lambda:bloques(True),
              EsquinaMagnetita=esquina,EsquinaFacetas=lambda:esquina(True))
PIEZAS["CrestaMagnetita"]=cresta_colgante
for nombre in TABIQ:
    PIEZAS["Piel_"+nombre]=lambda nombre=nombre:piel(nombre)


def objeto_pieza(nombre):
    obj=PIEZAS[nombre]().objeto(PREFIJO+nombre)
    bm=bmesh.new(); bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.000001)
    if nombre != "PortalPlano": bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(obj.data); bm.free(); obj.data.update()
    if nombre == "PortalPlano":
        uv=obj.data.uv_layers.new(name="UVMap")
        for poly in obj.data.polygons:
            for li in poly.loop_indices:
                v=obj.data.vertices[obj.data.loops[li].vertex_index].co
                uv.data[li].uv=((v.x+1.92)/3.84,(v.z-.08)/3.84)
    return obj


def colocaciones():
    entries=[]
    def add(p,n,pos,yaw=0,esc=(1,1,1),grupo="envolvente"):
        entries.append(dict(fbx=f"Assets/06_Models/Blender/N2/{PREFIJO}{p}.fbx",
                            nombre=n,posicion=list(pos),rotacionY=yaw,escala=list(esc),grupo=grupo))
    for lado,x,yaw in (("Oeste",-12,90),("Este",12,-90)):
        z=18.5
        for i,ancho in enumerate((5.2,7.5,6.8)):
            add("MagnetitaA" if i%2 else "MagnetitaB",f"Roca_{lado}_Z2_{i}",(x,0,z+ancho/2),yaw,(ancho/6.5,1+.025*i,1))
            z+=ancho
        z=38
        for i,ancho in enumerate((6,5,7)):
            add("Faceta",f"Roca_{lado}_Z3_{i}",(x,0,z+ancho/2),yaw,(ancho/6.5,1,1))
            z+=ancho
        for i,z in enumerate((18.8,37.9)):
            add("FisuraMural",f"Fractura_{lado}_{i}",(x,0,z),yaw)
    # Fondo dividido para preservar íntegra la salida x+-2 y su continuación z54..56.
    for x in (-9.5625,-4.6875,4.6875,9.5625):
        add("Faceta",f"Roca_Norte_{x}",(x,0,56),180,(4.875/6.5,1,1))
    for i in range(3): add("BovedaMagnetita",f"Techo_Z2_{i}",(0,6.08,18.5+6.5*i),grupo="techo")
    add("BovedaRadial","Techo_Radial_Z3",(0,6.08,38),grupo="techo")
    for i,z in enumerate((18.5,37.7)):
        add("CosturaFractura",f"Costura_Transicion_{i}",(0,6.025,z),grupo="techo")
    for lado,x,yaw,z in (("Oeste",-12,90,23.4),("Este",12,-90,44.2)):
        add("RestoViga",f"Resto_{lado}",(x,.35,z),yaw,grupo="restos")
    add("ArcoPortal","Arco_Roca_Salida",(0,0,53.24),grupo="marco_portal")
    add("PortalPlano","Superficie_Portal",(0,0,53.85),grupo="portal")
    for zona,zs in (("Z2",(20.5,27.8,34.1)),("Z3",(42,46.9,52.2))):
        p="ColgantesMagnetita" if zona=="Z2" else "ColgantesFacetas"
        for j,z in enumerate(zs):
            for lado,x in (("Oeste",-6.9),("Este",6.9)):
                # Z3 gira las hojas alrededor del centro del portal; variación
                # suficiente para ocultar la repetición de los módulos.
                yaw=0 if zona=="Z2" else math.degrees(math.atan2(-x,53.5-z))
                add(p,f"Colgante_{lado}_{zona}_{j}",(x,4.55,z),yaw,grupo="colgantes")
    for j,z in enumerate((24.9,31.6,36.3)):
        add("CrestaMagnetita",f"Colgante_Cresta_Central_{j}",(0,5.05,z),
            10 if j%2 else -8,grupo="colgantes")
    for lado,x,yaw in (("Oeste",-12,90),("Este",12,-90)):
        for j,(z0,z1) in enumerate(FRANJAS_LIBRES):
            frio=z0>=38; suf="Facetas" if frio else "Magnetita"
            # Una banda aprobada contiene la AABB completa, no sólo el pivote.
            ancho=z1-z0; centro=(z0+z1)/2
            if j in (0,2,3,5):
                add("Contrafuerte"+suf,f"Estribo_{lado}_{j}",(x,0,centro),yaw,
                    (ancho/2.7,1,1),"formaciones_murales")
            else:
                add("Bloques"+suf,f"Derrubio_{lado}_{j}",(x,0,centro),yaw,
                    (ancho/2.5,1,1),"bloques_suelo")
        for j,z in enumerate((19.6,55.1)):
            suf="Magnetita" if j==0 else "Facetas"
            add("Esquina"+suf,f"Mineral_Esquina_{lado}_{j}",(x,0,z),yaw,
                (.32,1,1),"formaciones_murales")
    for nombre,(pos,w,h,d,yaw,frio) in TABIQ.items():
        add("Piel_"+nombre,"Revestimiento_"+nombre,pos,yaw,grupo="piel_tabique")
    return entries


def manifiesto(entries):
    return dict(version=1,nivel="N2",encargo="D-056-N2 iteración 2",base="19666b7",
        conversion="Unity (X,Y,Z) = Blender (X,Z,-Y); FBX -Z/Y, metros. PNG reflejado en composición como D-055.",
        entradas=entries,materiales=MATS,ambientes=AMBIENTES,
        limites_visuales=dict(colgantes_min_y_m=4.5,relieve_mural_m=.6,
            bloques_max_y_m=.4,piel_max_m=.08,colliders=False,
            franjas_murales_libres_z=FRANJAS_LIBRES,
            nota="Franjas x+-11.4..12, cada triángulo comprobado contra exclusiones. Sin piezas en Z1Z2_A/C. G_Tabique deja sin piel el extremo x+-1.5..2.1 junto al imán."),
        integracion=dict(automatica_con_colocador_iteracion_1=False,
            nota="El colocador de iteración 1 desconoce los FBX/grupos nuevos y exige techo >6m y banda mural 30cm. Claude debe ampliar su catálogo/guardas con este validador o colocar los módulos manualmente. No aplicar directamente con el colocador antiguo. Mantener transformaciones JSON, sólo MeshRenderer/MeshFilter, sin colliders/Rigidbody ni cambio en objetos físicos."),
        envolvente=dict(aplicar_automaticamente=False,
            restriccion="Sólo renderers íntegramente z>=18.5; clonar materiales. Si cruzan Z1, omitir. Pieles sólo en seis tabiques autorizados, sin tocar foso/rejillas ni objetos físicos.",
            propuestas=[dict(ruta="Entorno/Suelo/*",material=SUE,
                nota="Roca mate; grietas planas con Voronoi DistanceToEdge en coordenadas mundo XZ: celdas 2.8m, borde 0.018m, distorsión Noise 0.28m a escala 0.45/m. Mezclar #414746/#252C2F, normal opcional <=0.08; SIN displacement ni geometría superpuesta. Omitir tramos compartidos con Z1."),
                dict(ruta="Entorno/Paredes/Pared_* y Decoracion_F5-10/Muros/*",material=MAG,
                nota="Fondo oscuro sólo fuera de Z1. El FBX cubre muros exteriores con <=0.30m; retirar revestimientos industriales D-054/055 y acentos cobre decorativos. Conservar tabiques y señales."),
                dict(ruta="Decoracion_F5-10/Pasarelas/*",material=ACE,
                nota="Conservar elementos reales de juego. Retirar sólo bobinas/chapas decorativas anteriores si dominan el ambiente; no sustituir la silueta del imán.")],
            skybox=dict(color_hex="#242F30",exposicion=.35,
                nota="Fondo cerrado por roca, sin cielo visible. RenderSettings es global: conservar Z1 si no se puede aislar."),
            niebla=dict(aplicar=False,
                nota="Propuestas por ambiente bajo ambientes/Z2,Z3. La maqueta usa veladura volumétrica tenue sólo dentro de esas cámaras. URP Linear global no se puede separar por zona con dos volúmenes estándar: Claude debe interpolar parámetros por posición de cámara, preservar Z1, o dejar niebla desactivada. No se autoriza nuevo código de juego aquí."),
            luz=dict(ambiente_sky="#44434B",ambiente_equator="#323238",ambiente_ground="#252323",
                nota="Cuatro puntos por ambiente en ambientes, sin direccional adicional. Intensidades URP iniciales a calibrar en escena. Maqueta Cycles: potencias W explícitas, mundo neutro tenue; sin luces extra.")),
        portal=dict(aplicar_shader_animado_automaticamente=False,entrada_marco="Arco_Roca_Salida",
            entrada_superficie="Superficie_Portal",centro_compuerta=[0,2,53.5],
            hueco_libre=dict(x=[-2.25,2.25],y=[0,4.65]),material=POR,
            base_hex="#6B4FA0",emision_intensidad=1.25,opaco=True,
            shader_opcional="URP simple/Lit Shader Graph: UV0 + Time*(0.015,0.025), Noise escala 5, modula base/emisión entre 0.75 y 1.0. Sin alpha, displacement de vértices, luces, partículas ni cámaras.",
            nota="Plano opaco z53.85 detrás de compuerta cerrada z53.5; permanece estático sin shader opcional. Conservar material rojo, collider, señales, lógica y transición existentes. Claude debe validar señal real: si invade el marco, mover sólo roca/plano o desactivar portal, nunca señal."),
        sustitucion="El colocador reemplaza sólo Blender_N2. Se retiran TODAS las entradas industriales; sobreviven dos fragmentos de viga propios. Retirar manualmente pilotos/antiguos adornos fuera de ese grupo; no borrar FBX históricos ni elementos de juego.")


def exportar():
    objetos,resumen={},{}
    for nombre in PIEZAS:
        obj=objeto_pieza(nombre)
        bpy.ops.object.select_all(action="DESELECT"); obj.select_set(True)
        bpy.context.view_layer.objects.active=obj
        bpy.ops.export_scene.fbx(filepath=str(OUT/(PREFIJO+nombre+".fbx")),use_selection=True,
            object_types={"MESH"},apply_unit_scale=True,apply_scale_options="FBX_SCALE_UNITS",
            axis_forward="-Z",axis_up="Y",bake_space_transform=True,mesh_smooth_type="FACE",
            add_leaf_bones=False,bake_anim=False,path_mode="STRIP")
        obj.data.calc_loop_triangles()
        resumen[nombre]=dict(triangulos=len(obj.data.loop_triangles),instancias=0)
        objetos[nombre]=obj
        obj.hide_render=True; obj.hide_set(True)
    return objetos,resumen


def suelo_procedural():
    # Sólo maqueta: receta a reproducir por Claude sobre el suelo real, sin tocarlo aquí.
    m=bpy.data.materials[SUE]; nodes=m.node_tree.nodes; links=m.node_tree.links
    coord=nodes.new("ShaderNodeTexCoord")
    ruido=nodes.new("ShaderNodeTexNoise"); ruido.inputs["Scale"].default_value=.45
    links.new(coord.outputs["Object"],ruido.inputs["Vector"])
    escala=nodes.new("ShaderNodeVectorMath"); escala.operation="SCALE"; escala.inputs[3].default_value=.28
    links.new(ruido.outputs["Color"],escala.inputs[0])
    suma=nodes.new("ShaderNodeVectorMath"); suma.operation="ADD"
    links.new(coord.outputs["Object"],suma.inputs[0]); links.new(escala.outputs[0],suma.inputs[1])
    vor=nodes.new("ShaderNodeTexVoronoi"); vor.feature="DISTANCE_TO_EDGE"; vor.inputs["Scale"].default_value=1/2.8
    links.new(suma.outputs[0],vor.inputs["Vector"])
    ramp=nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position=.002
    ramp.color_ramp.elements[0].color=tuple(base.lineal(c) for c in base.rgb("#252C2F"))+(1,)
    ramp.color_ramp.elements[1].position=.0065
    ramp.color_ramp.elements[1].color=tuple(base.lineal(c) for c in base.rgb("#414746"))+(1,)
    links.new(vor.outputs["Distance"],ramp.inputs["Fac"])
    links.new(ramp.outputs["Color"],nodes.get("Principled BSDF").inputs["Base Color"])
    # Coordenadas mundiales, no locales por baldosa/proxy.
    vacio=bpy.data.objects.new("Coordenadas_Suelo_Mundo",None)
    bpy.context.scene.collection.objects.link(vacio); coord.object=vacio


def maqueta(objetos,entries):
    # Contexto D-055, mismas dimensiones y oclusores, sin exportar proxies.
    # El catálogo anterior llamaba Suelo por nombre literal.
    material("MB_N2_Suelo",MATS[SUE])
    base.MATS=dict(MATS,MB_N2_Suelo=MATS[SUE])
    base.maqueta({},[])
    base.MATS=MATS
    for obj in bpy.context.scene.objects:
        if obj.name.startswith("Suelo_Contexto"):
            base.material_proxy(obj,SUE)
        if obj.name == "Compuerta": obj.location=xyz((0,2,53.5))
        if obj.name.startswith("Z1_Reservada"):
            base.material_proxy(obj,"MB_Proxy_Claro")
    # Señal roja aproximada sobre compuerta; no sustituye conocer su renderer real.
    o=base.caja_mundo("Senal_Roja_Compuerta",(0,4.25,53.27),(1.3,.25,.05),ACE)
    base.material_proxy(o,"MB_Proxy_Peligro")
    for entry in entries:
        pieza=Path(entry["fbx"]).stem.removeprefix(PREFIJO)
        obj=objetos[pieza].copy(); obj.name=entry["nombre"]
        bpy.context.scene.collection.objects.link(obj)
        obj.hide_render=False; obj.hide_set(False)
        obj.location=xyz(entry["posicion"]); obj.rotation_euler[2]=math.radians(entry["rotacionY"])
        sx,sy,sz=entry["escala"]; obj.scale=(sx,sz,sy)
    suelo_procedural()


VISTAS=[("01_entrada_Z2",(0,1.7,19),(0,1.7,39),20),
        ("02_centro_Z2",(-3,1.7,28),(-3,1.7,48),20),
        ("03_entrada_Z3",(0,1.7,39),(0,1.7,56),20),
        ("04_general_alta",(27,34,9),(0,0,37),38),
        ("05_paso_Z2",(5.8,1.7,32.5),(10,2.9,35),22),
        ("06_camara_Z3",(-3,1.7,44),(-3,1.7,64),20)]


def iluminar():
    base.iluminar()
    scene=bpy.context.scene
    scene.world.name="Relleno_Caverna"
    bg=scene.world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value=(.13,.13,.15,1); bg.inputs["Strength"].default_value=.35
    for obj in list(scene.objects):
        if obj.type=="LIGHT": bpy.data.objects.remove(obj,do_unlink=True)
    for zona,amb in AMBIENTES.items():
        rec=amb["luz"]
        for i,pos in enumerate(rec["puntos"]):
            data=bpy.data.lights.new(f"Punto_{zona}_{i}","POINT")
            data.energy=rec["potencia_cycles_w"]; data.color=base.rgb(rec["color_hex"])
            data.shadow_soft_size=rec["radio_fuente_m"]
            obj=bpy.data.objects.new(data.name,data); scene.collection.objects.link(obj)
            obj.location=xyz(pos)
        # Veladura local de maqueta, NO un FBX ni una nueva pieza de juego.
        niebla=bpy.data.materials.new("Proxy_Niebla_"+zona); niebla.use_nodes=True
        nodes=niebla.node_tree.nodes; nodes.clear()
        salida=nodes.new("ShaderNodeOutputMaterial"); vol=nodes.new("ShaderNodeVolumePrincipled")
        vol.inputs["Density"].default_value=amb["niebla"]["densidad_cycles_m_1"]
        vol.inputs["Color"].default_value=tuple(base.rgb(amb["niebla"]["color_hex"]))+(1,)
        niebla.node_tree.links.new(vol.outputs["Volume"],salida.inputs["Volume"])
        z0,z1=(18.5,38) if zona=="Z2" else (38,56)
        bpy.ops.mesh.primitive_cube_add(size=1,location=xyz((0,4.5,(z0+z1)/2)))
        obj=bpy.context.object; obj.name="Proxy_Niebla_"+zona
        obj.scale=(23.98,z1-z0,9); obj.data.materials.append(niebla)
    scene.view_settings.look="AgX - Medium High Contrast"; scene.view_settings.exposure=.7
    scene.cycles.samples=32


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene; scene.unit_settings.system="METRIC"; scene.unit_settings.scale_length=1
    for n,s in MATS.items():
        mat=material(n,s)
        if "emision_intensidad" in s:
            mat.node_tree.nodes.get("Principled BSDF").inputs["Emission Strength"].default_value=s["emision_intensidad"]
    objetos,resumen=exportar(); entries=colocaciones()
    (OUT/"colocacion_N2.json").write_text(json.dumps(manifiesto(entries),ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    maqueta(objetos,entries); bpy.context.view_layer.update()
    for e in entries: resumen[Path(e["fbx"]).stem.removeprefix(PREFIJO)]["instancias"]+=1
    for s in resumen.values(): s["triangulos_colocados"]=s["instancias"]*s["triangulos"]
    stats=dict(piezas=resumen,instancias=len(entries),triangulos_total=sum(s["triangulos_colocados"] for s in resumen.values()),
        camaras=[dict(nombre=n,posicion=p,destino=d,lente=l) for n,p,d,l in VISTAS],
        proxies="Dimensiones y oclusores de D-055; compuerta corregida a z53.5 por encargo. Foso zigzag, rampa y espesores aproximados; sin HUD/enemigos. Señal roja proxy a y4.25.")
    assert 60000<=stats["triangulos_total"]<=120000,stats["triangulos_total"]
    (RENDERS.parent/"geometria_N2.json").write_text(json.dumps(stats,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    iluminar(); cams=[base.camara(*v) for v in VISTAS]; scene.camera=cams[0]
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND/"D056_N2_caverna.blend"))
    seleccion=sys.argv[sys.argv.index("--vistas")+1].split(",") if "--vistas" in sys.argv else None
    if seleccion and any(v not in {n[:2] for n,_,_,_ in VISTAS} for v in seleccion):
        raise ValueError("--vistas requiere IDs 01..06 separados por comas (entre comillas en PowerShell)")
    if "--solo-exportar" not in sys.argv:
        for cam in cams:
            if seleccion and cam.name[:2] not in seleccion: continue
            hidden=[]
            if cam.name=="04_general_alta":
                hidden=[o for o in scene.objects if o.name.startswith(("Techo_","Costura_","Colgante_","Pared_Este","Roca_Este","Fractura_Este","Resto_Este","Estribo_Este","Mineral_Esquina_Este","Proxy_Niebla_"))]
            for o in hidden: o.hide_render=True
            scene.camera=cam; scene.render.filepath=str(RENDERS/(cam.name+".png"))
            bpy.ops.render.render(write_still=True)
            if cam.name=="03_entrada_Z3":
                # Diagnóstico adicional, mismo punto: sólo proxy de compuerta abierto.
                # Las cinco vistas oficiales conservan la compuerta cerrada.
                gate=bpy.data.objects["Compuerta"]; gate.hide_render=True
                scene.render.filepath=str(RENDERS/"03b_portal_abierto_diagnostico.png")
                bpy.ops.render.render(write_still=True); gate.hide_render=False
            for o in hidden: o.hide_render=False
    print("[D-056]",json.dumps(stats,ensure_ascii=False))


if __name__=="__main__": main()
