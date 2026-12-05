"""Genera docs/FRACTURE_Reality_Warfare_GDD_v1.3.docx desde v1.2 + docs/GDD_v1.3_CAMBIOS.md (DOC-D058).

v1.2 y anteriores no se modifican. Cada bloque «Texto de reemplazo/inserción» se aplica según el «Destino»
de su sección. Reutiliza los helpers de tools/gdd_v11.py y tools/gdd_v12.py.
Uso: python -I tools/gdd_v13.py   (desde la raíz del proyecto)
"""
import copy
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import docx  # noqa: E402
from gdd_v11 import (bloques, buscar_encabezado, construir, insertar_antes,  # noqa: E402
                     insertar_despues, reemplazar_seccion)
from gdd_v12 import parrafo_que_empieza, poner_celda, siguiente_parrafo, sustituir  # noqa: E402

ORIGEN = 'docs/FRACTURE_Reality_Warfare_GDD_v1.2.docx'
CAMBIOS = 'docs/GDD_v1.3_CAMBIOS.md'
DESTINO = 'docs/FRACTURE_Reality_Warfare_GDD_v1.3.docx'


def reiniciar_listas_numeradas(doc):
    """Cada racha de párrafos «List Number», salvo la primera (§2.1, ya empieza en 1 y se conserva), recibe su propia numeración desde 1.

    El estilo comparte un único numId, así que sin esto las listas de secciones distintas continúan
    la cuenta (hallazgo de Codex). No toca las listas que ya traen numPr propio."""
    from docx.oxml.ns import qn
    from docx.oxml import OxmlElement
    estilo = doc.styles['List Number']
    num_estilo = estilo.element.pPr.numPr.numId.val
    numbering = doc.part.numbering_part.element
    abstracto = [n for n in numbering.findall(qn('w:num')) if int(n.get(qn('w:numId'))) == num_estilo][0] \
        .find(qn('w:abstractNumId')).get(qn('w:val'))
    siguiente_id = max(int(n.get(qn('w:numId'))) for n in numbering.findall(qn('w:num'))) + 1
    racha_id, rachas, primera = None, 0, True
    for el in doc.element.body.iterchildren():
        es_lista = el.tag == qn('w:p') and el.pPr is not None and el.pPr.pStyle is not None \
            and doc.styles.get_by_id(el.pPr.pStyle.val, 1).name == 'List Number' and el.pPr.numPr is None
        if not es_lista:
            racha_id = None
            continue
        if racha_id is None and primera:
            primera, racha_id = False, num_estilo  # la primera lista ya empieza en 1: se deja intacta
        if racha_id == num_estilo:
            continue
        if racha_id is None:
            racha_id, siguiente_id, rachas = siguiente_id, siguiente_id + 1, rachas + 1
            num = OxmlElement('w:num')
            num.set(qn('w:numId'), str(racha_id))
            a = OxmlElement('w:abstractNumId')
            a.set(qn('w:val'), abstracto)
            num.append(a)
            ov = OxmlElement('w:lvlOverride')
            ov.set(qn('w:ilvl'), '0')
            so = OxmlElement('w:startOverride')
            so.set(qn('w:val'), '1')
            ov.append(so)
            num.append(ov)
            numbering.append(num)
        numpr = el.pPr.get_or_add_numPr()
        numpr.get_or_add_ilvl().val = 0
        numpr.get_or_add_numId().val = racha_id
    print('Listas numeradas reiniciadas:', rachas)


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
    # Historial: fila 1.3 copiando el formato de la última.
    nueva = [l for l in c['Portada, versión e historial'][1] if l.startswith('| 1.3')][0]
    ultima = historial.rows[-1]._tr
    ultima.addnext(copy.deepcopy(ultima))
    valores = [v.strip() for v in nueva.strip().strip('|').split('|')]
    celdas = historial.rows[-1].cells
    assert len(celdas) == len(valores), (len(celdas), valores)
    for celda, valor in zip(celdas, valores):
        poner_celda(celda, valor)

    # §3: solo el párrafo de premisa.
    sustituir(parrafo_que_empieza(doc, 'En un futuro cercano'), construir(doc, c['§3'][0], plantilla))
    # §4.1: sección completa. §4.2: inserción al final.
    reemplazar_seccion(doc, '4.1 ', '4.2 ', construir(doc, c['§4.1'][0], plantilla))
    insertar_antes(buscar_encabezado(doc, '4.3 '), construir(doc, c['§4.2'][0], plantilla))
    reemplazar_seccion(doc, '4.3 ', '4.4 ', construir(doc, c['§4.3'][0], plantilla))

    # §4.4: Empuje, Gravedad, párrafo de desbloqueo de Magnetismo y Viento.
    for i, titulo in ((0, 'Empuje cinético'), (1, 'Alteración gravitacional'), (3, 'Corrientes de viento')):
        sustituir(siguiente_parrafo(buscar_encabezado(doc, titulo)), construir(doc, c['§4.4'][i], plantilla))
    sustituir(parrafo_que_empieza(doc, 'En la campaña, el magnetismo se habilita'),
              construir(doc, c['§4.4'][2], plantilla))

    reemplazar_seccion(doc, '4.5 ', '4.6 ', construir(doc, c['§4.5'][0], plantilla))
    reemplazar_seccion(doc, '4.6 ', '5. ', construir(doc, c['§4.6'][0], plantilla))
    reemplazar_seccion(doc, '5.2 ', '5.3 ', construir(doc, c['§5.2'][0], plantilla))
    reemplazar_seccion(doc, '5.3 ', '6. ', construir(doc, c['§5.3'][0], plantilla))
    reemplazar_seccion(doc, '6. ', '7. ', construir(doc, c['§6'][0], plantilla))
    reemplazar_seccion(doc, '7. ', '8. ', construir(doc, c['§7'][0], plantilla))

    # §8.1: inserción tras el primer párrafo, antes de «Fase 1».
    p81 = siguiente_parrafo(buscar_encabezado(doc, '8.1 '))
    assert p81.getnext() is buscar_encabezado(doc, 'Fase 1'), 'el primer párrafo de 8.1 no precede a Fase 1'
    insertar_despues(p81, construir(doc, c['§8.1'][0], plantilla))

    reemplazar_seccion(doc, '9. ', '10. ', construir(doc, c['§9'][0], plantilla))
    reemplazar_seccion(doc, '10.1 ', '10.2 ', construir(doc, c['§10.1'][0], plantilla))
    reemplazar_seccion(doc, '10.2 ', '11. ', construir(doc, c['§10.2'][0], plantilla))
    reemplazar_seccion(doc, '11. ', '12. ', construir(doc, c['§11'][0], plantilla))
    # §12.1: inserción al final, antes de «13.».
    insertar_antes(buscar_encabezado(doc, '13. '), construir(doc, c['§12.1'][0], plantilla))
    reemplazar_seccion(doc, '13.1 ', '13.2 ', construir(doc, c['§13.1'][0], plantilla))
    reemplazar_seccion(doc, '13.2 ', '14. ', construir(doc, c['§13.2'][0], plantilla))
    reemplazar_seccion(doc, '14. ', '15. ', construir(doc, c['§14'][0], plantilla))

    # §15: solo la tabla.
    el, fin, tablas = buscar_encabezado(doc, '15. ').getnext(), buscar_encabezado(doc, '16. '), []
    while el is not None and el is not fin:
        if el.tag.endswith('}tbl'):
            tablas.append(el)
        el = el.getnext()
    assert len(tablas) == 1, len(tablas)
    sustituir(tablas[0], construir(doc, c['§15'][0], plantilla))

    reemplazar_seccion(doc, '16. ', '17. ', construir(doc, c['§16'][0], plantilla))

    reiniciar_listas_numeradas(doc)
    doc.core_properties.title = 'FRACTURE: Reality Warfare — GDD v1.3'
    doc.save(DESTINO)
    print('Generado', DESTINO)


if __name__ == '__main__':
    main()
