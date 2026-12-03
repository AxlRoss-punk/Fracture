"""Añade o actualiza una fila de tabla en un .docx de checklist clonando una fila modelo.

Uso: python -I docx_fila.py <docx> <ID_modelo> <ID_nuevo> "<celda1>" "<celda2>" ...
  - Si ya existe una fila cuyo primer texto es <ID_nuevo>, se reemplazan sus celdas.
  - Si no, se clona la fila de <ID_modelo> y se inserta justo después.
  - Cada celda conserva el formato de su primer run; el resto de runs/párrafos se vacían.
  - La primera celda es siempre <ID_nuevo>; las celdas indicadas rellenan desde la segunda.
"""
import re
import shutil
import sys
import tempfile
import zipfile
from xml.sax.saxutils import escape


def find_row(xml, task_id):
    for m in re.finditer(r'<w:tr[ >].*?</w:tr>', xml, re.S):
        cells = re.findall(r'<w:tc>.*?</w:tc>', m.group(0), re.S)
        if cells and ''.join(re.findall(r'<w:t[^>]*>([^<]*)</w:t>', cells[0])).strip() == task_id:
            return m.start(), m.end()
    return None


def fill_cell(cell, text):
    first = [True]

    def repl(m):
        if first[0]:
            first[0] = False
            return '<w:t xml:space="preserve">' + escape(text) + '</w:t>'
        return '<w:t></w:t>'

    return re.sub(r'<w:t(?: [^>]*)?>[^<]*</w:t>', repl, cell)


def main():
    docx, model, new_id, values = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4:]
    with zipfile.ZipFile(docx) as z:
        xml = z.read('word/document.xml').decode('utf8')
        names = z.namelist()
        others = {n: z.read(n) for n in names if n != 'word/document.xml'}
    existing = find_row(xml, new_id)
    span = existing or find_row(xml, model)
    if span is None:
        sys.exit('No se encontró la fila modelo ' + model)
    row = xml[span[0]:span[1]]
    cells = re.findall(r'<w:tc>.*?</w:tc>', row, re.S)
    texts = [new_id] + values
    if len(texts) > len(cells):
        sys.exit('Hay %d celdas y se dieron %d valores' % (len(cells), len(texts)))
    new_row = row
    for cell, text in zip(cells, texts):
        new_row = new_row.replace(cell, fill_cell(cell, text), 1)
    if existing:
        xml = xml[:span[0]] + new_row + xml[span[1]:]
    else:
        xml = xml[:span[1]] + new_row + xml[span[1]:]
    tmp = tempfile.NamedTemporaryFile(delete=False, suffix='.docx')
    tmp.close()
    with zipfile.ZipFile(tmp.name, 'w', zipfile.ZIP_DEFLATED) as out:
        for name in names:  # mismo orden que el original ([Content_Types].xml primero)
            out.writestr(name, xml.encode('utf8') if name == 'word/document.xml' else others[name])
    shutil.move(tmp.name, docx)
    print(('Actualizada ' if existing else 'Añadida ') + new_id)


if __name__ == '__main__':
    main()
