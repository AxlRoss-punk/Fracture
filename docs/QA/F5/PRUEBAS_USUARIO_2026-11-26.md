# Pruebas manuales del usuario — 2026-11-26

**Build:** `Builds/F5-08b-cq` (`d2751a9`, código de juego de F5-08.b). Laptop A = host / individual; laptop B = cliente. Guía: `PASOS_USUARIO_CIERRE.md`.

| Bloque | Filas | Resultado |
|---|---|---|
| N2 individual | M1–M14c, M21–M25 (Guardián) | PASA (declaración del usuario) |
| N2 cooperativo, dos laptops | M15–M20, M16b/c/d | PASA (declaración del usuario) |
| N3 individual | N1–N21 | PASA (declaración del usuario) |
| N3 cooperativo, dos laptops (viento en red) | N22–N29 | PASA (declaración del usuario) |

**Limitación visible:** el usuario dio por superadas todas las filas con una declaración global («pruebas N2 y N3 exitosas»), sin respuestas por fila ni duraciones; no hay `Player.log` de fallos. Durante la sesión hubo dos dudas de uso resueltas, sin defecto: la ventana pequeña (se usa `-screen-fullscreen`) y la tecla 5 (el viento solo existe en N3; tecla de la fila superior).

**Efecto en el checklist:** F5-02, F5-2.b y F5-08.b → Completado. F5-2.g y F5-3.g siguen En pruebas solo por b/c 2P con foco por rol. Sin decidir: T7-rechazo-reinicio (F5-1.f) y D1/D3 del control del 27-nov.
