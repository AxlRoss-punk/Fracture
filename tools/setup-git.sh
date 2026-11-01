#!/usr/bin/env bash
# Configura en este clon lo que .gitattributes no puede llevar consigo:
# Git LFS (hooks locales) y el driver de mezcla UnityYAMLMerge (Smart Merge).
# Uso (desde Git Bash): bash tools/setup-git.sh
#   Detecta el Editor según ProjectSettings/ProjectVersion.txt.
#   Ruta personalizada: UNITY_EDITOR_DIR="D:/Unity/6000.5.6f1/Editor" bash tools/setup-git.sh
set -euo pipefail

raiz="$(cd "$(dirname "$0")/.." && pwd)"
cd "$raiz"

version="$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt | tr -d '\r')"
editor_dir="${UNITY_EDITOR_DIR:-C:/Program Files/Unity/Hub/Editor/$version/Editor}"
merge_tool="$editor_dir/Data/Tools/UnityYAMLMerge.exe"

if [[ ! -f "$merge_tool" ]]; then
  echo "No se encontró UnityYAMLMerge para Unity $version en: $merge_tool" >&2
  echo "Instala ese Editor o define UNITY_EDITOR_DIR con la carpeta Editor correcta." >&2
  exit 1
fi

# Si ya existen hooks propios (p. ej. pre-push), git lfs no los sobrescribe y falla:
# se avisa y se continúa con Smart Merge. Combinar a mano con: git lfs install --manual
if ! git lfs install --local; then
  echo "AVISO: git lfs install falló (¿hooks existentes?). Revisa con: git lfs install --manual" >&2
fi
git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
# --force: Git entrega temporales sin extensión (.merge_file_XXXXXX).
# --fallback none: sin herramientas gráficas de respaldo; un conflicto real queda marcado.
# -h: usa el formato YAML de Unity al escribir el resultado.
git config merge.unityyamlmerge.driver "'$merge_tool' merge -h -p --force --fallback none %O %B %A %A"
git config merge.unityyamlmerge.recursive binary

echo "Git LFS: $(git lfs version)"
echo "Smart Merge: $(git config merge.unityyamlmerge.driver)"
