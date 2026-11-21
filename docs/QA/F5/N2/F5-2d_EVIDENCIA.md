# F5-2.d — Centinela adherido (D-045): evidencia

Rama `claude/F5-N1`. Código de Codex (`02135ee`, merge `8365405`); montaje y corrección de Claude (`303f5fb`, `9794cb4`, `88f2721`, `c15877d`). EditMode **1908/1908**.

## Montaje en N2
- `Magnetismo_N2._sentinelAdhesionEnabled = 1`. El laboratorio y N1 siguen sin adhesión: el ajuste viene desactivado por defecto.
- `Signo_ADH` (TextMeshPro y `MagnetismSignView` con `_sentinel=true`, a 2,4 m) en `Centinela`, en `Centinela_Z3` y en el prefab `Centinela_Red`. Sin carga, la etiqueta queda vacía.
- `SentinelData_Default`: adhesión 4 s e inmunidad 2 s, como datos.

## QA en build (`tools/Run-QaAdh.sh`, resumen con `tools/Resumen-QaAdh.sh`)
Build `F5-2d-b`, salida en `QA_Salida/F5-2d/r2`. Disparo por la entrada normal con `-fracture-qa-adhere`.

| Rol | Ticks adherido | Deriva | Vence → Search | Plazas | Errores |
|---|---|---|---|---|---|
| 1P (+) | 201 (50 Hz ≈ 4,02 s) | 0 | mismo tick (697) | +1 → 0 | 0 |
| Host operador (+) | 256 (64 Hz = 4,00 s) | 0 | mismo tick (886) | +1 → 0 | 0 |
| Cliente que observa | vence 886, igual que el host | 0 | 886 | igual | 0 |
| Host que observa | 256 | 0 | 1574 | −1 → 0 | 0 |
| Cliente operador (−) | vence 1574, igual que el host | render 0,19 m (interpolación; converge) | 1574 | −1 → 0 | 0 |

Con la build `F5-2d-a` (antes de `88f2721`) quedaba en Manipulated 31–40 ticks tras vencer y bajaba unos 8 cm. Hallazgo de Codex, corregido: si la adhesión empieza navegando, al vencer se reanuda Search en el sitio (`QA_Salida/F5-2d/r1`).

## Regresión con la build `F5-2d-a`
- N2R1: **PASA 11/11** (`QA_Salida/Viento/z_f52d_n2r1`).
- Q456: **PASA 8/8** (`QA_Salida/CampaignQ456/f52d_all`).
- Q2: **PASA** en HostExit y ClientExit (`QA_Salida/CampaignQ2/f52d_regresion`).
- Ningún caso de regresión adhiere Centinelas, y `88f2721` solo cambia el camino de la adhesión.

## Fuera de esta evidencia (a F5-2.e y F5-2.f)
- En build no se ensayaron: cupo lleno con el Centinela, retirada explícita, empuje o gravedad durante la adhesión, impacto o caída que neutralizan durante la adhesión, ni la inmunidad. Esos casos solo están cubiertos por pruebas puras en EditMode.
- En 2P no se probaron la entrada tardía durante la adhesión ni la salida de un jugador.
- No se ha probado con el arma real en manos del usuario.

## Revisión de Codex
- `revision_codex` (medium): un bloqueante, el retraso tras vencer, ya corregido en `88f2721`; además, la posición de `Signo_ADH`.
- `revision_codex_2` (medium): **sin bloqueantes**. Riesgos residuales que pasan a F5-2.e/f:
  - media: vencimiento con Chase en el borde del NavMesh o con el soporte retirado;
  - baja: pose fijada en el aire si se adhiere tras un empuje, y la caída y recuperación posteriores;
  - dos equipos.
