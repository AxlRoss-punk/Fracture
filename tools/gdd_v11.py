"""Genera docs/FRACTURE_Reality_Warfare_GDD_v1.1.docx desde v1.0 + docs/GDD_v1.1_CAMBIOS.md (DOC-D039).

Uso (desde la raíz del proyecto):  python -I tools/gdd_v11.py
El v1.0 no se modifica. Cada bloque «Texto de reemplazo/inserción» de CAMBIOS sustituye el
contenido de su sección según las reglas de SECCIONES; el resto conserva el texto v1.0.
"""
import copy
import re
import sys

import docx
from docx.text.paragraph import Paragraph
from docx.table import Table

ORIGEN = 'docs/FRACTURE_Reality_Warfare_GDD_v1.0.docx'
CAMBIOS = 'docs/GDD_v1.1_CAMBIOS.md'
DESTINO = 'docs/FRACTURE_Reality_Warfare_GDD_v1.1.docx'

# clave de CAMBIOS -> (prefijo del encabezado inicial, prefijo del encabezado final o None = siguiente encabezado)
SECCIONES = {
    '§2.1': ('2.1 ', None), '§4.4': ('4.4 ', '4.5 '), '§4.5': ('4.5 ', None), '§4.6': ('4.6 ', None),
    '§5.1': ('5.1 ', None), '§6': ('6. ', '7. '), '§7': ('7. ', None), '§8.1': ('8.1 ', None),
    '§9': ('9. ', None), '§12': ('12. ', None), '§12.1': ('12.1 ', None), '§13.1': ('13.1 ', None),
    '§14': ('14. ', None), '§16': ('16. ', None),
}


def bloques(md):
    """{clave de sección: [lista de bloques de texto]} a partir de CAMBIOS."""
    resultado, clave, actual, dentro = {}, None, None, False
    for linea in md.splitlines():
        if linea.startswith('## '):
            clave = linea[3:].split(' ')[0] if linea[3:].startswith('§') else linea[3:].strip()
            resultado.setdefault(clave, [])
            dentro = False
            continue
        if re.match(r'^\*\*Texto de (reemplazo|inserción)[^*]*:\*\*\s*$', linea):
            actual = []
            resultado[clave].append(actual)
            dentro = True
            continue
        if linea.startswith('**Destino:**') or linea.startswith('**Origen:**'):
            dentro = False
            continue
        if dentro:
            actual.append(linea)
    return resultado


def es_encabezado(p):
    return p.style.name.startswith('Heading')


def elementos(doc):
    return list(doc.element.body.iterchildren())


def como_parrafo(doc, el):
    return Paragraph(el, doc) if el.tag.endswith('}p') else None


def buscar_encabezado(doc, prefijo):
    for el in elementos(doc):
        p = como_parrafo(doc, el)
        if p is not None and es_encabezado(p) and p.text.strip().startswith(prefijo.strip()) \
                and (p.text.startswith(prefijo) or p.text.strip() == prefijo.strip()):
            return el
    raise KeyError('Encabezado no encontrado: ' + prefijo)


def runs_con_formato(p, texto):
    # **negrita** y `código` (sin comillas invertidas).
    for parte in re.split(r'(\*\*[^*]+\*\*)', texto):
        if not parte:
            continue
        negrita = parte.startswith('**') and parte.endswith('**')
        limpio = (parte[2:-2] if negrita else parte).replace('`', '')
        run = p.add_run(limpio)
        run.bold = negrita or None


def construir(doc, lineas, plantilla_tabla):
    """Crea al final del documento los elementos de un bloque y los devuelve (para moverlos)."""
    creados, i = [], 0
    while i < len(lineas):
        linea = lineas[i].rstrip()
        if not linea.strip():
            i += 1
            continue
        if linea.startswith('|'):
            filas = []
            while i < len(lineas) and lineas[i].startswith('|'):
                celdas = [c.strip() for c in lineas[i].strip().strip('|').split('|')]
                if not all(re.fullmatch(r':?-{3,}:?', c) for c in celdas):
                    filas.append(celdas)
                i += 1
            tabla = doc.add_table(rows=len(filas), cols=len(filas[0]))
            tabla._tbl.remove(tabla._tbl.tblPr)
            tabla._tbl.insert(0, copy.deepcopy(plantilla_tabla._tbl.tblPr))
            for r, fila in enumerate(filas):
                for c, valor in enumerate(fila):
                    celda = tabla.cell(r, c)
                    p = celda.paragraphs[0]
                    runs_con_formato(p, valor)
                    if r == 0:
                        for run in p.runs:
                            run.bold = True
            creados.append(tabla._tbl)
            continue
        if linea.startswith('### '):
            p = doc.add_paragraph(style='Heading 2')
            runs_con_formato(p, linea[4:])
        elif re.match(r'^\d+\. ', linea):
            p = doc.add_paragraph(style='List Number')
            runs_con_formato(p, re.sub(r'^\d+\. ', '', linea))
        elif linea.startswith('- '):
            p = doc.add_paragraph(style='List Bullet')
            runs_con_formato(p, linea[2:])
        else:
            p = doc.add_paragraph(style='Normal')
            runs_con_formato(p, linea)
        creados.append(p._p)
        i += 1
    for el in creados:  # quitar del final; se insertan donde corresponda
        el.getparent().remove(el)
    return creados


