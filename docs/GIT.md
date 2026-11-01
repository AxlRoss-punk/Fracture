# Git del proyecto FRACTURE (F0-04)

## Repositorio
- Remoto: `https://github.com/AxlRoss-punk/Fracture` (privado). Rama estable: `main`.
- Identidad de commits (configuración local del repo): `AxlRoss <axl.univa@gmail.com>`. Sin firmas, co-autores ni menciones de IA.

## Preparar un clon nuevo
1. Clonar en una **ruta corta y solo ASCII** (p. ej. `D:\RV\Fracture`). Las rutas largas rompen la importación de URP (límite de 260 caracteres de Windows; ver `ENTORNO.md` §5).
2. Tener instalado Git LFS y el Editor de Unity indicado en `ProjectSettings/ProjectVersion.txt` (hoy 6000.5.6f1).
3. Ejecutar `tools/setup-git.sh`. Configura los hooks de Git LFS y el driver UnityYAMLMerge, que `.gitattributes` referencia pero no puede incluir.
4. Si se usa Photon: configurar el App ID localmente según F3-01 (no se versiona).

## Qué se versiona
| Sí | No (`.gitignore`) |
|---|---|
| `Assets/` con sus `.meta`, `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/` | `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Build/`, `Builds/` |
| `docs/`, `tools/`, `AGENTS.md`, `CLAUDE.md`, `.mcp.json`, `.claude/settings.json`, `.vscode/settings.json` y `extensions.json` | `*.csproj`, `*.sln`, `*.slnx` (los genera Unity), `.claude/settings.local.json`, `/.worktrees/` |

- **Git LFS:** imágenes, audio, modelos 3D, fuentes, binarios y `.unitypackage` (lista en `.gitattributes`).
- **Smart Merge:** `.unity`, `.prefab`, `.asset`, `.mat`, `.anim`, `.controller`, `.physicMaterial` y `.meta` se mezclan con UnityYAMLMerge.
- Todo `.cs` nuevo se versiona **junto con su `.meta`** (GUID estable).

## Ramas y flujo
- `claude/<ID>-<descripcion>` para Claude y `codex/<ID>-<descripcion>` para Codex, siempre desde `main`.
- Codex trabaja en el worktree `.worktrees/codex` (D-015). Claude revisa e integra a `main` con `merge --no-ff`.
- Commits en Conventional Commits, en español, con el ID: `feat(F1-01): ...`, `docs(F0-04): ...`, `fix(...)`, `chore: ...`.
- Antes de integrar: revisión cruzada registrada en `PROGRESO.md` con el commit revisado.
