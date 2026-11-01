# Git del proyecto FRACTURE (F0-04)

## Repositorio
- Remoto: `https://github.com/AxlRoss-punk/Fracture` (privado). Rama estable: `main`.
- Identidad de commits (configuración local del repo): `AxlRoss <axl.univa@gmail.com>`. Sin firmas, co-autores ni menciones de IA.

## Preparar un clon nuevo
1. **Antes de clonar:** instalar Git LFS y ejecutar una vez `git lfs install` (global), además del Editor de Unity indicado en `ProjectSettings/ProjectVersion.txt` (hoy 6000.5.6f1).
2. Clonar en una **ruta corta y solo ASCII** (p. ej. `D:\RV\Fracture`). Las rutas largas rompen la importación de URP (límite de 260 caracteres de Windows; ver `ENTORNO.md` §5).
3. Desde **Git Bash** en la raíz del clon: `bash tools/setup-git.sh`. Configura los hooks de Git LFS del repo y el driver UnityYAMLMerge, que `.gitattributes` referencia pero no puede incluir. Si el Editor está en otra carpeta: `UNITY_EDITOR_DIR="D:/Unity/6000.5.6f1/Editor" bash tools/setup-git.sh` (con comillas si la ruta tiene espacios). Si ya había hooks propios, el script avisa; combinarlos con `git lfs install --manual`.
4. `git lfs pull` **antes de abrir Unity**, para que no se importen punteros de LFS en lugar de los archivos reales.
5. Photon: configurar el App ID localmente según F3-01. **Hoy no está protegido:** la regla de `.gitignore` está comentada hasta conocer la ruta real del asset. No introducir el App ID antes de F3-01.

## Qué se versiona
| Sí | No (`.gitignore`) |
|---|---|
| `Assets/` con sus `.meta`, `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/` | `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Build/`, `Builds/` |
| `docs/`, `tools/`, `AGENTS.md`, `CLAUDE.md`, `.mcp.json`, `.claude/settings.json`, `.vscode/settings.json` y `extensions.json` | `*.csproj`, `*.sln`, `*.slnx` (los genera Unity), `.claude/settings.local.json`, `/.worktrees/`, `*.log`, carpetas `*_BackUpThisFolder_ButDontShipItWithYourGame/` y `*_BurstDebugInformation_DoNotShip/` |
| — | `*.unitypackage` y su `.meta`: los paquetes se importan y se versiona lo importado, no el instalador (p. ej. el SDK de Fusion) |

- **Git LFS (lista explícita en `.gitattributes`):** imágenes (`png`, `jpg`, `jpeg`, `tga`, `psd`, `tif`, `tiff`, `exr`, `hdr`), modelos (`fbx`, `obj`, `blend`), audio (`wav`, `mp3`, `ogg`, `aif`, `aiff`, `flac`), video (`mp4`, `mov`), fuentes (`ttf`, `otf`) y binarios (`dll`, `so`, `a`, `zip`). Para un formato nuevo, añadirlo a la lista **antes** del primer commit de ese archivo. Escenas, prefabs y YAML nunca van a LFS.
- **Smart Merge:** `.unity`, `.prefab`, `.asset`, `.mat`, `.anim`, `.controller`, `.physicMaterial` y `.meta` se mezclan con UnityYAMLMerge (`merge -h -p --force --fallback none`). Probado el 2026-11-01: dos ramas que editan líneas contiguas de `PC_RPAsset.asset` se mezclan solas (el merge de texto normal da conflicto) y un cambio del mismo valor queda como conflicto real, sin colgarse.
- Todo `.cs` nuevo se versiona **junto con su `.meta`** (GUID estable).
- **Builds:** generarlas en `Builds/` (ignorada), nunca dentro de `Assets/`.

## Ramas y flujo
- `claude/<ID>-<descripcion>` para Claude y `codex/<ID>-<descripcion>` para Codex, siempre desde `main`.
- Codex trabaja en el worktree `.worktrees/codex` (D-015). Claude revisa e integra a `main` con `merge --no-ff`.
- Commits en Conventional Commits, en español, con el ID: `feat(F1-01): ...`, `docs(F0-04): ...`, `fix(...)`, `chore: ...`.
- Antes de integrar: revisión cruzada registrada en `PROGRESO.md` con el commit revisado.
