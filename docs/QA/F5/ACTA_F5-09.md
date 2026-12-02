# F5-09 — Acta de aceptación final (tres niveles, 1P y 2P)

**2026-11-26 · Preparada por Claude · estado: En curso. Actualizada el 2026-12-02 al paquete candidato de D-051.** El paquete está listo y probado en arranque. Falta la demostración humana (guion de abajo). Igual que en F4-06, las pruebas automáticas cuentan como **antecedente**. La jugabilidad se acepta con teclado y ratón humanos, y el cooperativo, en **dos laptops**.

## Identificación
| Campo | Valor |
|---|---|
| Código del paquete | `main` = `34adb30` local (último cambio de contenido `6d8f20b`; después solo documentos) |
| Paquete Windows | `Builds/Fracture_F5-11c8_control_8c0196e.zip`: 46,4 MB, 222 archivos (los mismos que c4; solo faltan dos entradas de carpeta vacías), sin `DoNotShip` ni `.log`. **Incluye el App ID: no publicarlo.** SHA-256 `3FF56E4F0A369AE7CB9451F7EA41E4DDFF7DE7372C789C57740DF7EF12952B95`. Candidato a congelación (cierre del 8-dic, D-052); supera a `Fracture_F5-11c4_control_f78bd93.zip` y a `Fracture_F5-09_entrega_f184a3f.zip` |
| Build de origen | `Builds/F5-11c8` (`8c0196e`; EditMode 2612/2612; D-051 más el pulido del arma de D-052) |
| Motor / red | Unity 6000.5.6f1 · URP · Photon Fusion 2 (Host Mode, región `sa`) |
| Arranque del .zip extraído | Humo N1 1P/2P 0 errores y 0 excepciones (`QA_Salida/F5/D051/humo_zip`) |

## Criterios de F5-09
| # | Criterio | Antecedente verificado | Demostración humana |
|---|---|---|---|
| 1 | Menú → N1 → N2 → N3 → pantalla final, en 1P | Q456 8/8 y Q2 PASA con `F5-11c8` (2-dic); N1 1P del usuario (F5-1); N2/N3 1P del usuario por atajo (26-nov) | Pendiente (parte A) |
| 2 | Lo mismo en 2P, con transiciones autoritativas del host | Q2 PASA en Host y Cliente con `F5-11c8`; T1 con cliente recolector 20/0 (c5) y 22/0 (c4); N2/N3 2P del usuario por atajo (26-nov) | Pendiente (parte B) |
| 3 | Checkpoints, reanudación al inicio del último nivel y recuperación (R, reconexión) | Q4/Q5/Q6 de Q456; M17 y N24 del usuario (reentrada del cliente) | Pendiente (partes A y B) |
| 4 | NEXUS con dos fases ambientales | N3 1P/2P del usuario (26-nov); regresión N3 l_reg | Pendiente (parte A, final) |
| 5 | Regresión del laboratorio (T11) | Humo automático 1P/2P, 0 errores (F5-1, F5-3g) | Pendiente (parte C) |
| 6 | Rendimiento b/c en el ejecutable, N1–N3 | **PASA** con `F5-11c6`/`c8`, 85/0 por escena (`FPS_BC_2026-12-02.md`) | No aplica |
| 7 | Alcance de enemigos tras los controles | Guardián retenido (D-048 cumplido); Anulador y Recolector recortados (D-048) | **Aprobado** (D1, usuario, 26-nov) |
| 8 | Paquete de entrega | Esta acta (identificación) | Pendiente (lo usa la demostración) |

**Sesión única del 3-dic (recomendada):** con las dos laptops, haz primero el control de D-051 (`docs/QA/D-051/CONTROL_3DIC.md`, filas 1–16) y, si pasa, sigue con las partes A–C de abajo. Muchas filas se solapan: la parte A cubre la fila 16 (historia) y la 7 (N2/N3 y Continuar); la parte B cubre las filas 2, 4 y 8. Con el dispositivo, en N1 hay que recoger primero los componentes A y B (E) para tener Empuje y Gravedad.

## Guion de la demostración (≈ 1 h 15 min; laptop A = host, laptop B = cliente)
**Preparación (A y B):** copia el `.zip` a las dos laptops y descomprímelo en una ruta corta, **fuera** del proyecto (por ejemplo `C:\Fracture`). Abre siempre `Fracture.exe` con doble clic, **sin** `-fracture-scene`: así la campaña guarda el progreso. Si algo sale raro, copia `%USERPROFILE%\AppData\LocalLow\AxlRoss\FRACTURE\Player.log` **antes** de volver a abrir el juego.

**A. Campaña individual (solo laptop A, ≈ 35 min).**
1. Menú → Individual → **Nueva campaña**. Juega N1 hasta la salida: ¿pasa solo a N2?
2. En N2, alcanza un checkpoint, cierra el juego, ábrelo y elige Continuar: ¿vuelves al **inicio de N2**?
3. Termina N2 y N3. En N3, comprueba las dos fases de NEXUS y mantén R para el reinicio completo. Gana: ¿aparece la **pantalla final de campaña**?

**B. Campaña cooperativa (A y B, ≈ 30 min).**
1. A: Cooperativo → **Crear sala — Nueva campaña**. B: Cooperativo → **Unirse**.
2. Terminad N1: ¿las dos pasan a N2 a la vez?
3. En N2, B cierra el juego y vuelve a unirse: ¿B ve el estado actual?
4. Terminad N2 y N3: ¿las dos muestran la pantalla final?

**C. Laboratorio T11 (A, y A + B, ≈ 10 min).** Abre `Fracture.exe -fracture-scene Mision_Laboratorio` en PowerShell, dentro de la carpeta del juego.
1. Individual: empuja y eleva cajas, neutraliza el Centinela y gana.
2. Cooperativo: lo mismo con A como host y B como cliente.

**Qué devolverme:** Sí/No por paso (A1–A3, B1–B4, C1–C2) y lo raro que veas.

## Decisiones del usuario (26-nov)
1. **T7-rechazo-reinicio (F5-1.f):** aceptado por el usuario el 26-nov.
2. **D1:** control del 27-nov superado (usuario, 26-nov); el Guardián se queda.
3. **D3:** no aplica.

## Resultado
Pendiente de la demostración.
