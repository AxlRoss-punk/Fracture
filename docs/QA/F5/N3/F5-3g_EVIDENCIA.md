# F5-3.g — Regresión automática y N3 en el ejecutable (2026-11-24/25, Claude; AutomatizacionOnFire)

**Build entregada al usuario:** `Builds/F5-3g/Fracture.exe` (HEAD `31bc4b0`; EditMode 2102/2102; 0 errores y 0 avisos de build). Su DLL y sus escenas N1/N2/N3 (`level4–6`, `sharedassets4–6`) son **idénticos byte a byte** a los de `Builds/F5-3f2`, la build con la que F5-3.f ganó N3 en 2P con el ejecutable como Host y el Cliente operador (05:52, sin intervenciones).
**Variante para Q1:** `Builds/F5-3g-sinN2` (misma HEAD, N2 fuera de la lista de escenas).
**Builds del arnés:** `Builds/F5-3g2` (`a998a4a`) y `Builds/F5-3g3` (`38ce497`). Solo cambia `Assets/01_Scripts/QA`: las escenas son idénticas a `F5-3g` y solo difiere el DLL.
Dos procesos en un PC, región `sa`. Evidencia en bruto en `QA_Salida/F5-3g/`.

## Regresión con `F5-3g`

| Bloque | Resultado | Carpeta |
|---|---|---|
| N1, 10 guiones `-Teleport` (T1–T6, T10, T12a/b/c) | 0 FALLA en Offline, Host y Cliente; 0 `GameNotFound`; 0 excepciones. Mismos recuentos que F5-2.g | `b_N1tp_*` |
| N1, T1 continuo (operador Host) | Victoria en Offline (`victory` en el tick 4280), Host y Cliente (`victoria true`); 0 errores o abortos. Host↔Cliente PASA. Offline↔red: solo la `secuencia_eventos` FALLA ya conocida (clasificada el 19-nov) | `b_N1cont_T1` |
| Laboratorio MVP 1P | Humo PASA: Offline, 0 excepciones | `c_Lab1P` |
| Laboratorio MVP 2P | Humo PASA: 2/2, Direct, RTT medio 24 ms en el host y 11 ms en el cliente, Centinela patrullando, 0 excepciones | `c_Lab2P` |
| Q2 (HostExit y ClientExit) | PASA | `d_Q2` |
| Q3-Host, Q3-Client, Q4a/b, Q5a/b, Q6a/b (10 ciclos) | PASA a la primera; sin `GameNotFound` | `d_Q456` |
| Q1 (variante sin N2) | PASA 3/3 | `d_Q1_1..3` |
| N2 `-Case All` | E1–E7 PASA; E8 «sin soporte» FALLA (el caso artificial ya conocido); F1–F4 PASA en Host y Cliente; **F5: 2 de 14 variantes por rol SIN EVIDENCIA (4 de 28 en total)** (`cupo1` y `cupo-1`, en Host y en Cliente) | `e_N2_All` |
| N2 F5 repetido | Las mismas 4 SIN EVIDENCIA | `e_N2_F5b` |
| N2 F5 con la build antigua `F5-3b2` | **Las mismas 4 SIN EVIDENCIA**: no es una regresión de la build | `e_N2_F5_buildb2` |

### Defecto del arnés N2 (F5 `cupo`), corregido
- **Síntoma:** `resultado-Accepted; resoluciones=0`. La orden de carga sobre S1 no llega a consumirse.
- **Causa medida:**
  - `Prepare-N2 sentinel S1 @(0,0,15)` hace un `Warp`, pero conserva la orientación que S1 tenía en su patrulla.
  - En F5-3.b1/b2, S1 miraba al este (rot y 0,707), no detectaba al operador y seguía patrullando: 0 derribos en cuatro corridas.
  - Ahora el arnés llega a ese paso unos 116 ticks antes. S1 mira al sur (rot y 1,0), ve al operador a ≈9 m (detección de 12 m, campo de visión de 110°), pasa a Chase al tick siguiente y lo **derriba** (3–4 derribos por variante). Un jugador derribado no dispara.
  - **El juego se comporta bien.**
