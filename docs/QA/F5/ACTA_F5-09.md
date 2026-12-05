# F5-09 — Acta de aceptación final (tres niveles, 1P y 2P)

**2026-11-26 · Preparada por Claude · estado: En curso. Actualizada el 2026-12-04 al paquete de entrega de D-058 (285d749: textos de entrada coherentes con D-058).** El paquete está listo y probado en arranque. Falta la demostración humana (guion de abajo), que se hace **después** de la sesión manual de D-058 (`docs/QA/D-058/SESION_MANUAL_B8.md`). Igual que en F4-06, las pruebas automáticas cuentan como **antecedente**. La jugabilidad se acepta con teclado y ratón humanos, y el cooperativo, en **dos laptops**.

## Identificación
| Campo | Valor |
|---|---|
| Código del paquete | `285d749` (D-058 B0–B8 integrado en `14eadeb`; después, documentos y los tres textos de entrada de la historia) |
| Paquete Windows | `Builds/Fracture_D058_entrega_285d749.zip`: 57 MB; build limpia sin `DoNotShip` y con `LEEME.txt` en la raíz. **Incluye el App ID: no publicarlo.** SHA-256 `128DD599558D95D3F3F292767FD034EB1E10E34FE59A837DD5EDA5DE87517EF8` (en `.sha256`). |
| Build de origen | `Builds/D058-cand_285d749` (build limpia; EditMode 3703/3703). Anterior: `Fracture_D058_entrega_14eadeb.zip`, sustituido. |
| Respaldo | `Builds/Fracture_D-053_c13_2dbb231.zip` (D-053 cerrado, D-058 p. 10); no se sobrescribe. |
| Motor / red | Unity 6000.5.6f1 · URP · Photon Fusion 2 (Host Mode, región `sa`) |
| Arranque del .zip extraído | Humo N1–N3 1P/2P 6/6 PASA (`QA_Salida/D-058/B8b/humo-21-entrega-285d749`) |

## Criterios de F5-09
| # | Criterio | Antecedente verificado | Demostración humana |
|---|---|---|---|
| 1 | Menú → N1 → N2 → N3 → pantalla final, en 1P | Humo N1–N3 1P PASA (humo-18, humo-20); T1 sintético N2/N3 Offline PASA | Pendiente (parte A) |
| 2 | Lo mismo en 2P, con transiciones autoritativas del host | Humo 2P PASA; T1 sintético Host y Cliente PASA; Q6b 3/3 PASA | Pendiente (parte B) |
| 3 | Jefes que conceden físicas (N1 Empuje + Gravedad, N2 Magnetismo, N3 Viento) | Play N1 Offline: la trampa A neutraliza a Centinela_Z1 y concede las dos físicas (B1) | Pendiente (partes A y B) |
| 4 | Estaciones de guardado, Continuar y vidas (derrota a la última estación; game over al inicio de N1) | Q5b 2/2 PASA (guardado del host y vuelta del cliente); contrato `d058-closure-v1` | Pendiente (parte A) |
| 5 | Energía, armas de tres partes y granada | T1 sintético acredita el gasto por jugador; Play N1 Offline: F/G y nueva recogida (B6) | Pendiente (parte A) |
| 6 | NEXUS con dos fases ambientales | N3 1P/2P del usuario (26-nov, antes de D-058); humo N3 PASA | Pendiente (parte A, final) |
| 7 | Regresión del laboratorio (T11) | Humo automático 1P/2P | Pendiente (parte C) |
| 8 | Rendimiento b/c en el ejecutable, N1–N3 | PASA antes de D-058 (`FPS_BC_2026-12-02.md`); con D-058 es guiado (fichas 3 y 7 de la sesión manual) | Sesión manual D-058 |
| 9 | Paquete de entrega | Esta acta (identificación) | Pendiente (lo usa la demostración) |

## Guion de la demostración (≈ 1 h 15 min; laptop A = host, laptop B = cliente)
**Preparación (A y B):** copia el `.zip` a las dos laptops y descomprímelo en una ruta corta, **fuera** del proyecto (por ejemplo `C:\Fracture`). Abre siempre `Fracture.exe` con doble clic, **sin** parámetros: así la campaña guarda el progreso. Los controles están en `LEEME.txt`. Si algo sale raro, copia `%USERPROFILE%\AppData\LocalLow\AxlRoss\FRACTURE\Player.log` **antes** de volver a abrir el juego.

**A. Campaña individual (solo laptop A, ≈ 40 min).**
1. Menú → **Nueva partida**. En N1, vence al primer Centinela con la trampa (E): ¿obtienes Empuje y Gravedad?
2. Activa una estación de guardado (mantener E), cierra el juego, ábrelo y elige **Continuar**: ¿vuelves a esa estación con tus partes y tu energía?
3. Recoge dos partes y prepara (F) y lanza (G) una granada: ¿funciona sin dañar a nadie?
4. Pierde una vida a propósito (deja que un Centinela te capture hasta caer): ¿vuelves a la última estación con una vida menos?
5. Termina N2 (el Guardián concede Magnetismo) y N3 (su Centinela concede Viento). Comprueba las dos fases de NEXUS. Gana: ¿aparece la **pantalla final de campaña**?

**B. Campaña cooperativa (A y B, ≈ 30 min).**
1. A: Cooperativo → **Crear sala — Nueva campaña**. B: Cooperativo → **Unirse a la sala**.
2. Venced al jefe de N1 y terminad el nivel: ¿las dos laptops reciben las físicas y pasan a N2 a la vez?
3. En N2, B cierra el juego y vuelve a unirse: ¿B ve el estado actual (físicas, partes y vidas)?
4. Terminad N2 y N3: ¿las dos muestran la pantalla final?

**C. Laboratorio T11 (A, y A + B, ≈ 10 min).** Abre `Fracture.exe -fracture-scene Mision_Laboratorio` en PowerShell, dentro de la carpeta del juego.
1. Individual: empuja y eleva cajas, neutraliza el Centinela y gana.
2. Cooperativo: lo mismo con A como host y B como cliente.

**Qué devolverme:** Sí/No por paso (A1–A5, B1–B4, C1–C2) y lo raro que veas.

## Decisiones del usuario (26-nov)
1. **T7-rechazo-reinicio (F5-1.f):** aceptado por el usuario el 26-nov.
2. **D1:** control del 27-nov superado (usuario, 26-nov); el Guardián se queda.
3. **D3:** no aplica.

## Resultado
Pendiente de la sesión manual de D-058 y de la demostración.
