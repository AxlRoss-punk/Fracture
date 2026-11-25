# F5-2.b — señales D-036.7 en 1P/2P (caso S del arnés N2)

**2026-11-25, Claude (ejecución) + Codex (arnés CB/CC/CD).** Build `Builds/F5-1fg3` (`70e096c`; los scripts CD de `c4ec771` no cambian el Player). Región `sa`. Evidencia en bruto: `QA_Salida/F5-2b/S-2`, `S-3` y `S-4` (comprobaciones, `events.jsonl` y PNG/JSON por momento y rol). Informe del arnés: `F5-2b_SENALES_INFORME.md`.

## Resultado (S-4: 376 PASA · 20 FALLA · 4 SIN EVIDENCIA · 54 PNG)

| Señal (D-036.7 / D-045.8) | Offline | Host | Cliente | Evidencia |
|---|---|---|---|---|
| Metal manipulable sin carga: «METAL ○» | PASA | PASA | PASA | `base-metal.png` en los tres roles |
| Signo y color (+ naranja, − azul) con «· ∞» (persistente hasta retirar) | PASA | PASA | PASA | `positiva.png`, `negativa.png`; texto/color en JSON |
| Persistencia tras 4,5 s y retirada (vuelve a «METAL ○») | PASA (texto) | PASA (texto) | PASA (texto) | `persiste-*.png`, `retirada.png` |
| Cupo compartido y aviso «Límite de cargas del equipo» | PASA | PASA | PASA | `cupo.png` + HUD en JSON |
| Centinela adherido «+ · INMÓVIL», visible ≈ 4 s y desaparece al vencer | ver nota 2 | PASA (3,94–3,95 s) | PASA (3,94–3,95 s) | `duracion-*.png`, muestras cada 0,05 s |
| Relación activa «· UNIDO», imán fijo «IMÁN FIJO», separación y neutralizado frente a inmóvil | SIN EVIDENCIA | SIN EVIDENCIA | SIN EVIDENCIA | el recorrido se corta antes (nota 4) |
| Silueta del objeto afectable al apuntar | **FALLA (juego)** | **FALLA (juego)** | **FALLA (juego)** | nota 1 |
| Metal decorativo distinguible | no existe en N2 | — | — | límite: la escena no tiene metal decorativo |

## Hallazgos

1. **Sin silueta con el magnetismo seleccionado (decisión de diseño, no se cambia sin el usuario).** `OfflineTargetComposition.cs:49` suprime `LocalTargetSelector` con Magnetism y Wind. En red, `NetAbilities.UpdateTarget` publica NoTarget y `NetHud` limpia `TargetHighlighter`. Con el magnetismo, lo único que marca un objeto afectable es su etiqueta «METAL ○». Postura de Claude: activar el resaltado al apuntar también con el magnetismo, solo sobre piezas magnéticas (presentación local en ambas composiciones, sin cambiar reglas). Alternativa: aceptar las etiquetas como «silueta» y cerrar D-036.7 así. Falta la postura independiente de Codex y la decisión del usuario.
2. **Duración en Offline:** etiqueta visible 4,48 s para una adhesión de 4 s (tolerancia ±0,3 s). Puede ser un retraso de presentación al vencer o un artefacto de muestreo (hueco máximo 0,59 s); hay que revisarlo. En 2P la duración coincide.
3. **Legibilidad con piezas unidas:** al atraerse y unirse M1(+) y M2(−) cerca de la cámara, ninguna de las dos etiquetas se ve en las capturas de los tres roles (`persiste-positiva.png`, `negativa.png`). En Offline el cartel de misión, además, tapa la franja superior. Hay que revisarlo a mano en el guion de N2.
4. **Arnés (defectos propios, sin evidencia de defectos del juego):** tiempos de espera de ruta (Offline waypoint 1, Host tick 5499, Cliente id 29 sin resolución). Además, «antes-impacto-etiqueta-S2» espera texto en un Centinela sin carga, cuando lo correcto es que no tenga etiqueta. Quedan UNIDO, IMÁN FIJO, separado y neutralizado: hace falta otra iteración del arnés (Codex) o la prueba manual.
5. Huecos de muestreo de 0,53–0,59 s en los procesos de 2P (dos ventanas visibles en un PC). No se pueden atribuir con los registros.

**Estado (S-4):** F5-2.b sigue **En pruebas**. Quedan acreditados METAL, signo/color, ∞, persistencia/retirada, cupo e INMÓVIL con su duración en 2P. Pendientes: la decisión sobre la silueta, UNIDO/IMÁN FIJO/neutralizado y la legibilidad con las piezas unidas.

## Actualización 2026-11-25 — D-047 y arnés CI (S-5…S-8)