- **Corrección (Codex BS, `high`, 88 656 tokens; commit `a998a4a`):**
  - `yaw` opcional en la preparación QA del Centinela (`N2QaRuntime`/`N2QaWorld`); sin `yaw`, el comportamiento no cambia.
  - `Prepare-N2 -Yaw` en el arnés: 0° (de espaldas al operador) donde no se busca persecución y 180° en «borde-Chase».
  - En F2, la preparación se hace justo antes del disparo.
  - Arnés sintético 29/29 PASA. EditMode 2102/2102 tras integrarlo.
  - **Primera versión insuficiente:** con `F5-3g2` (`a998a4a`), la preparación registra `yaw=0`, pero `SentinelController.SynchronizeNavigationPose` reescribe la pose cada tick desde `_navigationRotation`. S1 vuelve a 180° y siguen los 4 SIN EVIDENCIA (`i_N2_All_g2`).
  - **Segunda corrección (Claude, `38ce497`; Codex BT APROBADO, 30 020 tokens):** fija también `_navigationRotation` por reflexión, solo en QA. EditMode 2102/2102; build `F5-3g3`.

## N2 con `F5-3g3` (arnés corregido)

| Bloque | Resultado | Carpeta |
|---|---|---|
| N2 `-Case F5` | **PASA 14/14 en Host y en Cliente**; 0 derribos en las variantes `cupo` | `j_N2_F5_g3` |
| N2 `-Case All` | E1–E7 PASA; E8 «sin soporte» FALLA (caso artificial conocido: `deriva=0`, IA en Patrol con soporte); F1–F5 PASA en Host y Cliente, sin SIN EVIDENCIA | `k_N2_All_g3` |

`F5-3g3` tiene las mismas escenas y recursos que `F5-3g` (`level0–6`, `sharedassets5–6` y `resources.assets` idénticos byte a byte); solo cambia el código de QA, que no se activa sin `-fracture-qa-n2`. La prueba manual se hace con `F5-3g`.

## N3 en el ejecutable `F5-3g`

| Prueba | Resultado | Carpeta |
|---|---|---|
| Humo 1P (`-fracture-individual -fracture-scene N3_AccesoNucleo`) | Offline, escena N3 (sonda de FPS: `escena_inicial=N3_AccesoNucleo`), 0 excepciones y 0 errores | `f_N3_1P`, `g_N3_FPS` |
| Humo 2P (`Start-CoopLab`, `-fracture-scene N3_AccesoNucleo`) | 2/2, Direct, RTT medio 4 ms en el host y 29 ms en el cliente; misión `rev 1`; S1 en (2; 25) y S2 en el pasillo este (10,75; 40); 0 excepciones | `f_N3_2P` |
| FPS b/c en el ejecutable, 1280×720, 20 s y foco | **1P: 1232 de media**, mínimo 89, p99 1,27 ms, 0 frames de más de 20 ms, válida. **Host 2P: 755**, mínimo 47, 1 frame de más de 20 ms. **Cliente 2P: 736**, peor frame 217 ms, 5 frames de más de 20 ms. Los dos procesos van en el mismo PC y Codex compilaba en paralelo, así que el 2P no es una medida limpia. La medición 2P sin `-Visible` (6000–7000 FPS) no vale: las ventanas estaban ocultas | `g_N3_FPS` (1P), `g_N3_FPS_vis` (2P) |
| Victoria en el ejecutable | La aporta F5-3.f con una build idéntica byte a byte (`F5-3f2`): Host ejecutable, victoria en los dos pares. La victoria en 1P se jugó en el Editor (F5-3.c/e). En el ejecutable, la victoria en 1P y en dos laptops queda para la prueba manual | `docs/QA/F5/N3/F5-3f_2P.md` |

## FPS con el Editor cerrado (`F5-3g`, 1280×720, 20 s)

| Escena | 1P | Host 2P | Cliente 2P |
|---|---|---|---|
| N2 | **919**, mínimo 58, 0 frames de más de 20 ms, válida | 679, 1 frame de más de 20 ms, válida | 645, peor 281 ms, 8 frames de más de 20 ms, **no válida** |
| N3 | **883**, mínimo 59, 0 frames de más de 20 ms, válida | 618, 1 frame de más de 20 ms, **no válida** | 675, peor 234 ms, 6 frames de más de 20 ms, válida |

Las cifras de 1P sustituyen a la de 1232 de la tabla anterior, que se midió con Unity abierto. **En 2P solo son orientativas.** Dos ventanas en un mismo PC no pueden tener foco a la vez, y los picos del Cliente coinciden con su entrada a la sala. La medición b/c válida en 2P (un rol con foco por corrida y bajo carga, como en `tools/Medir-FPS-Carga-N1.ps1`) queda pendiente para N1, N2 y N3. Carpeta: `l_FPS_sinEditor`.

## Prueba manual
Guion: `docs/QA/F5/N3/GUION_PRUEBA_USUARIO_N3.md` (revisión de Codex BR/BR2, 8 cambios aplicados). **F5-3.g queda En pruebas** hasta que el usuario la haga.
