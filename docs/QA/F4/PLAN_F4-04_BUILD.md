# F4-04 — Verificación del ejecutable Windows

2026-11-12. Plan pendiente de ejecución por Claude/QA; no certifica una build. Base inspeccionada: `e971b8112ec8e43f0591aa36cafb9a344f511c82`. Dependencias: F4-01/F4-02 revisadas, cambios del relevo importados y probados en Unity. D-033: individual en `Mision_Laboratorio`, cooperativo en `Sala_Prueba_Red`.

## Preparación en Unity (Claude)

- [ ] Importar los scripts y sus `.meta`, compilar y ejecutar EditMode. Registrar versión de Unity, Fusion, commit y modificaciones locales incluidas.
- [ ] Resolver los hallazgos bloqueantes de [la revisión F4-01/02](REVISION_CODEX_F4-01-02.md) y verificar el bloque A en red antes de empaquetar.
- [ ] Seleccionar Windows x86_64 en el perfil de build activo; anotar backend, API gráfica, calidad y si es Development Build. La configuración observada en disco no prueba qué perfil usará el Editor.
- [ ] Confirmar las escenas habilitadas y el orden efectivo del perfil: **0 `Menu_Principal`**, 1 `Mision_Laboratorio`, 2 `Sala_Prueba_Red`. El archivo `EditorBuildSettings.asset` también incluye `Sandbox_Laboratorio` en índice 3; registrar si se incluye como diagnóstico. No cambiar nombres usados por `LoadScene`.
- [ ] Confirmar prefabs Fusion registrados y ensamblado `Fracture.Networking.Fusion` en el weaving; comprobar avatares, cajas, Centinela y misión en la build.
- [ ] El usuario/Claude configura el App ID en su copia de trabajo antes de compilar. Confirmar que la configuración se incluye en el ejecutable **mediante crear/unirse desde la build**, sin copiar el identificador a evidencias, chat o Git. El archivo ignorado no aparece automáticamente al preparar otro worktree.
- [ ] Generar una carpeta nueva de salida dentro del proyecto, identificada por versión; conservar los intentos anteriores. Empaquetar `.exe`, directorio `_Data` y demás archivos producidos, no solo el `.exe`.
- [ ] Registrar nombre del paquete, tamaño y SHA-256; incluir una guía breve de inicio, controles, nombre de sala y regreso al menú. El paquete F3-07 anterior al menú no constituye evidencia de F4-04.

## Prueba desde la carpeta distribuida

Ejecutar con teclado y ratón reales, primero sin Unity abierto y después en un segundo Windows sin proyecto/Editor. Usar el mismo paquete en host y cliente para la aceptación; probar por separado cualquier compatibilidad con la build antigua de F3-07.

| ID | Acción y resultado exigido | Evidencia pendiente |
|---|---|---|
| B-01 | Doble clic sin argumentos: aparece `Menu_Principal`, sin consola ni ruta al proyecto necesarias. | Captura y registro de inicio |
| B-02 | Individual → caminar, mirar, correr, saltar, empuje/gravedad, E sobre dos estabilizadores, salida y victoria; F10 vuelve al menú. Repetir Individual desde ese menú. | Vídeo 1P y `Player.log` |
| B-03 | Cooperativo → Crear; segundo equipo → Unirse con igual nombre. Dos avatares y HUD local/compañero correctos, misión común. | Capturas de ambos y logs separados |
| B-04 | Nombre vacío/blanco/control rechazado; sala inexistente y llena muestran causa y permiten reintentar. No usar un cliente adicional como requisito de juego: solo como intento de admisión. | Secuencia y errores observados |
| B-05 | Salir del cliente deja al host jugando; volver a entrar usa inicio y progreso actual. Salir del host lleva al cliente al menú con aviso (D-014). | Vídeo/log por rol |
| B-06 | R individual/checkpoint y R común; después de victoria, R inicia otra misión. Probar conexiones pendientes durante victoria/reinicio (D-029). | Cronología por tick y ambos logs |
| B-07 | Volver al menú desde la sala cierra el runner; crear/unirse de nuevo funciona sin avatares, entrada ni conexiones residuales. Doble clic en Volver no duplica cargas. | Registro de cierre y segunda sesión |
| B-08 | Menú y HUD legibles en 1024×768 (valor inicial observado), 1280×720 y resolución nativa del equipo, en ventana y pantalla completa disponibles. No confundir resolución del Editor con la del ejecutable. | Capturas, dimensiones y escala |
| B-09 | Cursor visible y clics útiles en menú; comprobar captura/liberación en 1P y giro con botón derecho en coop. Esc, Alt+Tab y retorno no dejan movimiento, E, R ni clics pendientes. | Prueba manual con foco |
| B-10 | Menú → Salir termina el proceso; cerrar la ventana durante conexión/partida no deja runner vivo. En coop el otro equipo cumple D-014. | Hora de cierre y log final |

## Registros y cierre

- [ ] Conservar `Player.log` de **cada proceso** antes de iniciar otro. Ruta Windows por defecto: `%USERPROFILE%\AppData\LocalLow\<companyName>\<productName>\Player.log`; los ajustes actuales indican `AxlRoss\FRACTURE`, mientras la guía antigua F3-07 cita `DefaultCompany\Fracture`. Confirmar la ruta del paquete que realmente se ejecuta.
- [ ] Para dos procesos en el mismo PC, usar rutas `-logFile` distintas y anotarlas; no aceptar un log sobrescrito como evidencia de ambos roles. Reservar `-fracture-report` para diagnóstico y consignarlo; los argumentos automáticos no sustituyen clics reales.
- [ ] Archivar captura, logs, guía y resumen en `docs/QA/F4/evidencias/`, con fecha, equipo, rol, commit y hash del paquete. No registrar el App ID.
- [ ] Registrar cada B-01..B-10 como aprobado/fallido/no verificado. F4-04 solo puede cerrarse tras ejecución observada del paquete; FPS y asignaciones se auditan con [F4-05](PLAN_F4-05_AUDITORIA.md).
