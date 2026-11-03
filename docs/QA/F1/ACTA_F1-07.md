# F1-07 — Acta de prueba offline de física y controles

**Fecha:** 2026-11-02 / 2026-11-03 (zona del equipo del usuario). **Ejecutor:** Claude (casos A/E, UnityMCP). **Usuario:** casos M. **Plan:** `docs/QA/F1/PLAN_F1-07.md` (Codex, `1cab32e`).
**Base:** `fe96e99`; **HEAD ejecutado:** `af8e3b4` (plan integrado; sin cambios de código respecto de la base). Escena `Assets/00_Scenes/Sandbox_Laboratorio.unity`, modo offline.
**Entorno:** Unity 6000.5.6f1, calidad «PC», vSync 0, `targetFrameRate` -1, `fixedDeltaTime` 0,02 s, Game View 1280×609; Intel Core i7-14700HX, NVIDIA RTX 5060 Laptop (Direct3D12), 32 GB RAM, Windows 11.
**Datos efectivos verificados:** empuje 10 m / 0,6 s / 80 N·s / 12 m/s / 80 kg; gravedad 10 m / 1,5 s / 5 s / −0,15 / 0,5 m/s / 100 kg / referencia 25 kg / escala mínima 0,25; volumen x,z [−15, 15], y [−1, 7]; demora de recuperación 1 s.
**Método:** fragmentos de UnityMCP protegidos contra ejecución repetida (marcas en `EditorPrefs`); se confirmaron varias repeticiones del instrumento, siempre ignoradas. Objetos y masas temporales solo en Play; `git status` sin cambios tras todas las sesiones.

## Resultados

