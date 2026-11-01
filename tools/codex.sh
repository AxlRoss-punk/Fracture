#!/usr/bin/env bash
# Consulta a Codex (CLI incluido en la extensión de VS Code) en modo no interactivo.
# Uso:
#   tools/codex.sh review "<instrucción>" [archivo_salida]   -> solo lectura (revisiones, segundas opiniones)
#   tools/codex.sh write  "<instrucción>" [archivo_salida]   -> puede escribir en el proyecto (tareas asignadas a Codex)
set -euo pipefail

modo="${1:?modo requerido: review | write}"
prompt="${2:?instrucción requerida}"
salida="${3:-}"

ext_dir="$(ls -d "$HOME"/.vscode/extensions/openai.chatgpt-*-win32-x64 2>/dev/null | sort -V | tail -1)"
codex_bin="$ext_dir/bin/windows-x86_64/codex.exe"
if [[ ! -x "$codex_bin" ]]; then
  echo "No se encontró codex.exe en la extensión de VS Code de OpenAI." >&2
  exit 1
fi

case "$modo" in
  review) sandbox="read-only" ;;
  write)  sandbox="workspace-write" ;;
  *) echo "Modo inválido: $modo (usar review | write)" >&2; exit 1 ;;
esac

raiz="$(cd "$(dirname "$0")/.." && pwd)"
args=(exec -s "$sandbox" -C "$raiz")
[[ -n "$salida" ]] && args+=(-o "$salida")

"$codex_bin" "${args[@]}" "Lee AGENTS.md antes de responder. $prompt"
