# INICIO RÁPIDO — WINDOWS / CLAUDE

1. Extrae esta carpeta completa dentro de la ruta donde se alojará el videojuego. Por ejemplo, `D:\Proyectos\FRACTURE` (solo ejemplo; elige y confirma tu ruta).
2. **Conserva juntos** `docs/FRACTURE_Reality_Warfare_GDD_v1.0.docx`, `docs/CHECKLIST_MVP.md`, `docs/CHECKLIST_MVP.docx`, `docs/MVP.md` y `docs/PROGRESO.md`.
3. Abre PowerShell en la raíz del paquete (o abre esa carpeta en VS Code).
4. Si Claude Code CLI está instalado, inicia `claude`. Si no lo está, consulta documentación oficial e instala con tu autorización.
5. Copia y pega el contenido de `PROMPT_MAESTRO_CLAUDE.md` o di a Claude: «Lee el prompt maestro y comienza por F0-01».
6. Claude puede leer/escribir archivos y ejecutar comandos sujetos a permisos. Usa `/permissions` para autorizar comandos necesarios. El modo **Auto** es una alternativa con verificaciones de seguridad si está disponible; no uses `--dangerously-skip-permissions` en tu sistema principal.
7. Si necesitas GUI de Unity, habilita Computer Use de Claude Desktop **solo si tu versión/plan lo admite** y confirma cada aplicación. De lo contrario, Claude Code preparará scripts y tú podrás ejecutar las verificaciones gráficas en Unity.
8. Si las carpetas se extraen dentro de un proyecto Unity existente, **fusiona con cuidado**: no reemplaces `Assets`, `Packages` ni `ProjectSettings` existentes. Verifica Git antes de aplicar cambios.
9. Cada sesión abre el checklist y el progreso; detente ante solicitudes de permisos o cambios de alcance.

Este paquete es una **preparación de agentes, planificación y especificación del MVP**, no un videojuego ya compilado o un control remoto de tu computadora.