def insertar_antes(ancla, nuevos):
    for el in nuevos:
        ancla.addprevious(el)


def insertar_despues(ancla, nuevos):
    for el in reversed(nuevos):
        ancla.addnext(el)


def reemplazar_seccion(doc, inicio, fin, nuevos):
    ini = buscar_encabezado(doc, inicio)
    el = ini.getnext()
    fin_el = buscar_encabezado(doc, fin) if fin else None
    while el is not None and el is not fin_el:
        p = como_parrafo(doc, el)
        if fin_el is None and p is not None and es_encabezado(p):
            break
        if el.tag.endswith('}sectPr'):
            break
        siguiente = el.getnext()
        el.getparent().remove(el)
        el = siguiente
    insertar_despues(ini, nuevos)


def main():
    sys.stdout.reconfigure(encoding='utf-8')
    doc = docx.Document(ORIGEN)
    cambios = bloques(open(CAMBIOS, encoding='utf-8').read())
    portada = doc.tables[0]

    # Portada: sustituir la tabla e insertar el historial después.
    tabla_md, historial_md = next(v for k, v in cambios.items() if k.startswith('Portada'))
    nueva = construir(doc, tabla_md, portada)
    portada._tbl.addnext(nueva[0])
    portada._tbl.getparent().remove(portada._tbl)
    insertar_despues(nueva[0], construir(doc, historial_md, Table(nueva[0], doc)))

    plantilla = Table(nueva[0], doc)
    # §1.2: solo la celda «Estructura».
    ficha = buscar_encabezado(doc, '1.2 ').getnext()
    texto = ' '.join(l.strip() for l in cambios['§1.2'][0] if l.strip())
    for fila in Table(ficha, doc).rows:
        if fila.cells[0].text.strip() == 'Estructura':
            celda = fila.cells[1]
            for p in celda.paragraphs[1:]:
                p._p.getparent().remove(p._p)
            for run in celda.paragraphs[0].runs:
                run._r.getparent().remove(run._r)
            runs_con_formato(celda.paragraphs[0], texto)
            break
    else:
        raise KeyError('Fila Estructura no encontrada en §1.2')

    for clave, (inicio, fin) in SECCIONES.items():
        reemplazar_seccion(doc, inicio, fin, construir(doc, cambios[clave][0], plantilla))
    # §13.2: inserción al final (antes de «14.»).
    insertar_antes(buscar_encabezado(doc, '14. '), construir(doc, cambios['§13.1'][1], plantilla))

    doc.core_properties.title = 'FRACTURE: Reality Warfare — GDD v1.1'
    doc.save(DESTINO)
    print('Generado', DESTINO)


def md_a_docx(md_path, docx_path, plantilla_path):
    """Markdown sencillo (#, ##, ###, >, listas, tablas) -> .docx con los estilos de una plantilla."""
    doc = docx.Document(plantilla_path)
    plantilla = doc.tables[0] if doc.tables else None
    body = doc.element.body
    for el in list(body.iterchildren()):
        if not el.tag.endswith('}sectPr'):
            body.remove(el)
    lineas = []
    for linea in open(md_path, encoding='utf-8').read().splitlines():
        linea = re.sub(r'\[([^\]]+)\]\([^)]+\)', r'\1', linea)  # enlaces -> texto
        if linea.startswith('# '):
            doc.add_paragraph(linea[2:].strip(), style='Title')
        elif linea.startswith('## '):
            doc.add_paragraph(linea[3:].strip(), style='Heading 1')
        elif linea.startswith('### '):
            doc.add_paragraph(linea[4:].strip(), style='Heading 2')
        else:
            lineas.append(linea)
            continue
        # Volcar lo acumulado antes del encabezado recién añadido.
        encabezado = body[-2] if body[-1].tag.endswith('}sectPr') else body[-1]
        insertar_antes(encabezado, construir(doc, [l[2:] if l.startswith('> ') else l for l in lineas], plantilla))
        lineas = []
    final = construir(doc, [l[2:] if l.startswith('> ') else l for l in lineas], plantilla)
    sect = body[-1] if body[-1].tag.endswith('}sectPr') else None
    if sect is not None:
        insertar_antes(sect, final)
    else:
        for el in final:
            body.append(el)
    doc.save(docx_path)
    print('Generado', docx_path)


if __name__ == '__main__':
    if len(sys.argv) == 5 and sys.argv[1] == '--md':
        sys.stdout.reconfigure(encoding='utf-8')
        md_a_docx(sys.argv[2], sys.argv[3], sys.argv[4])  # --md <entrada.md> <salida.docx> <plantilla.docx>
    else:
        main()
