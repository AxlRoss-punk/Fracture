# F5-1 (N1) y F5-MAG — evidencias (registro corto, D-030)

Rama `claude/F5-N1`; build `Builds/F5-N1/Fracture.exe` (N1, laboratorio y banco del magnetismo), 0 errores. Evidencia bruta en `Temp/QA-N1/` (no versionada).

| Fecha | Prueba | Resultado | Notas |
|---|---|---|---|
| 2026-11-14 | EditMode (Unity) | **1152/1152** | 1063 previas + 61 magnetismo + 28 arnés |
| 2026-11-14 | PlayMode (Unity, XML) | **11/11** | `TestResults.xml` 21:13 |
| 2026-11-14 | Comparador sintético (`Test-Compare-Equiv.ps1`) | PASA 43/43 | Sin Unity |
| 2026-11-14 | F5-MAG 1P en Play (`Pruebas/Sandbox_Magnetismo`, órdenes inyectadas) | PASA | Atracción 3,6→1,0 m; cupo 2/signo, 3.ª carga `ChargeLimit`; retirada libera plaza; captura en el anclaje → compuerta abierta; retirada → suelta y cierra; reinicio → poses iniciales. Balance: a 6 m (~71 N) una caja de 10 kg apoyada no se mueve |
| 2026-11-14 | F5-MAG host/cliente | **SIN EVIDENCIA** | Falta `-fracture-automag` (Codex) o prueba con teclado |
| 2026-11-14 | T1 1P y 2P (arnés, teletransporte QA) | **FALLA (guion)** | Offline y host idénticos: A sí; tiro de impacto a C2 sin objetivo; S2 derriba antes de B; sin victoria. Relé QA al cliente roto (`RPC_QaObservation` → `MethodAccessException` en build). Comparador: 14 PASA / 1 FALLA / 19 SIN EVIDENCIA |
| 2026-11-14 | T11 laboratorio 2P (`-fracture-scene Mision_Laboratorio`) | PASA (humo) | 2/2 Direct, RTT medio 12–24 ms, 1 Centinela a 2,5 m/s, 0 errores, sin magnetismo |
| 2026-11-14 | T11 laboratorio 1P | PASA (humo) | Modo Offline, 0 errores en 40 s; el log no nombra la escena |
| 2026-11-14 | Correcciones fix1/fix2 (Codex) | EditMode **1197/1197** | Build `Builds/F5-fix2` 0 errores |
| 2026-11-14 | F5-MAG host/cliente (build, `-fracture-automag`) | PASA | Carga del cliente → captura y compuerta; 2/2 compartido; `ChargeLimit`; retirada del host → suelta y cierra; reinicio; logs `[Magnetismo]` idénticos, 0 errores. Pendiente: entrada tardía, desconexión, teclado real |
| 2026-11-14 | T1 con fix2 (1P + 2P, teletransporte QA) | 1P PASA; 2P **FALLA (abierto)** | 1P: S1 por Impact, A, B, victoria. Host y cliente: victoria y relé correcto (eventos con tick de origen), pero el empuje de C3 no neutraliza a S1 en el host aunque la espera a la patrulla esté lista: la caja acaba en otra pose (FALLA `pose_C3`). Analizar la trayectoria del empuje en Fusion frente a Offline (posible diferencia entre composiciones que afecte al encuentro de N1 en 2P) |
| 2026-11-14 | T11 laboratorio 2P (build F5-fix2) | PASA (humo) | 2/2, 1 Centinela, 0 errores, sin magnetismo |
| 2026-11-14 | Revisión de Codex | APROBADO | `5164693..effcdb4` (3 + 2 hallazgos corregidos). Integrado en `main` (`effcdb4`, local) |
| 2026-11-15 | fix3: giro del Centinela de red (Codex; `ANALISIS_IMPACTO_2P.md`) | EditMode **1202/1202**, PlayMode **12/12** | Defecto real: en el host S1 avanzaba mirando ~124° desviado (no detectaba ni entraba en Chase). Afectaba también al cooperativo del laboratorio |
| 2026-11-15 | T1 con fix3 (1P + 2P, teletransporte QA) | 1P y 2P **PASA (hitos)** | S1 neutralizado por Impact de C3 en Offline, host y cliente (relé con tick de origen); victoria en los tres; 0 errores. Comparador 58 PASA / 2 FALLA (`secuencia_eventos` Offline↔Host/Cliente: orden/tiempo, probable arranque tardío en 2P; pendiente de análisis) / 36 SIN EVIDENCIA |
| 2026-11-15 | T11 laboratorio 2P (build F5-fix3) | PASA (humo) | 2/2, Centinela a 2,5 m/s, 0 errores |
| 2026-11-15 | F5-MAG-tardia (Codex) | EditMode **1230/1230** | Build `Builds/F5-mag2` 0 errores. Se conservó la firma anterior de `PlayerSyncCallbacks` (8 pruebas por reflexión) |
| 2026-11-15 | F5-MAG red: entrada tardía, desconexión, pendientes, sesión nueva (build, automag) | **PASA (4/4)** | Cliente tardío recibe +1/−1, caja unida y compuerta, y su retirada la resuelve el host; desconexión con pieza capturada: el host conserva y actúa solo; pendientes de cierre/recuperación replicados y resueltos; sesión nueva sin mundos/cuerpos previos. 0 errores. Evidencia en `Temp/QA-MAG/mag2/` |
| 2026-11-15 | Tanda N1 T1–T10 (build F5-fix4, teletransporte QA) | Hitos PASA en los 3 roles salvo T3 (Fall de S1) y T4 Offline (5 recuperaciones) | 0 errores en todos. FALLA restantes: `secuencia_eventos` (mismo orden, desfases 0,5–5 s por esperas a la patrulla), poses asentadas C1/C2/C4 (T3/T4), etapas del compañero en el cliente (T10). T12a–c en curso |
| 2026-11-15 | Tanda T12b/T12c (build F5-fix4) | T12b hitos PASA (1 FALLA de tiempo); T12c 2P **SIN EVIDENCIA** (4 recuperaciones/4 habilidades en host y cliente) | 0 errores; T12c → fix5 (Codex) |
| 2026-11-15 | FPS T12a/b/c Offline con ventana visible (informativo, QA activa) | ~460 FPS, p95 1,7–1,8 ms | Con ventana oculta (por defecto en `Run-N1Qa`) salen 3 000–7 000 FPS: no válidas como medición |
| 2026-11-15 | Tirones: ~1 pico de ~0,5 s por segundo (51–66 frames >20 ms/min) | **Ambiente, no código** | Aparecen en N1 sin QA (521 FPS, 51 >20 ms, peor 522 ms), en el laboratorio de la build actual (522 FPS, 51 >20 ms) **y en el ejecutable de respaldo del MVP** (522 FPS, 54 >20 ms, peor 523 ms), que en F4-05 dio 927 FPS y 0 frames >20 ms. Medido con el Editor de Unity abierto (alto uso de CPU) y otros procesos. Repetir F4-05/T12 b/c con el Editor cerrado (o en las laptops del usuario) antes de dar cifras de rendimiento |
| 2026-11-15 | fix5 (Codex): EditMode **1241/1241**, comparador 120/120 sintético | Build `Builds/F5-fix5` 0 errores | Rama `claude/F5-N1` (sin integrar en `main`) |
| 2026-11-15 | Tanda N1 con fix5 (1P + Host + Cliente, teletransporte QA) | **T1, T2, T3, T6, T10, T12b: 0 FALLA, hitos PASA en los 3 roles**; T5 y T12c hitos PASA con 2 FALLA de tiempo (residuo ~0,1 s en derribos sin espera que descontar); **T4 FALLA** (derribo del jugador durante la recuperación de cajas, en los 3 roles); T12a pendiente de comparar | 0 errores en todos los procesos. Evidencia `Temp/QA-N1/fix5-*` |
