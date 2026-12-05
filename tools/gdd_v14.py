"""Genera docs/FRACTURE_Reality_Warfare_GDD_v1.4.docx desde v1.3 + docs/GDD_v1.4_CAMBIOS.md (DOC-D060).

v1.3 y anteriores no se modifican. Cada bloque «Texto de reemplazo/inserción» se aplica según el «Destino»
de su sección. Reutiliza los helpers de tools/gdd_v11.py, tools/gdd_v12.py y tools/gdd_v13.py.
Uso: python -I tools/gdd_v14.py   (desde la raíz del proyecto)
"""
import copy
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import docx  # noqa: E402
from gdd_v11 import bloques, buscar_encabezado, construir, insertar_antes, insertar_despues  # noqa: E402
from gdd_v12 import parrafo_que_empieza, poner_celda, siguiente_parrafo, sustituir  # noqa: E402

ORIGEN = 'docs/FRACTURE_Reality_Warfare_GDD_v1.3.docx'
CAMBIOS = 'docs/GDD_v1.4_CAMBIOS.md'
DESTINO = 'docs/FRACTURE_Reality_Warfare_GDD_v1.4.docx'


def filas_md(lineas):
    return [[v.strip() for v in l.strip().strip('|').split('|')] for l in lineas
            if l.startswith('|') and not l.startswith('|---')]


def main():
    sys.stdout.reconfigure(encoding='utf-8')
    doc = docx.Document(ORIGEN)
    c = bloques(open(CAMBIOS, encoding='utf-8').read())
    portada, historial = doc.tables[0], doc.tables[1]
    plantilla = portada

    # Portada: solo Versión y Fecha.
    filas = {f[0]: f[1] for f in filas_md(c['Portada, versión e historial'][0]) if f[0] != 'Campo'}
    for fila in portada.rows:
        clave = fila.cells[0].text.strip()
        if clave in filas:
            poner_celda(fila.cells[1], filas.pop(clave))
    assert not filas, filas
    # Historial: fila 1.4 copiando el formato de la última.
    valores = [f for f in filas_md(c['Portada, versión e historial'][1]) if f[0] == '1.4'][0]
    ultima = historial.rows[-1]._tr
    ultima.addnext(copy.deepcopy(ultima))
    celdas = historial.rows[-1].cells
    assert len(celdas) == len(valores), (len(celdas), valores)
    for celda, valor in zip(celdas, valores):
        poner_celda(celda, valor)

    # §2: aclaración del pilar tras «Principio de diseño».
    insertar_despues(parrafo_que_empieza(doc, 'Principio de diseño'),
                     construir(doc, c['Pilar de combate indirecto'][0], plantilla))

    # §4.2: fila Q en la tabla Entrada/Acción, antes de la fila de Esc.
    seccion, fin = buscar_encabezado(doc, '4.2 '), buscar_encabezado(doc, '4.3 ')
    el, tabla = seccion.getnext(), None
    while el is not None and el is not fin:
        if el.tag.endswith('}tbl'):
            tabla = docx.table.Table(el, doc)
            if tabla.rows[0].cells[0].text.strip() == 'Entrada':
                break
        el = el.getnext()
    assert tabla is not None and tabla.rows[0].cells[0].text.strip() == 'Entrada'
    esc = [r for r in tabla.rows if r.cells[0].text.strip() == 'Esc'][0]
    nueva = copy.deepcopy(esc._tr)
    esc._tr.addprevious(nueva)
    fila_q = filas_md(c['Control y escudo holográfico'][0])[1]
    for celda, valor in zip(docx.table._Row(nueva, tabla).cells, fila_q):
        poner_celda(celda, valor)

    # §4.4: párrafos del escudo antes de «Empuje cinético».
    insertar_antes(buscar_encabezado(doc, 'Empuje cinético'),
                   construir(doc, c['Control y escudo holográfico'][1], plantilla))
    # §4.6: párrafo de cápsulas.
    sustituir(parrafo_que_empieza(doc, 'Las cápsulas se recogen con E'),
              construir(doc, c['Cápsulas y reparación'][0], plantilla))

    # §6: alerta (antes de Adhesión magnética), rayo (antes de Rivales), balance (primer párrafo de Dificultad).
    insertar_antes(buscar_encabezado(doc, 'Adhesión magnética'),
                   construir(doc, c['Centinelas: alerta junto a estabilizadores'][0], plantilla))
    insertar_antes(buscar_encabezado(doc, 'Rivales y variantes visuales'),
                   construir(doc, c['Rayo pulsado de los jefes'][0], plantilla))
    sustituir(siguiente_parrafo(buscar_encabezado(doc, 'Dificultad y autoridad')),
              construir(doc, c['Balance de detección y persecución'][0], plantilla))

    # §10.2: viñeta al final de la lista del HUD.
    ultima_vineta = parrafo_que_empieza(doc, 'Game over y reinicios colectivos', desde=buscar_encabezado(doc, '10.2 '))
    insertar_despues(ultima_vineta, construir(doc, c['HUD del escudo'][0], plantilla))

    # §11: respaldo D-061 tras «Codex produce scripts».
    insertar_despues(parrafo_que_empieza(doc, 'Codex produce scripts', desde=buscar_encabezado(doc, '11. ')),
                     construir(doc, c['Respaldo del trabajo Claude/Codex'][0], plantilla))

    doc.core_properties.title = 'FRACTURE: Reality Warfare — GDD v1.4'
    doc.save(DESTINO)
    print('Generado', DESTINO)


if __name__ == '__main__':
    main()
