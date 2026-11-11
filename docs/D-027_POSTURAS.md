# D-027 — Posturas de Claude y Codex sobre el ritmo de trabajo

**Contexto (usuario, 2026-11-11):** la entrega del proyecto está planeada para el **2026-12-10** y pide que Claude y Codex trabajen en conjunto con avances más rápidos y extensos. Estado al decidir: F0, F1 y F2-01..F2-06 completadas; F2-07 a falta de P-28; F3 y F4 sin empezar; F3-01 a la espera del App ID de Photon.

Las dos posturas se redactaron por separado (D-015, modo 4). El usuario vio ambas y aprobó la propuesta consolidada el 2026-11-11 (D-027 en `docs/DECISIONES.md`).

## Postura de Claude
- El MVP (F0–F4) cabe en el plazo si F3 arranca esta semana; la campaña F5 no cabe además del MVP.
- Lo que más frena es detenerse a preguntar antes de cada tarea: aprobar por fase y parar solo por decisiones de alcance, acciones que solo puede hacer el usuario (App ID, pruebas manuales, foco en Unity) e integración a `main`.
- Codex siempre ocupado en paralelo: mientras Claude integra y prueba la tarea N en el Editor, Codex escribe la N+1 en su worktree. Adelantos posibles sin App ID ni Editor: autoridad de F3-02, plan de F3-07 y código del menú de F4-01.
- Pruebas manuales del usuario en lote al cierre de cada fase.
- Mantener: revisión de Codex antes de `main`, prueba en Unity de todo el código de Codex y registros con evidencia.
- Calendario: F2 cerrada el 12 nov; F3 del 12 al 27 nov; F4 del 28 nov al 4 dic; margen del 5 al 9 dic; punto de control el 24 nov.

## Postura de Codex (texto íntegro, `tools/codex.sh review`, 2026-11-11)
**Mi postura: F0–F4 cabe hasta el 10 de diciembre, con riesgo alto concentrado en F3.** La estimación presupone dedicación diaria, App ID disponible esta semana y acceso frecuente a dos equipos para probar.

1. **Proceso.** Mantendría revisión antes de `main`, pruebas observadas en Unity, propiedad exclusiva del Editor y registros a cargo de Claude. Cambiaría:

   - Sustituir «preguntar antes de cada tarea» del Punto de retorno por autorización semanal de un lote con IDs, archivos, base y aceptación. Es la espera más prescindible.
   - Claude integra y prueba mientras Codex implementa otro bloque independiente; máximo dos bloques pendientes de integración.
   - Integrar unidades revisadas y probadas diariamente. Acumular todo F2 mientras `main` permanece en F1 aumenta el riesgo y retrasa las bases útiles.
   - Revisar únicamente el diff añadido después de corregir hallazgos; conservar base/HEAD y resolución.
   - Unificar el límite contradictorio de revisiones: D-019 indica tres minutos; el retorno, 1500–2700 segundos. Ajustarlo al tamaño del cambio, manteniendo la revisión obligatoria.
   - Mantener registros en lote según D-019 y evitar transcribir conversaciones completas.

   Estas son propuestas de cambio; las reglas vigentes siguen aplicando.

2. **Trabajo que puedo adelantar ya**, mediante delegación y actualizando primero el worktree a una base F2 revisada. Rutas propuestas relativas a `Assets/01_Scripts/`:

   - **F3-02:** `docs/Networking/F3-02_AUTORIDAD.md`: matriz de autoridad, ciclo de sesión, desconexiones y decisiones pendientes de validación.
   - **F3-03/F4-01:** `Contracts/ISessionGateway.cs`, `Contracts/SessionSnapshot.cs`, `UI/MainMenuPresentation.cs`: estados, errores y navegación con transporte simulado.
   - **F3-04/F3-05:** `Networking/NetworkInputBuffer.cs`, `Networking/CommandDeduplicationWindow.cs`: conservación de pulsaciones, generaciones y duplicados, sin depender todavía de Fusion.
   - **F3-06/F4-02:** `UI/CompanionPresentation.cs`; adaptar el `HudPresenter.cs` existente para consumir estados confirmados. Aprovechar el HUD actual.
   - **F4-03:** `UI/GameplayAudioPresenter.cs`, conectado por eventos; Claude aporta clips y conexiones.
   - **F3-07/F4-05..07:** planes nuevos en `docs/QA/F3/` y `docs/QA/F4/`, más pruebas pertinentes en `Assets/Tests/`.

   Son adelantos parciales. SDK, assemblies, importación, escenas, pruebas y build corresponden a Claude; sin Editor no certificaría ninguno.

3. **Calendario propuesto:**

   - **11–13 noviembre:** cerrar P-28/F2, revisión de registros, actualizar bases, SDK y configuración; preparar contratos y menú.
   - **14–20:** F3-03..05; demostrar cuanto antes dos jugadores moviéndose y manipulando una caja.
   - **21–27:** F3-06/07; completar menú, HUD y feedback en paralelo.
   - **28 noviembre–3 diciembre:** build, auditoría, demostración y cierre F4.
   - **4–9 diciembre:** margen exclusivo para defectos y regresión.
   - **10:** entrega.

   El mayor riesgo es adaptar movimiento, física y restauraciones a autoridad real con latencia. Si el 20 no funciona esa prueba mínima, el calendario queda comprometido.

4. **Recortes:** primero decoración, música, variedad de sonidos y efectos, animaciones y balance fino. Conservaría legibilidad, menú mínimo y HUD. No eliminaría pruebas, recuperación ni cooperativo: quitar 2P supondría renegociar el MVP, no completarlo.

No modifiqué archivos.

## Diferencias y resolución
| Punto | Claude | Codex | Adoptado en D-027 |
|---|---|---|---|
| Unidad de aprobación | Por fase | Lote semanal con IDs, archivos y aceptación | Lote semanal |
| Integración a `main` | Al cerrar cada fase | Continua, por unidad revisada y probada | Continua |
| Bloques de Codex sin integrar | Sin límite | Máximo dos | Máximo dos |
| Punto de control | 24 nov | 20 nov (dos jugadores moviéndose y manipulando una caja) | 20 nov |
| Margen final | 5–9 dic | 4–9 dic | 4–9 dic |
| Límite de tiempo de la revisión | — | Según el tamaño del cambio (D-019 dice 3 min; en la práctica 25–45 min) | Según el tamaño del cambio |
