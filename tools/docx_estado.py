"""Cambia el texto de la celda de estado (5.ª columna) de una fila del checklist .docx.
Uso: python docx_estado.py <docx> <ID> "<estado>"   p. ej. "◐ En curso"
Conserva el formato de la celda: sustituye el texto del primer <w:t> y vacía los demás.
"""
import re
import shutil
import sys
import tempfile
import zipfile

sys.stdout.reconfigure(encoding='utf-8')
docx, task_id, state = sys.argv[1], sys.argv[2], sys.argv[3]
with zipfile.ZipFile(docx) as z:
    names = z.namelist()
    data = {n: z.read(n) for n in names}
xml = data['word/document.xml'].decode('utf-8')

pattern = re.compile(r'<w:tr[ >].*?</w:tr>', re.S)
done = 0
def repl(m):
    global done
    row = m.group(0)
    cells = re.split(r'(?=<w:tc[ >])', row)
    head, cells = cells[0], cells[1:]
    if not cells:
        return row
    first = ''.join(re.findall(r'<w:t(?: [^>]*)?>([^<]*)</w:t>', cells[0]))
    if first.strip() != task_id or len(cells) < 5:
        return row
    texts = list(re.finditer(r'(<w:t(?: [^>]*)?>)([^<]*)(</w:t>)', cells[4]))
    if not texts:
        raise SystemExit('Celda de estado sin texto en ' + task_id)
    out, last = [], 0
    for k, t in enumerate(texts):
        out.append(cells[4][last:t.start()])
        out.append(t.group(1) + (state if k == 0 else '') + t.group(3))
        last = t.end()
    out.append(cells[4][last:])
    cells[4] = ''.join(out)
    done += 1
    return head + ''.join(cells)

xml = pattern.sub(repl, xml)
if done != 1:
    raise SystemExit('Filas encontradas para %s: %d (se esperaba 1)' % (task_id, done))
data['word/document.xml'] = xml.encode('utf-8')
tmp = tempfile.NamedTemporaryFile(delete=False, suffix='.docx')
tmp.close()
with zipfile.ZipFile(tmp.name, 'w', zipfile.ZIP_DEFLATED) as z:
    for n in names:
        z.writestr(n, data[n])
shutil.move(tmp.name, docx)
print('OK', task_id, '->', state)
