# D-058 B7 — Camuflaje, rivales y dificultad (integración)

Rama `claude/D058`. La parte Offline y el montaje son de Claude:
- **8535a22:** código y pruebas.
- **0c3084a:** montaje del camuflaje y dificultad.
- **e0ec3a1:** rivales.

El adaptador Fusion lo hace Codex en la rama `codex/D058-B7net` (informe en `QA_Salida/Codex/D-058/B7net.md`). Revisión de Codex pendiente.

## Reglas (ESPECIFICACION §10)

**Activación y ruptura**
- El camuflaje se activa tras **1 s** dentro de un `CamouflageVolume`, con velocidad horizontal **≤ 2 m/s** y sin correr. Los límites del volumen son inclusivos.
- Salir del volumen, correr, superar 2 m/s o disparar lo rompe.
- Disparar bloquea el camuflaje **1 s**. Después vuelve a contar 1 s.

**Efecto sobre el sensor**
- El efecto es **por objetivo**: alcance ×0,5, sin bajar del radio de proximidad, y tiempo de detección ×2.
- `SentinelData` no se modifica.
- La proximidad, la captura y la oclusión no cambian.
- El objetivo de una persecución ya establecida queda exento.

**Estado y HUD**
- El volumen no vuelve al jugador «no disponible».
- El HUD muestra «Camuflado» o «Expuesto», y nada fuera del escondite.

**Código**
- Contratos: `CamouflageContracts` (settings con firma, efecto, muestra y estado).
- Reglas: `CamouflageRules` (puras), `SentinelDetectionRules` (alcance efectivo y multiplicador).
- `SentinelSensor`: parámetros opcionales `camouflage`/`exempt`.
- `SentinelPerception.DetectionMultiplier`; `SentinelBrain` lo aplica al candidato.
- `SentinelController.SetTargetCamouflage`.
- Escena: `CamouflageVolume` y `CamouflageSceneConfig` (censo, firma `camouflage`).
- Presentación y Offline: `CamouflageView`; `OfflineCamouflageAdapter`, que muestrea en el conductor tras el motor y antes de la percepción.

## Datos y perfil
- **Balance:** `Assets/_SO/D058/B7/CamouflageData_D058_B7`, con los valores de §10. Firma: 11655338556207884149.
- **`CampaignFeatureData_D058`:**
  - `Systems` = 127;
  - firma `camouflage`;
  - shared-rules = S_B7 = Camouflage(S_B6), con S_B6 = Grenades(S_B5), S_B5 = Health(S_B4) y S_B4 = CampaignSaveData(S_B3 = 8232518715576469074). Valor actual: 18117328528151279245, recalculado tras añadir los rivales al censo.
- **Versión de red:** `D058.1-B7.2`.
- **Menú:** `CampaignMenuComposition._camouflage` comprueba la firma.

**Dificultad (perfiles regulares):**

| Nivel | Datos | Valores |
|---|---|---|
| N1 | `SentinelData_Default` | Ya coincidía (2,5 / 3,8 / 12 / 0,3). |
| N2 | `SentinelData_N2_D058` | 2,6 / 4 / 12 / 0,3 |
| N3 | `SentinelData_N3_D058` | 2,8 / 4,2 / 13 / 0,25 |

El Guardián conserva su perfil pesado.

## Escenas
- **Escondites:** raíz `Camuflaje_D058` con dos escondites trigger en la capa Ignore Raycast, junto a coberturas físicas y con salida abierta.
  - N1 y N2: A (2,1,20.9) 5×2×1.2, detrás de `Muro_Cobertura`; B (-8,1,50) 2.6×2×1.2, detrás de `Cobertura_Z3`.
  - N3: A igual; B (-8,1,48) 2.2×2×2.2, dentro de `Bahia_RO`.
- **HUD:** `HUD/Camuflaje_D058` (arriba a la derecha, bajo la granada).
- **Offline:** `OfflineCamouflageAdapter` en Jugador.
- **Rivales** (variantes de Centinela con malla Tripo hija sin collider; se ocultan los SkinnedMeshRenderer originales):
  - N2 `Rival_M3`, id 1004, zona 2, patrulla (-5,0,35)–(8,0,35).
  - N3 `Rival_M4`, id 1003, zona 2, patrulla (-2,0,35)–(8,0,29).
  - Registrados al final de `_sentinels`, `NetWorldLayout._sentinelTemplates`, `_initialBodies`, `CampaignSaveSceneConfig._enemyIds` y `SafeRestore` N2/N3.
  - Actores por nivel: N1 3, N2 5, N3 4. Zona 2 tiene 2 amenazas.

## Evidencia
- **EditMode:** 3190/3190, incluidas 9 pruebas de `CamouflageRulesTests`:
  - entrada inclusiva de 1 s;
  - sprint y velocidad 2,01 frente a 2;
  - bloqueo por disparo;
  - balance inválido y firma;
  - volumen inclusivo;
  - alcance mínimo de proximidad;
  - dos objetivos con distinto camuflaje;
  - proximidad y persecución exenta;
  - cerebro ×2.
- **Validación de configuración** (camuflaje, granada, salud y guardado): OK en N1–N3.
- **Play N1** (menú → Nueva partida): en el escondite A pasa a «Camuflado» tras 1 s y los 3 Centinelas reciben el efecto; al salir, «Outside», HUD vacío y efecto retirado. Consola limpia. Captura: `QA_Salida/D-058/play_N1_B7_camuflado.png`.

## Pendiente
- Adaptador Fusion (Codex) y montaje de red. Visual de los rivales en red: la instancia de red usa la plantilla `NetWorldLayout`; hay que verificar que la malla M3/M4 aparezca.
- Play de N2/N3 con los rivales: patrulla, NavMesh y cobertura con dos amenazas.
- QA en build: esconderse desde ambos roles, Centinela cercano que sigue capturando, persecución que no se corta y FPS.
- Revisión de Codex.