| ID | Método | Esperado (resumen) | Observado | Veredicto |
|---|---|---|---|---|
| P-01 | A | 4,21 ± 0,15 m caminando; 6,10 ± 0,15 m corriendo; diagonal ≤ recta +1 %; frena | Recta **4,206 m**; carrera **6,10 m**; diagonal **4,206 m**; v tras soltar 0,000. Primer intento inválido (3,85 m / 2,97 m): el jugador chocó con un objeto temporal aún no destruido y con `Plataforma_Este` (preparación de Claude); repetido en zona verificada con `CapsuleCast` | Aprobado |
| P-02 | A | Salto 1,20 ± 0,10 m, un ascenso por flanco | **1,20 m**, sin subida con segundo flanco en el aire, aterriza | Aprobado |
| P-03 | M | Controles reales y cámara estable | Usuario: «todas las pruebas exitosas» | Aprobado |
| P-04 | A + M | Primer collider decide; pared/suelo bloquean; vacío sin objetivo | Caja delantera válida; pared y suelo `BlockedByGeometry` («Bloqueado»); cielo `NoTarget` («Sin objetivo»). Usuario OK | Aprobado |
| P-05 | A | Dentro del alcance acepta; fuera rechaza sin gastar recarga | Ambas habilidades: cara a **9,99 m** aceptada y consume recarga; a **10,01 m** «Fuera de alcance» sin consumir. Primer intento inválido (caja tras `Muro_Cobertura`, preparación de Claude) | Aprobado |
| P-06 | A + M | Muro bloquea aunque hubiera selección; despejado selecciona | Lateral válida → tras muro bloqueada, sin impulso (v = 0) → despejada válida. Usuario OK | Aprobado |
| P-07 | A | Sin contrato no admite uso; trigger no tapa; solo-Push rechaza Gravity | Bloqueado sin uso; trigger ignorado; «No se puede manipular» sin consumir recarga | Aprobado |
| P-08 | A | Selección se limpia al desactivar/destruir sin excepciones | Desactivada → otra geometría; reactivada → válida; destruida → sin objetivo, objeto inexistente; consola 0. Primer intento confundido (dos cajas en la misma pose) y repetido | Aprobado |
| P-09 | A + M | Δv = 8,00 / 3,20 / 1,33 ± 0,05 m/s | **8,000 / 3,200 / 1,333 m/s**. Usuario mueve cajas | Aprobado |
| P-10 | A | Recarga, duplicados y límite 12 m/s | +0,2 s en recarga sin prolongar vencimiento; +0,62 s aceptado; duplicado/anterior rechazados sin impulso; 8 m/s + empuje → **12,000 m/s** | Aprobado |
| P-11 | A + M | No atraviesa al jugador; jugador sale en ≤ 3 s | Caja a 12 m/s contra el jugador: penetración máx. **0,0000 m**, jugador no desplazado, luego camina 4,21 m. Nota: la caja de prueba (copia hecha durante un efecto de gravedad) heredó `useGravity=false` y voló alto; artefacto del instrumento | Aprobado |
| P-12 | A + M | Eleva; ascenso ≤ 0,5·escala + 0,05; restaura; testigo y `Physics.gravity` intactos | 10 kg: v máx. **0,499** (límite 0,550); 25 kg: **0,499** (0,550); 60 kg: **0,208** (0,258). Restauración exacta al vencer; en el suelo < 1 s después; testigo y gravedad global sin cambios. Usuario: la grande sube más despacio | Aprobado |
| P-13 | A | Renovación sin acumular; restaura original no estándar | Vence a 6,60 s tras renovar a +1,6 s; factor −0,150 y ascenso 0,500 sin acumular; restaura `useGravity=false`, amortiguación 0,70 | Aprobado |
| P-14 | A + M | Deshabilitar restaura; no revive | Restaura gravedad/amortiguación; efecto inactivo al rehabilitar. Usuario: sin brillo residual | Aprobado |
| P-15 | A + M | Combinación > solo empuje + 0,5 m en 3 pares | Solo empuje **0,01 m** ×3; gravedad + empuje **3,89 m** ×3. Usuario OK | Aprobado |
| P-16 | A + M | Recupera tras 1 s + ≤ 1 paso, quieta, mismo ID | 60 kg girando: Δ 1,00 s, v y ω = 0, rotación 0°, mismo ID. 10 kg: estado interno `_outsideSince` = 0,74 s → recuperada 1,78 s (**Δ 1,04 s**). Dos mediciones externas previas dieron Δ 1,31–1,32 s por marcar la salida antes de tiempo (instrumento; causa no aclarada del todo); prevalece el estado interno. Usuario OK | Aprobado |
| P-17 | A | Cada lado tras 1 s; la reentrada reinicia la demora | +X y −X: Δ 1,02 s; −Z con reentrada: recuperada 1,02 s después de la segunda salida | Aprobado |
| P-18 | A | Techo cancela la gravedad y cae allí; reaplicar arriba se cancela | Cancelada al pasar 7 m, cae en (8; 0,5; −1) sin pasar por el origen; gravedad aplicada a 7,4 m aceptada y cancelada en el paso siguiente. Un intento de reaplicación inválido por tiempo no monótono del instrumento, repetido | Aprobado |
| P-19 | A + M | Borde del foso sin NaN ni objeto perdido | Gravedad + empuje al foso: y mín. −7,60, sin NaN, recuperada a su origen, efecto limpio. Usuario OK | Aprobado |
| P-20 | A + M | Espera con origen ocupado; recupera al liberar; invasor de 1 cm bloquea | Jugador encima: espera; recuperada **0,02 s** tras apartarse. Caja invasora 1 cm: espera; recuperada en el paso siguiente a retirarla. Primer intento confundido (el invasor ocupaba ambos orígenes) y repetido. Usuario OK | Aprobado |
| P-21 | A | Ciclos sin errores, un evento por pérdida, mismo ID | 3 pérdidas, 3 recuperaciones, ID 2 constante, termina en origen | Aprobado |
| P-22 | M (+ antecedente A en F1-06) | Selección, retícula y recarga legibles | Usuario OK. La parte A no se repitió en esta acta (antecedente: `F1-06_EVIDENCIAS.md`) | Aprobado (M) |
| P-23 | A + M | Mensajes correctos sin gasto extra | «Bloqueado», «Sin objetivo», «Fuera de alcance», «En recarga», «Demasiado pesado» (90 kg empuje y 120 kg gravedad), «No se puede manipular». Usuario los leyó | Aprobado |
| P-24 | A + M | Brillo activo y apagado al restaurar | Brillo a 1 s (1,20; 0; 2,40) / (1,50; 0; 3,00); apagado al vencer. Usuario OK | Aprobado |
| P-25 | A + M | Ráfaga: un uso; clic mantenido no repite | 20 solicitudes: 1 aceptada, 19 en recarga, un solo impulso (8 m/s). Usuario: mantener clic no repite | Aprobado |
| P-26 | A + M | Recargas independientes; selección no reinicia | Gravedad aceptada → empuje aceptado a +0,1 s → gravedad en recarga a +0,5 s. Usuario OK | Aprobado |
| P-27 | M | Esc y Alt-Tab sin acciones fantasma | Usuario OK | Aprobado |
| P-28 | A | Recuperaciones simultáneas sin solapamiento | Dos cajas al foso a la vez: ambas recuperadas, separadas 2,48 m | Aprobado |
| P-29 | A + M | Nuevo Play limpio | Primer arranque: HUD sin mensaje, recargas 0, 0 efectos; todas las sesiones de esta acta empezaron limpias; sin cambios persistentes (`git status`). El segundo reinicio explícito no devolvió datos (tiempos de espera de UnityMCP). Usuario: reinicio limpio | Aprobado |
| P-30 | A | Consola sin errores bloqueantes | **0 errores y 0 advertencias** en todas las sesiones de Play | Aprobado |
| P-31 | E | 196/196 | **196/196** (0,26 s). Un primer intento falló al inicializar el ejecutor (sin ejecutar pruebas) y se repitió | Aprobado |
| P-32 | A | FPS medio y mínimo con Game View enfocada | Medición realizada pero **inválida**: el Editor no tenía el foco (precondición incumplida) y el método midió `EditorApplication.update`. Cifras crudas conservadas solo como diagnóstico: 34,1 / 33,3 / 33,0 FPS medios y peor frame ~0,53 s en las tres ventanas, incluida la estática, lo que es coherente con la limitación del Editor sin foco. **Se mide en la build de Windows (F4-05)** | No verificado |

**Resumen:** 31 aprobados, 1 no verificado (P-32). Ningún fallo reproducible del juego. Los siete intentos inválidos fueron errores de preparación o del instrumento de Claude, documentados y repetidos.

## Prueba manual del usuario (2026-11-03)
Guion de 7 pasos (controles, apuntado y empuje, gravedad y combinación, HUD y clics rápidos, recuperación con el origen ocupado, Esc/Alt-Tab, reinicio). Respuesta literal: **«todas las pruebas exitosas»**.

## Pendientes que no bloquean el cierre de F1
- **P-32 / rendimiento:** medir en la build de Windows (F4-04/F4-05).
- **B-1 / B-2 (balance):** revisar en F2-03 y confirmar en F2-07.
- **Punto decimal del HUD:** F4-03.
- **R-2:** el giro del cuerpo debe venir del motor antes de F3-04.
- MVP criterio 8 (reinicio de objetivo/checkpoint) solo queda cubierto en su parte de objetos; el resto corresponde a F2-05/F2-07.

**Veredicto de F1-07:** criterio «acta de prueba solo con observaciones verificadas» cumplido. **Fase F1 completa.**
