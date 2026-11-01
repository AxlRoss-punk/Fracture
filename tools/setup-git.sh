#!/usr/bin/env bash
# Configura en este clon lo que .gitattributes no puede llevar consigo:
# Git LFS (hooks locales) y el driver de mezcla UnityYAMLMerge (Smart Merge).
# Uso: tools/setup-git.sh            (detecta el Editor según ProjectSettings/ProjectVersion.txt)
#      UNITY_EDITOR_DIR="C:/ruta/al/Editor" tools/setup-git.sh   (ruta personalizada del Editor)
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

git lfs install --local
git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config merge.unityyamlmerge.driver "'$merge_tool' merge -p %O %B %A %A"
git config merge.unityyamlmerge.recursive binary

echo "Git LFS: $(git lfs version)"
echo "Smart Merge: $(git config merge.unityyamlmerge.driver)"
