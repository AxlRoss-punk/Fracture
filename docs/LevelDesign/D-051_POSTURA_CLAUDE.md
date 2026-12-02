# D-051 (pedida como D-050) — Postura de Claude (2026-12-02)

Base: `D-051_PETICION_USUARIO.md`. La escribo antes de leer la de Codex.

**Hechos que la sostienen:**
- Los recorridos guionizados terminan los niveles en 0:42–2:11, lo que confirma que son cortos.
- El GDD ya prevé «recuperar núcleos de estabilidad» (§3) e «incorporar las habilidades gradualmente» (§9). La petición del arma por piezas encaja ahí sin romper el pilar.

## Paquete A — recomendado (núcleo del pase de niveles)

| # | Propuesta | Puntos de la petición | Codex | Claude |
|---|---|---|---|---|
| A1 | **Dispositivo modular con núcleos de estabilidad** (ver abajo) | 3, 4 | ≈ 7 h | ≈ 6 h |
| A2 | **Una sala nueva por nivel: la sala del núcleo** (ver abajo) | 1, 3, 8 | ≈ 2 h de textos | ≈ 12–14 h |
| A3 | **Emboscada con varios Centinelas** (ver abajo) | 7, 9 | ≈ 5 h | ≈ 4 h |

**A1. Dispositivo modular con núcleos de estabilidad**
- El operador recoge el armazón del dispositivo al empezar N1, con Empuje.
- Cada nivel esconde el núcleo de su física: gravedad en N1, magnetismo en N2 y viento en N3. Al recogerlo, la habilidad se desbloquea.
- En primera persona se ve el dispositivo, que gana piezas al recoger cada núcleo (modelo Tripo o primitivas).
- Reglas:
  - es una regla pura compartida;
  - el núcleo es un hito del equipo: en 2P lo obtienen los dos, para no bloquear al compañero;
  - se conserva entre niveles y «Continuar» concede los núcleos de los niveles anteriores;
  - el reinicio completo (R) solo quita el núcleo del nivel actual.
- Un dato por nivel permite apagar el bloqueo y conceder todas las habilidades, como red de seguridad.

**A2. La sala del núcleo**
- Cada nivel gana un ala nueva donde está su núcleo.
- Esa ala tiene un reto corto que enseña la habilidad nueva sin enemigos, y 2–3 terminales de historia: registros del laboratorio y mensajes de NEXUS.
- Añade unos 2–4 min por nivel y da propósito: recuperar los núcleos para detener a NEXUS.
- Cada nivel tendría su silueta propia:
  - N1, laboratorio con pasillos;
  - N2, naves industriales con grúas;
  - N3, ductos verticales.

**A3. Emboscada con varios Centinelas**
- Tomo de ShooterVR la idea de `EncounterController`.
- Al entrar en una sala marcada:
  1. aparece el aviso «Emboscada»;
  2. la puerta se cierra;
  3. se activan 2–3 Centinelas en dos oleadas;
  4. la puerta se abre cuando todos quedan neutralizados con el entorno.
- Usa el Centinela que ya tenemos, más una regla de encuentro compartida.

## Paquete B — opcional, solo si A va a tiempo

| # | Propuesta | Puntos de la petición | Codex | Claude |
|---|---|---|---|---|
| B1 | **Power-up «Sobrecarga»** (ver abajo) | 2 | ≈ 4 h | ≈ 1 h |
| B2 | **Celda inestable** (ver abajo) | 6, 7 | ≈ 5 h | ≈ 2 h |
| B3 | **Pantalla de resultados por nivel** (ver abajo) | 9 | ≈ 2 h | ≈ 2 h |
| B4 | **Pulido de menús tomado de ShooterVR** (ver abajo) | 9 | — | ≈ 2 h |

**B1. Power-up «Sobrecarga»**
- Es un objeto que se recoge.
- Durante 20 s dobla la fuerza del empuje y reduce a la mitad la recuperación de las habilidades.
- Habría 1–2 por nivel, colocados en las salas opcionales.

**B2. Celda inestable**
- Es la alternativa a «botar las armas».
- Es una caja que, al chocar fuerte, emite una onda radial que derriba y neutraliza a los Centinelas cercanos.
- Se lanza con Empuje o Viento. Es un elemento del entorno, así que respeta el pilar de «sin daño directo».

**B3. Pantalla de resultados por nivel**
- Muestra tiempo, Centinelas neutralizados y núcleos.
- Guarda el mejor tiempo.

**B4. Pulido de menús**
- Pulso holográfico en los paneles, como `UIHoloPulse`.
- Respuesta visual al pasar el ratón por los botones.
- Ganchos de sonido sin clips, para los sonidos que el usuario hará con IA al final.

## No recomiendo
- **Lanzar el propio dispositivo para hacer daño.** Contradice el pilar de «sin daño directo» (GDD §1 y §4.3) y dejaría al jugador sin habilidades. La celda inestable (B2) da la misma sensación respetando el pilar.
- **Generación procedural.** Es la B2-02 del backlog P2 y no se comprometió (D-004). Costaría varios días, tiene riesgo de producir escenarios imposibles y exige determinismo en Fusion. No cabe antes del 10-dic.
- **Armas o habilidades secundarias nuevas.** Quedan fuera por el GDD §13.2.

## Calendario y riesgo
- El paquete A suma unas 14 h de Codex y unas 24 h de Claude. En paralelo son unos 3 días.
- Para que quepa hay que **mover la congelación de contenido del 3 al 6-dic**:
  - 7–8 dic: regresión, recorrido y demostración F5-09;
  - 9-dic: candidato;
  - 10-dic: entrega.
- **Riesgo:** el margen de QA baja de 6 días a 3.
- **Mitigación:**
  - build y prueba de humo diaria;
  - el bloqueo de núcleos se puede apagar con el dato de A1;
  - el respaldo del MVP y el build `F5-10c12` quedan como entregas mínimas.

**Orden de recorte:**
1. B4
2. B1
3. B2
4. B3
5. la emboscada de N3
6. la sala de N3, cuyo núcleo de viento pasaría a la sala existente
7. A3 completo

No se recortan los núcleos de N1 y N2 una vez integrados (se apagan con el dato), ni las pruebas en 1P/2P.

**Rescatado de ShooterVR que ya existe en FRACTURE:** menú con Continuar, guardado, aviso de misión, HUD y una pantalla final.
