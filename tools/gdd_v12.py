"""Genera docs/FRACTURE_Reality_Warfare_GDD_v1.2.docx desde v1.1 + docs/GDD_v1.2_CAMBIOS.md (DOC-D052).

v1.1 y v1.0 no se modifican. Cada bloque «Texto de reemplazo/inserción» se aplica según el «Destino»
de su sección (ver OPERACIONES en main). Reutiliza los helpers de tools/gdd_v11.py.
Uso: python -I tools/gdd_v12.py   (desde la raíz del proyecto)
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import docx  # noqa: E402
from docx.table import Table  # noqa: E402
from gdd_v11 import (bloques, buscar_encabezado, construir, como_parrafo, elementos,  # noqa: E402
                     insertar_antes, insertar_despues, reemplazar_seccion, runs_con_formato)

ORIGEN = 'docs/FRACTURE_Reality_Warfare_GDD_v1.1.docx'
CAMBIOS = 'docs/GDD_v1.2_CAMBIOS.md'
DESTINO = 'docs/FRACTURE_Reality_Warfare_GDD_v1.2.docx'


def parrafo_que_empieza(doc, prefijo, desde=None):
    activo = desde is None
    for el in elementos(doc):
        if el is desde:
            activo = True
            continue
        p = como_parrafo(doc, el)
        if activo and p is not None and p.text.strip().startswith(prefijo):
            return el
    raise KeyError('Párrafo no encontrado: ' + prefijo)


def sustituir(el, nuevos):
    insertar_despues(el, nuevos)
    el.getparent().remove(el)


def siguiente_parrafo(el):
    el = el.getnext()
    while el is not None and not el.tag.endswith('}p'):
        el = el.getnext()
    return el


def poner_celda(celda, texto):
    for p in celda.paragraphs[1:]:
        p._p.getparent().remove(p._p)
    for run in list(celda.paragraphs[0].runs):
        run._r.getparent().remove(run._r)
    runs_con_formato(celda.paragraphs[0], texto)


def main():
    sys.stdout.reconfigure(encoding='utf-8')
    doc = docx.Document(ORIGEN)
    c = bloques(open(CAMBIOS, encoding='utf-8').read())
    portada, historial = doc.tables[0], doc.tables[1]
    plantilla = portada

    # Portada: solo Versión y Fecha.
    filas = {l.split('|')[1].strip(): l.split('|')[2].strip() for l in c['Portada, versión e historial'][0]
             if l.startswith('|') and not l.startswith('|---') and 'Campo' not in l}
    for fila in portada.rows:
        clave = fila.cells[0].text.strip()
        if clave in filas:
            poner_celda(fila.cells[1], filas.pop(clave))
    assert not filas, filas
    # Historial: añadir la fila 1.2 copiando el formato de la última.
    nueva = [l for l in c['Portada, versión e historial'][1] if l.startswith('| 1.2')][0]
    import copy
    ultima = historial.rows[-1]._tr
    tr = copy.deepcopy(ultima)
    ultima.addnext(tr)
    for celda, valor in zip(historial.rows[-1].cells, [v.strip() for v in nueva.strip().strip('|').split('|')]):
        poner_celda(celda, valor)

    # §3: reemplazo del párrafo de premisa e inserción al final de §3.1.
    sustituir(parrafo_que_empieza(doc, 'En un futuro cercano'), construir(doc, c['§3'][0], plantilla))
    p31 = siguiente_parrafo(buscar_encabezado(doc, '3.1 '))
    insertar_despues(p31, construir(doc, c['§3'][1], plantilla))

    # §4.3, §4.5, §6, §8.1, §9, §11, §14, §16: secciones completas.
    reemplazar_seccion(doc, '4.3 ', '4.4 ', construir(doc, c['§4.3'][0], plantilla))

    # §4.4: gravedad, magnetismo (inserción + presentación) y viento.
    grav = siguiente_parrafo(buscar_encabezado(doc, 'Alteración gravitacional'))
    sustituir(grav, construir(doc, c['§4.4'][0], plantilla))
    mag1 = siguiente_parrafo(buscar_encabezado(doc, 'Magnetismo'))
    insertar_despues(mag1, construir(doc, c['§4.4'][1], plantilla))
    sustituir(parrafo_que_empieza(doc, 'La presentación comunica signo'), construir(doc, c['§4.4'][2], plantilla))
    viento = siguiente_parrafo(buscar_encabezado(doc, 'Corrientes de viento'))
    sustituir(viento, construir(doc, c['§4.4'][3], plantilla))

    reemplazar_seccion(doc, '4.5 ', '4.6 ', construir(doc, c['§4.5'][0], plantilla))
    reemplazar_seccion(doc, '6. ', '7. ', construir(doc, c['§6'][0], plantilla))

    # §7: conservar el primer y el último párrafo; sustituir tabla y «Cada nivel combina…».
    cada = parrafo_que_empieza(doc, 'Cada nivel combina')
    tabla7 = cada.getprevious()
    assert tabla7.tag.endswith('}tbl')
    tabla7.getparent().remove(tabla7)
    sustituir(cada, construir(doc, c['§7'][0], plantilla))

    reemplazar_seccion(doc, '8.1 ', '9. ', construir(doc, c['§8.1'][0], plantilla))
    reemplazar_seccion(doc, '9. ', '10. ', construir(doc, c['§9'][0], plantilla))
    # §10.2: inserción al final, antes de «11.».
    insertar_antes(buscar_encabezado(doc, '11. '), construir(doc, c['§10.2'][0], plantilla))
    reemplazar_seccion(doc, '11. ', '12. ', construir(doc, c['§11'][0], plantilla))

    # §13.1: sustituir «Combate indirecto…» e «Interfaz…» por las dos líneas nuevas + la inserción.
    combate = parrafo_que_empieza(doc, 'Combate indirecto', buscar_encabezado(doc, '13.1 '))
    interfaz = siguiente_parrafo(combate)
    assert como_parrafo(doc, interfaz).text.strip().startswith('Interfaz')
    interfaz.getparent().remove(interfaz)
    sustituir(combate, construir(doc, c['§13.1'][0] + c['§13.1'][1], plantilla))
    # §13.2: inserción al final, antes de «14.».
    insertar_antes(buscar_encabezado(doc, '14. '), construir(doc, c['§13.2'][0], plantilla))

    reemplazar_seccion(doc, '14. ', '15. ', construir(doc, c['§14'][0], plantilla))
    reemplazar_seccion(doc, '16. ', '17. ', construir(doc, c['§16'][0], plantilla))

    doc.core_properties.title = 'FRACTURE: Reality Warfare — GDD v1.2'
    doc.save(DESTINO)
    print('Generado', DESTINO)


if __name__ == '__main__':
    main()