**Silueta (hallazgo 1) resuelta por D-047:** el usuario aprobó activar el resaltado al apuntar con el magnetismo, solo sobre piezas magnéticas cargables.
- **Código de juego:** Codex CF, `561ac9f`; Claude corrigió el enlace en 1P en `edec46a`, porque en N2 y N3 el magnetismo vive junto al driver, en otro objeto. Revisión de Codex CG; EditMode 2140/2140.
- **Arnés:** CH (`f382bf5`) y CI (`5733f6d`).
  - El recorrido ya no se corta: la ruta no cruza M1, las esperas cuentan ticks y el empuje llega antes de que venza la adhesión.
  - El rayo del lector ya ve las cajas del Cliente, que en red tienen `detectCollisions=false`; en S-5/S-6 el rayo las atravesaba y daba en el suelo.
  - Diagnóstico: `F5-2b-CI_DIAGNOSTICO.md`.

| Corrida | Build y scripts | Resultado |
|---|---|---|
| S-5-silueta | `F5-2b-sil`, scripts previos | 393 PASA · 19 FALLA · 0 SIN. Silueta PASA en Offline y Host; en el Cliente el rayo atravesaba las cajas |
| S-6-silueta | `F5-2b-sil2` + CH | 274 PASA · 12 FALLA · 5 SIN. Cliente «no apunta a M1»; CH añade un corte en Senales-Cliente |
| S-7-control | `F5-2b-sil` + scripts de `ca721ca` | 394 PASA · 18 FALLA. Los cortes del recorrido son anteriores a CH |
| **S-8** | `F5-2b-sil3` (`808dc95`) + CI | **440 PASA · 21 FALLA · 7 SIN** |

**S-8, por señal:**
- **Silueta (D-047):** PASA en Offline, Host y Cliente, en las dos variantes de red. «Sin silueta en lo no afectable» también PASA.
- **Offline:** UNIDO, IMÁN FIJO y neutralizado frente a inmóvil PASA.
- **Red:** IMÁN FIJO PASA en Host y Cliente. Neutralizado queda SIN EVIDENCIA y UNIDO no se alcanza: el recorrido se corta en «entrada-aceptada-M4-Gravity; eventos=0».
- **Offline**, después de UNIDO: corte en id=53, `resoluciones=0`.
- **Los 21 FALLA son hallazgos ya conocidos:** legibilidad con las piezas unidas, «antes-impacto-etiqueta-S2» (hallazgo 4) y duración visible en Offline (hallazgo 2). Ninguno es un fallo de juego nuevo.

**Estado (S-8):** F5-2.b sigue **En pruebas**. Faltan UNIDO y neutralizado en red (el arnés no llega), la legibilidad con las piezas unidas y la comprobación manual de la silueta (guion de N2, filas M6b y M16b, con `Builds/F5-2b-sil`).

### S-9 y S-10 (arnés CJ y CK)

| Corrida | Build y scripts | Resultado |
|---|---|---|
| S-9 | `F5-2b-sil3` + CJ (`17982d9`) | 413 PASA · 20 FALLA · 2 SIN. Offline completo («comprobaciones observadas»). En red, en Senales-Host, neutralizado e inmóvil≠neutralizado PASA en Host y Cliente; corte en la orden 51. Senales-Cliente se corta en la orden 27 |
| S-10 | `F5-2b-sil4` + CK (`e276a66`) | 381 PASA · 20 FALLA · 1 SIN. Offline completo; silueta y neutralizado PASA en red. Las variantes de red se cortan en las comprobaciones nuevas de CK: «Host-C1-posicion, sin estado» y «pose local/autoridad no coincide antes de ordenar» |

**Diagnóstico de Codex (CJ y CK), en `F5-2b-CI_DIAGNOSTICO.md`:** todos los cortes eran del arnés, ninguno es un defecto del juego demostrado.
- La gravedad sobre M4 salía `Blocked` a 30 m, con el jugador ya reaparecido.
- El observador se cruzaba en el rayo del operador, a 0,85 m.
- S1 conservaba su fase de patrulla y quedaba fuera de alcance.

**Cobertura automática acumulada (S-8 a S-10):**

| Señal | Offline | Red (Host y Cliente) |
|---|---|---|
| Silueta (D-047) | PASA | PASA |
| IMÁN FIJO | PASA | PASA (S-8, S-9) |
| Neutralizado frente a inmóvil | PASA | PASA (S-9, S-10) |
| UNIDO | PASA | **sin evidencia** |

**Decisión de QA (Claude):** se cierra aquí el bucle del arnés. Cinco iteraciones (CH, CI, CJ, CK) movieron el corte de sitio sin que la red llegue a terminar en un solo PC con dos procesos. UNIDO en red y su legibilidad pasan a la prueba manual (guion de N2, fila M16c). CK (solo código de QA, probado en S-10) entró en `main` con `80d26fa`.

**Estado:** F5-2.b sigue **En pruebas** hasta la prueba manual de las filas M6b, M16b y M16c.
