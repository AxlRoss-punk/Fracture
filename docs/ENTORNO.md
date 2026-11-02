# F0-02 — Diagnóstico del entorno de desarrollo

**Fecha:** 2026-11-01 · **Responsable:** DIR (Claude) · **Equipo:** computadora principal del usuario
**Método:** comandos ejecutados en la terminal del proyecto y documentación oficial de Photon (fuentes al final). No se instaló nada durante esta tarea.

## 1. Versiones detectadas
| Componente | Versión | Estado | Evidencia |
|---|---|---|---|
| Unity Editor | **6000.5.6f1** (Unity 6.5) | ✔ Instalado | `C:\Program Files\Unity\Hub\Editor\6000.5.6f1` |
| Módulo Windows Build Support | Mono (x64, x86, ARM64; development y release) | ✔ Suficiente para el MVP | `PlaybackEngines\windowsstandalonesupport\Variations` |
| Módulo IL2CPP para Windows | — | No instalado (opcional) | Sin variantes `il2cpp` |
| Unity Hub | Instalado | ✔ | `C:\Program Files\Unity Hub\Unity Hub.exe` |
| Unity CLI | 1.0.0-beta.13 | ✔ | `unity --version` |
| Licencia Unity | Unity Personal (sesión: cuenta del usuario) | ✔ | `unity auth status`, `unity license` |
| VS Code | 1.144.0 | ✔ | `code --version` |
| Extensión Unity para VS Code | `visualstudiotoolsforunity.vstuc` 1.3.2 | ✔ | `code --list-extensions` |
| C# / C# Dev Kit | `ms-dotnettools.csharp` 2.160.4 / `csdevkit` 3.40.215 | ✔ | `code --list-extensions` |
| .NET SDK | 10.0.401 | ✔ | `dotnet --version` |
| Servidor de lenguaje C# | `csharp-ls` 0.28.0 | ✔ | `dotnet tool list --global` |
| Git / Git LFS | 2.55.0 / 3.7.1 | ✔ | `git --version`, `git lfs version` |
| GitHub CLI | 2.102.0 (cuenta activa AxlRoss-punk) | ✔ | `gh --version`, `gh auth status` |
| Repositorio remoto | `github.com/AxlRoss-punk/Fracture` (privado) | ✔ | `git remote get-url origin` |
| Python / uv | 3.14.7 / 0.12.19 | ✔ | Requeridos por UnityMCP |
| Servidor UnityMCP | `mcpforunityserver` 10.2.0 | ✔ Conectado | `claude mcp get UnityMCP` |
| Paquete Unity MCP (`com.coplaydev.unity-mcp`) | — | Pendiente: se instala al crear el proyecto (F0-03) | — |
| Codex (CLI de la extensión) | codex-cli 0.164.0-alpha | ✔ | `tools/codex.sh` probado |
| **Photon Fusion 2 SDK** | — | **No instalado** (aún no existe proyecto Unity) | Ver sección 2 |

## 2. Photon Fusion 2: compatibilidad
| Dato | Valor |
|---|---|
| Versión estable más reciente | **Fusion 2.1.3** (build 2390, 17/09/2026) |
| Rama anterior | Fusion 2.0.13 (build 2379, 16/09/2026) |
| Compatibilidad con Unity 6000.5 | ✔ Corregida en Fusion 2.1 build 2159 (25/06/2026): *«Fixed: SDK compilation and compatibility with Unity 6000.5»*. La 2.1.3 la incluye. La 2.0.13 también trae *«Fixed: Unity 6.5 compile issues»* |
| Versiones de Unity listadas en la página de descarga | 2021.3.45, 2022.3.45, 6.0.x, 6.3.x (la página no actualizó su lista; la compatibilidad con 6.5 está en las notas de versión) |
| Multiplayer Play Mode (2 clientes en un Editor) | ✔ Soportado; build 2390 corrige un error de MPPM con `NetworkProjectConfig` |
| Distribución | `.unitypackage` desde la página de descargas de Photon |
| Requisitos | **App ID de Fusion 2** creado en el Photon Dashboard; Asset Serialization en *Force Text* |
| Ruta de actualización | Quien ya usa 2.0 debe pasar a la 2.0.x más reciente antes de la 2.1; no aplica a un proyecto nuevo |

**Recomendación:** usar **Fusion 2.1.3** con Unity **6000.5.6f1**. El proyecto es nuevo, así que puede empezar directamente en 2.1. Si en F3-01 apareciera un error de compilación con 6.5, la alternativa es Unity 6.3 LTS (`6000.3.27f2`, disponible para instalar), que figura en la lista oficial.

## 3. Hardware (para medir el rendimiento en F4-05)
| Componente | Valor |
|---|---|
| CPU | Intel Core i7-14700HX |
| RAM | 32 GB |
| GPU | NVIDIA GeForce RTX 5060 Laptop (driver 32.0.15.9215) + Intel UHD Graphics |
| Sistema operativo | Windows 11 Home 10.0.26300 |
| Espacio libre en D: | 366 GB |

