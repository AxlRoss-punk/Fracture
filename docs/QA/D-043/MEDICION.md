# D-043 — Tokens de Codex por encargo (experimento reversible)

Fuente: la línea «tokens used» de cada `QA_Salida/Codex/lote2127/log*.txt`. Calidad: hallazgos útiles por encargo y retrabajo posterior.

| Encargo | Tipo | Antes/después de D-043 | Esfuerzo | Tokens | Hallazgos / calidad |
|---|---|---|---|---|---|
| L2 postura V-R4 | postura | antes | por defecto | 71 752 | Postura completa con parámetros y prueba |
| M revisión montaje F5-08.a b2 | revisión pequeña | antes | por defecto | 93 864 | 1 alto real (`_statePrefab` nulo), 1 medio |
| J2 bloque 2 Fusion | código | antes | por defecto | 176 123 | Compila; montaje y pruebas por Claude |
| K2 QA-N1b | código | antes | por defecto | 202 682 | Compila; sin verificar en Unity |
| O postura D-043 | postura | después | medium | 14 548 | 2 hallazgos reales en `codex.sh` (medio y bajo), corregidos |

Nota: los worktrees de Codex usan su copia de `AGENTS.md`; la lectura por tipo de tarea rige en ellos cuando su rama parte de `2dab91f` o posterior (el encargo N, que parte de `b26c5e4`, aún lleva la regla anterior más la indicación del prompt).
Criterio para revertir: si las revisiones con `medium` o con lectura acotada omiten hallazgos que después aparecen en Unity o en otra revisión, o si exigen más retrabajo del que ahorran.

**Esfuerzo por tipo de trabajo (2026-11-20, aprobado por el usuario).** El valor por defecto de Codex en este equipo es `gpt-6.1-sol` con esfuerzo `xhigh`: todos los encargos anteriores a D-043 corrieron así. Se elige por encargo con `CODEX_EFFORT`, sin cambiar la configuración global ni el modelo:
- `medium`: posturas, revisiones pequeñas y registros.
- `high`: código normal, revisiones medianas y scripts de QA.
- `xhigh`: red/Fusion, arquitectura y revisiones grandes o de riesgo.

Si un encargo en `high` rinde peor, ese tipo de trabajo vuelve a `xhigh`.

| N automatización Q2 | código QA | antes (AGENTS anterior) | xhigh | 162 341 | Compila; EditMode 1588/1588 en Unity |
| P revisión de correcciones Q2 (red, 25 líneas) | revisión pequeña de riesgo | después | high | 54 238 | APROBADO, sin hallazgos bloqueantes; riesgo residual anotado |
| Q T1/C3 + filtro QA-N1b | código QA | después | high | 143 352 | Corrigió el diagnóstico de Claude (C1 = catálogo); filtro correcto; C3 sigue sin resolverse |
| Q2 continuación T1/C3 con `CODEX_RESUME` | código QA | después | high | 166 353 | Corrección correcta; **retomar costó más que el encargo original (143 352)** |

