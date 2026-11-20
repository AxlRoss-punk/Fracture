#!/usr/bin/env bash
# Consulta a Codex (CLI incluido en la extensión de VS Code) en modo no interactivo.
# Uso:
#   tools/codex.sh review "<instrucción>" [archivo_salida]
#       Solo lectura sobre la carpeta principal (revisiones, segundas opiniones).
#   tools/codex.sh write  "<instrucción>" [archivo_salida]
#       Escritura SOLO dentro del worktree de Codex (.worktrees/codex) y en una rama codex/<ID>-...
#       Nunca escribe en la carpeta principal donde trabaja Claude (D-015).
# Variables opcionales (D-043, experimento de economía de tokens):
#   CODEX_RESUME=<session id>  retoma esa sesión de Codex (continuaciones tras corte o ajustes
#       sobre el mismo encargo) en vez de empezar de cero; el id sale en la línea
#       «session id:» del registro anterior. Mismo modo y worktree que la sesión original.
#   CODEX_EFFORT=low|medium|high|xhigh  esfuerzo de razonamiento (medium para posturas y
#       revisiones pequeñas; el valor por defecto de Codex para código y revisiones grandes).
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

raiz="$(cd "$(dirname "$0")/.." && pwd)"

case "$modo" in
  review)
    sandbox="read-only"
    destino="$raiz"
    ;;
  write)
    sandbox="workspace-write"
    # CODEX_WORKTREE=<nombre> permite un segundo worktree de Codex en .worktrees/<nombre>
    # (D-027: hasta dos bloques de Codex en paralelo). Por defecto, .worktrees/codex.
    wt="${CODEX_WORKTREE:-codex}"
    if [[ ! "$wt" =~ ^codex[A-Za-z0-9_-]*$ ]]; then
      echo "CODEX_WORKTREE inválido: $wt (debe empezar por 'codex' y no contener rutas)" >&2; exit 1
    fi
    destino="$raiz/.worktrees/$wt"
    if [[ ! -d "$destino" ]]; then
      echo "No existe el worktree de Codex. Créalo con: git worktree add .worktrees/codex -b codex/<ID>-<descripcion> main" >&2
      exit 1
    fi
    rama="$(git -C "$destino" branch --show-current)"
    if [[ "$rama" != codex/* ]]; then
      echo "El worktree de Codex está en la rama '$rama'; debe ser codex/<ID>-..." >&2
      exit 1
    fi
    if [[ "$(cd "$destino" && pwd -P)" == "$(cd "$raiz" && pwd -P)" ]]; then
      echo "El destino de escritura coincide con la carpeta principal; operación rechazada." >&2
      exit 1
    fi
    # Contención: sin enlaces, físicamente bajo .worktrees, del mismo repositorio y registrado
    # como worktree (un enlace o junction a otro repositorio en una rama codex/... se rechaza).
    # Se compara con la raíz FÍSICA: si .worktrees fuera un enlace/junction, ambos lados resolverían fuera.
    raiz_fisica="$(cd "$raiz" && pwd -P)"
    if [[ -L "$raiz/.worktrees" || -L "$destino" || "$(cd "$destino" && pwd -P)" != "$raiz_fisica/.worktrees/$wt" ]]; then
      echo "El worktree de Codex no está físicamente en .worktrees/$wt (enlace o ruta externa); operación rechazada." >&2
      exit 1
    fi
    comun_raiz="$(cd "$raiz" && cd "$(git rev-parse --git-common-dir)" && pwd -P)"
    comun_dest="$(cd "$destino" && cd "$(git rev-parse --git-common-dir)" && pwd -P)"
    if [[ "$comun_raiz" != "$comun_dest" ]]; then
      echo "El worktree de Codex pertenece a otro repositorio; operación rechazada." >&2
      exit 1
    fi
    top_dest="$(git -C "$destino" rev-parse --show-toplevel)"
    if ! git -C "$raiz" worktree list --porcelain | grep -qixF "worktree $top_dest"; then
      echo "El destino no está registrado como worktree de este repositorio; operación rechazada." >&2
      exit 1
    fi
    ;;
  *) echo "Modo inválido: $modo (usar review | write)" >&2; exit 1 ;;
esac

# Sin paginador: un `git diff` largo abriría `less` y Codex quedaría esperando una tecla.
export GIT_PAGER=cat PAGER=cat

# El paquete MCP for Unity registra `unityMCP` en ~/.codex/config.toml por su cuenta.
# Las herramientas MCP no pasan por el sandbox: se desactivan para que Codex no opere
# el Editor (D-006: solo Claude lo hace).
args=(exec -s "$sandbox" -C "$destino" -c "mcp_servers.unityMCP.enabled=false")
[[ -n "$salida" ]] && args+=(-o "$salida")
# Esfuerzo de razonamiento opcional: CODEX_EFFORT=low|medium|high|xhigh tools/codex.sh ...
if [[ -n "${CODEX_EFFORT:-}" ]]; then
  case "$CODEX_EFFORT" in
    low|medium|high|xhigh) args+=(-c "model_reasoning_effort=\"$CODEX_EFFORT\"") ;;
    *) echo "CODEX_EFFORT inválido: $CODEX_EFFORT (low | medium | high | xhigh)" >&2; exit 1 ;;
  esac
fi

if [[ -n "${CODEX_RESUME:-}" ]]; then
  if [[ ! "$CODEX_RESUME" =~ ^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$ ]]; then
    echo "CODEX_RESUME inválido: $CODEX_RESUME (UUID de la línea «session id:»)" >&2; exit 1
  fi
  # La sesión debe haberse abierto en el mismo destino (modo/worktree): evita retomar contexto ajeno.
  sesion="$(find "$HOME/.codex/sessions" -name "*$CODEX_RESUME*.jsonl" 2>/dev/null | head -1)"
  cwd_sesion="$(head -c 4000 "${sesion:-/dev/null}" | grep -o '"cwd":"[^"]*"' | head -1 | sed 's/"cwd":"//; s/"$//; s/\\\\/\//g')"
  cwd_dest="$(cd "$destino" && pwd -W 2>/dev/null || pwd)"
  if [[ -z "$sesion" || "${cwd_sesion,,}" != "${cwd_dest,,}" ]]; then
    echo "CODEX_RESUME: la sesión no existe o no se abrió en $cwd_dest (era '${cwd_sesion:-?}'); usa el mismo modo y worktree." >&2; exit 1
  fi
  # `exec resume` no acepta -s/-C/-o: sandbox por configuración, cwd del destino y
  # mensaje final (stdout) al archivo de salida. El contexto de AGENTS.md ya está en la sesión.
  rargs=(exec resume -c "sandbox_mode=\"$sandbox\"" -c "mcp_servers.unityMCP.enabled=false")
  [[ -n "${CODEX_EFFORT:-}" ]] && rargs+=(-c "model_reasoning_effort=\"$CODEX_EFFORT\"")
  [[ -n "$salida" ]] && salida="$(cd "$(dirname "$salida")" && pwd)/$(basename "$salida")"
  cd "$destino"
  if [[ -n "$salida" ]]; then
    "$codex_bin" "${rargs[@]}" "$CODEX_RESUME" "$prompt" | tee "$salida"
  else
    "$codex_bin" "${rargs[@]}" "$CODEX_RESUME" "$prompt"
  fi
  exit "${PIPESTATUS[0]}"
fi

"$codex_bin" "${args[@]}" "Lee AGENTS.md antes de responder. $prompt"