## 4. Faltantes y acciones
| # | Faltante | Quién | Cuándo |
|---|---|---|---|
| 1 | Crear cuenta de Photon (si no existe) y un **App ID de Fusion 2** en el Photon Dashboard | **Usuario** (no compartir el App ID por chat ni subirlo a Git sin decidirlo) | Antes de F3-01 |
| 2 | Descargar e importar Fusion 2.1.3 | Claude, con aprobación | F3-01 |
| 3 | Instalar el paquete Unity MCP en el proyecto | Claude | F0-03 |
| 4 | Módulo IL2CPP para Windows | Opcional; solo si se requiere | F4-04 |

Ningún faltante bloquea F0-03.

## 5. Proyecto Unity creado (F0-03)
| Dato | Valor |
|---|---|
| Carpeta | `D:\RV\Fracture` (raíz del repositorio; ruta corta y solo ASCII) |
| Editor / plantilla | 6000.5.6f1 · **Universal 3D** (`com.unity.template.urp-blank` 17.1.0) |
| Render pipeline | URP 17.5.0 (`Assets/Settings/PC_RPAsset` y `Mobile_RPAsset`) |
| Entrada | Input System 1.20.0, `activeInputHandler: 1` (solo el sistema nuevo) |
| Paquetes útiles ya incluidos | AI Navigation 2.0.14, Test Framework 1.7.0, uGUI 2.5.0 |
| Paquete añadido | `com.coplaydev.unity-mcp` fijado en `#v10.2.0` (misma versión que el servidor) |
| Ajustes | `companyName: AxlRoss`, `productName: FRACTURE`; eliminado el contenido tutorial de la plantilla (`TutorialInfo`, `Readme.asset`) |
| Carpetas creadas (según `RESPONSABLES.md`) | `Assets/Scripts/{Gameplay,Physics,Networking,AI,Missions,UI}`, `Assets/Tests`, `Assets/UI`, `Assets/Audio` |
| Servidor UnityMCP | Pasado a ámbito de proyecto (`.mcp.json`): la configuración local no cargaba porque VS Code abre la sesión como `d:\RV\Fracture` |

**Prueba «Proyecto abre sin errores»:**
1. Apertura en modo batch desde `D:\RV\Fracture`: 59 paquetes registrados, compilación correcta, salida con código 0 y **0 errores** en el log.
2. Apertura en el Editor con ventana: `Logs/Editor.log` con **0 errores y 0 advertencias**.

**Incidencia resuelta:** al crear el proyecto en una ruta temporal muy larga, los `.urtshader` de URP Core superaron el límite de 260 caracteres de Windows y su importación fallida quedó en la caché `Library` («Host type is not matching any asset type»). Se regeneró `Library` desde la ruta corta y el error desapareció. **Regla:** no abrir ni clonar el proyecto en rutas largas.

**Nota de seguridad:** el log del Editor muestra `Now listening on: http://localhost:80` (componente interno de Unity, antes de cargar scripts del proyecto). Se comprobó con `Get-NetTCPConnection` que no hay ningún proceso escuchando en el puerto 80; además apunta solo a `localhost`.

**Resuelto (2026-11-01, `0765445`):** retirados Multiplayer Center, Visual Scripting, Version Control, Timeline y Rider (54 paquetes). Texto original del pendiente: la plantilla incluye paquetes que el MVP no usa (Multiplayer Center, que no aporta nada a Photon; Visual Scripting; Version Control/collab-proxy; Timeline; integración con Rider). Se pueden retirar en una limpieza aprobada, sin tocar los módulos integrados de los que dependen otros paquetes (p. ej. Unity MCP usa Physics 2D).

**Hallazgos de la revisión cruzada de Codex (2026-11-01):**
- `runInBackground`: **activado** (`runInBackground: 1`, `0765445`, vía UnityMCP). Queda pendiente probar la pérdida de foco en una build de host y cliente (F3-07).
- Física en red: evaluar en F3-01/F3-05 el **Physics Addon 2.1** de Fusion (`NetworkRigidbody`, `RunnerSimulatePhysics`) con un único responsable de avanzar la física, para no duplicar fuerzas aplicadas en `FixedUpdate`. No cambiar ahora el paso fijo (0,02 s).
- Smart Merge y Git LFS dependen de configuración local que no viaja con un clon: documentarlo en F0-04.
- App ID de Photon: la regla de `.gitignore` está comentada; en F3-01 fijar la ruta real y activarla **antes** de introducir el App ID.

## Fuentes
- Photon Fusion 2, descarga del SDK: https://doc.photonengine.com/fusion/current/getting-started/sdk-download
- Photon Fusion 2.1, notas de versión: https://doc.photonengine.com/fusion/current/getting-started/release-notes/release-notes-2-1
- Photon Fusion 2.0, notas de versión: https://doc.photonengine.com/fusion/v2/getting-started/release-notes/release-notes-2-0