**Hallazgo (2026-11-20 04:15):** `exec resume` reenvía todo el historial de la sesión anterior. En sesiones grandes (más de unos 50k tokens) cuesta lo anterior más lo nuevo, más que un encargo fresco bien acotado. Regla: retomar solo sesiones cortas; para el resto, un encargo nuevo con los archivos nombrados y un resumen del estado.
| R regresión del cliente T1/C3 (encargo nuevo y acotado) | código QA | después | high | 69 812 | Corrección dirigida; frente a 166k al retomar |
| S postura temática visual por nivel | postura de diseño | después | medium | 29 034 | Postura crítica útil (acento ≠ señal de habilidad, decoración sin reglas falsas); barata |
| T automatización Q4/Q5/Q6 (encargo nuevo) | código QA | después | high | 206 352 | Grande: runner de 433 líneas, protocolo de control y 44 pruebas sintéticas; compila y EditMode 1683/1683 |
| U revisión del diff de Claude + rediseño Q4a/Q5a (encargo nuevo) | código QA | después | high | 104 057 | 3 hallazgos media válidos en el diff de Claude; 69 sintéticas |
| V revisión de 61fc23b (Process.Kill) | revisión pequeña | después | medium | 31 308 | Sin hallazgos bloqueantes |
| W Q1 destino ausente (parcial; «Lee SOLO» demasiado estrecho) | código QA | después | high | 78 279 | Se detuvo por faltar archivos de producción en el encargo: hay que nombrar también los de solo lectura |
| X Q1 completo con archivos de producción nombrados | código QA | después | high | 160 881 | Q1 implementado; R por entrada scripted |
| Y ajuste del validador Q1 (encargo nuevo, logs reales nombrados) | código QA | después | high | 80 785 | Dos causas exactas (solapamiento de carga y GUID con y sin guiones) |
| Z revisión de 0687899 (SafeDeltaTime) | revisión pequeña | después | medium | 26 923 | Sin hallazgos bloqueantes |
| AA Q3 arnés por ticks (primer encargo) | código QA | después | high | 160 384 | Detectó que el criterio del guion contradecía D-028 (pulsar R tras victoria) |
| AB Q3 alineado con D-028 (encargo nuevo) | código QA | después | high | 118 744 | Política detectada, primera pulsación por ticks |
| AC Q3 late/cliente según evidencia real | código QA | después | high | 78 399 | Corrección dirigida con logs reales nombrados |
| AD revisión de 4d4a748 + a1d768f (EquivalenceArguments Q3, id T1 por etapa) | revisión pequeña | después | medium | 19 871 | Sin hallazgos; encargo con diffs y archivos nombrados, el más barato hasta ahora |
| AE viento b2 parte 1 (V-R4 a aceleración) + parada por alcance de Fusion | código | después | xhigh | 86 297 | V-R4 hecha y compilada; Fusion detenido por faltar NetAbilities.cs en la lista: nombrar también el despacho de entrada |
| AF N2-R1 parte 1 (regla pura) + parada por lectura | código | después | high | 77 194 | Regla pura y 59 pruebas; se detuvo sin ManipulableBody ni reloj de gravedad: en encargos de física nombrar también el origen del estado que se consulta |
| AG N2-R1 parte 2 (muestreo con step.Time en Offline y host; encargo nuevo con lecturas nombradas) | código | después | high | 107 670 | Completo; Play Offline confirma la regla. Primer intento colgado 3 h por stdin abierto (sin coste de tokens) |
| AH viento b2 parte 2 (Fusion, encargo nuevo con NetAbilities autorizado) | código red | después | xhigh | 184 470 | Completo; 1 prueba existente con supuesto cambiado; riesgo medio de pulso perdido tras tick sin entrada (hallado por Claude, confirmado por Codex) |
| AI revisión de dd06e4e + fe8f1fd + riesgo de pulso | revisión pequeña | después | medium | 38 208 | Sin bloqueantes; confirma el riesgo y da la corrección mínima |
| AJ revisión de la corrección del pulso (NetAbilities.cs:222 + prueba) | revisión pequeña | después | medium | 18 887 | Sin hallazgos; confirma que captura/vida/misión siguen rearmando |
| AK arnés W6–W9 + N2R1-2P + carrera del observador (encargo nuevo con todos los archivos nombrados) | código QA | después | high | 242 207 | Completo sin paradas; en build: 2 defectos de arranque (runner sin arrancar, File.Replace) y trayectos en línea recta bloqueados |
| AL revisión del guard Retired (Sample/BeforeStep) | revisión pequeña | después | medium | 25 731 | Favorable; nota baja de cobertura |
| AM revisión de las 3 correcciones del arnés y las apariciones | revisión pequeña | después | medium | 42 284 | Favorable; 2 medias (IOException silenciada, ya corregida; trayecto por la repisa, a la iteración 2) |
| AN arnés iteración 2 (waypoints, diagnóstico, lector tolerante, velocidad por ventana) | código QA | después | high | 183 684 | Completo; W6/W8/W9 PASA en build; quedan 1 error de sintaxis PS (corregido por Claude) y el clasificador de captura N2R1 |
| AO clasificador N2R1 (captura con gravedad, muestra previa a T) | código QA | después | high | 53 161 | Completo y correcto a la primera; 99/99 PS; N2R1 PASA 11/11 en build |
| AP postura F5-2.d (Centinela adherido, alcance de enemigos nuevos) | postura | después | high | 53 030 | Completa; coincide en el alcance y difiere de Claude en las reglas y el esfuerzo (`F5-2d_POSTURAS.md`) |
| AQ código F5-2.d (D-045, Offline + Fusion + QA CLI) | código red | después | xhigh | 207 509 | Completo; 133 puros; en Unity 1 test mal planteado para EditMode (Warp) y 1 defecto de vencimiento hallado en la revisión |
| AR revisión del montaje F5-2.d | revisión pequeña | después | medium | 62 047 | Útil: halló el retraso de 31–40 ticks tras vencer (corregido en 88f2721) |
| AS revisión de la corrección 88f2721 | revisión pequeña | después | medium | 54 203 | Sin bloqueantes; 2 riesgos residuales a F5-2.e/f |
| AT código QA N2 F5-2.e/f (Offline + Fusion, 13 casos) | código red | después | xhigh | 201 388 | **Cortado por cuota** (vuelve el 25-nov 20:48) tras compilar con Roslyn y el arnés puro 22/22, sin informe; en build: E1/E6/E7/E8c PASA tras 5 correcciones de Claude; cargas en Z1 sin comando (abierto) |
| AU postura independiente N3 (encargo A) | diseño | después | high | 181 906 | Completa, 11 preguntas; independiente (sin acceso a la propuesta) |
| AV revisión de la propuesta N3 (encargo B) | revisión mediana | después | high | 86 007 | 17 hallazgos (6 altos), columna Codex lista |
| AW revisión de -Region en Run-CampaignQ456/Q2 | revisión pequeña | después | medium | 41 026 | APROBADO sin hallazgos |
| AX revisión C de N3 corregida (D-046) | revisión mediana | después | high | 55 102 | CAMBIOS, 8 hallazgos |
| AY revisión D (C1–C8) | revisión pequeña | después | medium | 41 881 | CAMBIOS, 3 hallazgos |
| AZ revisión E (CODEX_RESUME de D) | revisión pequeña | después | medium | 48 608 | APROBADO |
| BA revisión F, geometría N3 frente al §0 | revisión pequeña | después | medium | 29 620 | CAMBIOS, 2 hallazgos |
| BB revisión G (CODEX_RESUME de F) | revisión pequeña | después | medium | 30 108 | APROBADO |
| BC F5-3 bloque 1: colección A8, N3-R1, N3-R2 (escritura) | código red/arquitectura | después | xhigh | 203 062 | 25 archivos, 55 pruebas; integrado tras EditMode 2006/2006 y regresión N1/N2 |
| BD revisión H: piezas y viento de N3 | revisión pequeña | después | medium | 67 247 | CAMBIOS: faltaba MagnetismBody (alto) |
| BE revisión I (CODEX_RESUME de H) | revisión pequeña | después | medium | 68 977 | APROBADO |
| BF F5-3 bloque 2: NEXUS (escritura) | código red/arquitectura | después | xhigh | 261 779 | 92 pruebas; integrado en claude/F5-N1 (`877a0e5`), EditMode 2102/2102 |
| BG revisión I: cableado NEXUS N3 y orden de arranque | revisión mediana | después | high | 22 275 | CAMBIOS: readquisición en OnEnable (medio) |
| BH revisión I2 (CODEX_RESUME de BG) | revisión pequeña | después | medium | 44 825 | APROBADO |
| BI revisión y postura F5-3c: registro de piezas, VC, suelo μ 0,12 y §3.2 | revisión mediana | después | high | 45 168 | CAMBIOS (media): suelo en superficies locales; §3.2 con Retroceso |
| BJ revisión CP2 y postura D2–D7 (CODEX_RESUME de BI) | revisión mediana + postura | después | high | 97 000 | CP2 APROBADO; posturas por defecto con coordenadas |
| BK revisión del paquete D2–D7, carriles y §3.2 | revisión grande | después | high | 153 320 | CAMBIOS (media): §4.2 sin aturdimiento/pulso; D3 pendiente de validar; coordenadas C3 |
| BL revisión corrección BK y postura D8 (patrulla S2) | revisión pequeña + postura | después | high | 73 379 | APROBADO (doc); D8: postura A (pasillo este, 2 puntos) |
| BM revisión aplicación D8 (escena y diseño) | revisión mediana | después | high | 79 204 | APROBADO |
| BN revisión ajustes P2 x 5,5 y placas μ 0,12 | revisión mediana | después | high | 113 067 | CAMBIOS (baja, doc §0.10) → aplicados |
| BO revisión campaña N2→N3 (catálogo, Build Settings, `_levelId` N3) | revisión pequeña | después | high | sin dato (salida de consola descartada) | APROBADO; queda N2→N3→Final en 2P |
| BP postura P5 x −4,9 (F2 2P en N3) | postura | después | medium | 35 323 | A favor, condicionado a Play 1P/2P y a §0.4 |
| BQ revisión aplicación P5 (escena y §0.4) | revisión pequeña | después | medium | 13 333 | APROBADO |
| BR revisión registros F5-3.a–e + guion N3 | registros | después | medium | 32 353 | CAMBIOS (7 medios) → aplicados |
| BR2 confirmación BR (resume) | registros | después | medium | 35 896 | CAMBIOS (1 medio: orden N19/N20) → aplicado |
| BS arnés N2: yaw opcional en la preparación del Centinela (cupo F5) | script/código QA | después | high | 88 656 | Implementado; Claude revisó, integró (`a998a4a`) y probó |
| BT revisión fijación de _navigationRotation en la preparación QA | revisión pequeña | después | medium | 30 020 | APROBADO |
| BU revisión evidencia y registros F5-3.g | registros | después | medium | 22 183 | CAMBIOS (1 medio, 1 bajo) → aplicados |
| BV revisión registros F5-2.a–c, F5-2.g y FPS sin Editor | registros | después | high | 73 238 | CAMBIOS (1 medio: F5-2.b a En pruebas) → aplicado |
| BW postura independiente F5-08.b–d (Guardián, Anulador, Recolector) | diseño | después | xhigh | 76 720 | Completa; propone solo el Guardián condicionado y recortar el Anulador y el Recolector; independiente (sin acceso a la postura de Claude) |
| CA medición FPS b/c por escena N1/N2/N3 (QA-N1b) | código QA | después | xhigh | 174 508 | Implementado; Claude lo probó en build (N2 PASA; N3 sin enlazar → CE) |
| CB caso S de señales D-036.7 (arnés N2) | código QA | después | high | 132 989 | Implementado; Claude corrigió el contrato de argumentos (`b1ba963`) |
| CC caso S: lector de red, silueta sin cortar, ruta del Cliente | código QA | después | high | 134 468 | Implementado; S-3: 264 PASA |
| CD caso S: duración por intervalo visible, hallazgos sin interrumpir | script QA | después | high | 111 566 | Implementado; S-4: 376 PASA |
| CE N3 en el arnés N1b (Bind sin estabilizadores, diagnóstico) | código QA | después | high | 84 747 | Implementado; N3 b Host PASA con fg4 |
| BX revisión del código de Claude 4516eab/2b7b4f8/b1ba963 | revisión mediana | después | high | 138 347 | CAMBIOS (2 medios: T7-S1 y pared) → aplicados en `25fb28d` |
| BY revisión de 25fb28d/665f160 y registros F5-1fg/F5-2b | revisión mediana + registros | después | high | 138 044 | Código APROBADO; registros APROBADO CON CAMBIOS (1 medio, 2 bajos) → aplicados |
| CF silueta magnética D-047 (regla compartida, 1P y red, 21 EditMode) | código red/Fusion | después | xhigh | 144 154 | Implementado; en Unity: fallo del enlace 1P (magnetismo en otro objeto) y 3 defectos de pruebas, corregidos por Claude |
| CG revisión del enlace 1P y de las pruebas corregidas | revisión pequeña | después | high | 38 115 | CAMBIOS: prueba de regresión del magnetismo en otro objeto → aplicada en `edec46a` |
| CH caso S: apuntado del Cliente desde la cámara presentada, SIN EVIDENCIA si no apunta a M1 | script QA | después | high | 99 133 | Implementado; S-6: el Cliente sigue sin apuntar a M1 (SIN EVIDENCIA) y la corrida se corta antes (timeouts) |
| CI caso S: recorrido completo, rayo de proxies del Cliente por geometría, diagnóstico | script QA + C# QA | después | xhigh | 225 771 | Implementado; S-8: 440 PASA, silueta PASA en los tres roles; faltan UNIDO/neutralizado en red |
| CJ caso S: impacto antes de vencer la adhesión, M3/S1 preparados, lector nativo N2QaTrace | script QA | después | xhigh | 205 521 | Implementado; S-9: 413 PASA, Offline completo; neutralizado PASA en red; falta UNIDO en red |
| CK caso S: observador fuera del rayo, Centinelas sin fase de patrulla, consultas autoritativas | script QA + C# QA | después | xhigh | 209 595 | Implementado; S-10: cortes de red en las comprobaciones nuevas; bucle del arnés cerrado |
| CL revisión de D-048 y filas F5-08.b–d | registros (decisión) | después | medium | 49 411 | CAMBIOS (3 medios: D1/D3 pendientes, límites de D4, «QA superada») → aplicados |
| CM F5-08.b Guardián: perfil pesado, encuentro tras N2-R1, D-045/D-018/D-025, catálogo Offline/Fusion, pruebas | código + pruebas | después | xhigh | 190 104 | Implementado (`142be70`); revisión de Claude: revertida la exclusión de actores como impactores |
| CN correcciones de CM | código | después | high | 16 852 | Cortado por cuota sin cambios; Claude aplicó las correcciones (`1e5eda1`) |
| CO revisión de `1e5eda1` + casos G del arnés + aparcar al Guardián en E/F/S | revisión + script QA + C# QA | después | high | 284 246 | APROBADO CON CAMBIOS (aplicados); `48e7be0`; G real: defectos del arnés |
| CP arnés G corregido tras la primera ejecución | script QA + C# QA | después | high | 148 921 | `c2981c2`; 496 sintéticas PASA; ejecución real interrumpida por la parada |
| CQ arnés G/F3/S tras la segunda ejecución real | script QA + C# QA | después | high | 181 471 | `d2751a9`; G PASA salvo 2 criterios; F3 PASA; S como en S-10 |
| CR criterios G2-gravedad y G5 tras la tercera ejecución real | script QA | después | high | 120 834 | `23f30df`; 90 comprobaciones CR PASA; G real pendiente |
| CS pose del captor G5 y causa de S1 neutralizado | script QA | después | high | 97 846 | `e452b10`; 892 sintéticas PASA; posible defecto D-025 señalado sin corregir; relanzado por cuelgue de stdin |
| CT revisión de registros F5-08.b y postura sobre el impactor neutralizado | registros + postura | después | medium | 24 453 | APROBADO CON CAMBIOS (aplicados); postura: mantener como reacción en cadena |
| CU revisión del banco N2 b/c (6 cajas) | revisión pequeña | antes | medium | 12 217 | APROBADO; erró al dar por inactivo al Guardián (lo corrige CU2) |
| CU2 revisión del banco N2 con 3 Centinelas | revisión pequeña | antes | medium | 44 031 | APROBADO; CatalogId del Guardián = 3 comprobado |
| CV postura D-049 (pase visual) | postura | antes | medium | 26 489 | De acuerdo con condiciones (aceptadas) |
