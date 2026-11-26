# Pasos del usuario para cerrar el lote (26–27 nov)

## Las dos laptops
- **Laptop A**: la que tiene el proyecto (`D:\RV\Fracture`) y donde trabajamos Codex y yo. Hace las pruebas individuales, actúa de **host** en cooperativo y mide los FPS.
- **Laptop B**: la segunda laptop. Solo se usa en cooperativo, como **cliente**.

Build para todo: **`Builds\F5-08b-cq`**. En A está en `D:\RV\Fracture\Builds\F5-08b-cq`; en B, donde la descomprimas (por ejemplo `C:\Fracture`).

## Resumen
| Paso | Laptop | Tiempo | Qué |
|---|---|---|---|
| 0 | A (y B) | 10 min | Preparar la build y pasarla a B |
| 1 | **A** | 25 min | N2 individual (incluye el Guardián) |
| 2 | **A** | 35 min | N3 individual |
| 3 | **A + B** | 35 min | Cooperativo N2 y N3 (incluye el viento en red) |
| 4 | **A** | 1 h 30 min | Medida de FPS: la lanzo yo y tú no tocas la laptop |
| 5 | — | 5 min | Mandarme las respuestas y las 4 decisiones |

Teclas: **1** empuje · **2** gravedad · **3** magnetismo + · **4** magnetismo − · **5** viento · **clic izquierdo** aplica · **clic derecho** retira la carga apuntada · **Retroceso** (con 3 o 4 seleccionado) reinicia el magnetismo · **R** reinicio (en N3, mantenida: reinicio completo).

Para apuntar las respuestas, usa las tablas de `docs/QA/F5/N2/GUION_PRUEBA_USUARIO_N2.md` y `docs/QA/F5/N3/GUION_PRUEBA_USUARIO_N3.md`. Si prefieres, toma notas sueltas del tipo «M3: sí», «M14b: no, porque…».

---

## Paso 0 — Preparación (laptop A y laptop B)
**En la laptop A:**
1. Cierra Unity, el navegador y todo lo pesado.
2. Abre PowerShell y crea el `.zip` para B:
   ```powershell
   Compress-Archive -Path D:\RV\Fracture\Builds\F5-08b-cq\* -DestinationPath D:\RV\Fracture\Builds\Fracture_F5-08b-cq_cliente.zip -Force
   ```
3. Pasa `D:\RV\Fracture\Builds\Fracture_F5-08b-cq_cliente.zip` a B (USB o nube).

**En la laptop B:**
4. Descomprime el `.zip` en `C:\Fracture`. La ruta tiene que ser corta: las rutas largas fallan.
5. Comprueba que existe `C:\Fracture\Fracture.exe`.

---

## Paso 1 — N2 individual (solo laptop A)
**Abrir N2:** en PowerShell de A,
```powershell
cd D:\RV\Fracture\Builds\F5-08b-cq
.\Fracture.exe -fracture-scene N2_CampoMagnetico
```
y en el menú elige **Individual**.

**1a. Sin ayuda (M1–M5).** No leas el guion antes. Juega hasta la salida y luego responde:
- M1: ¿terminaste? Si no, ¿dónde te quedaste?
- M2: ¿cuántos minutos tardaste?
- M3: ¿entendiste que la compuerta necesita gravedad **y** carga − en la misma caja?
- M4: ¿se entendieron los avisos?
- M5: ¿te quedaste bloqueado? ¿Lo resolvió Retroceso o R?

**1b. Comprobaciones dirigidas.** Cierra el juego y ábrelo otra vez con el mismo comando, para empezar una partida nueva. Sigue la tabla en orden:
- **Magnetismo (M6–M8):** atraer y repeler cajas, la silueta en las cajas METAL, el límite de 2 cargas y que la carga no caduca.
- **Centinela normal (M9–M14c):** adhesión de ~4 s, soltarlo con empuje o gravedad, inmunidad de ~2 s, neutralizarlo con caja o foso, las dos vías de la compuerta y si cruza la compuerta abierta.
- **Guardián (M21–M25).** Está en Z3, detrás de la compuerta G.
  1. **M21:** antes de abrir la compuerta G, mira al Guardián (el Centinela grande con armadura): no se mueve. Abre la compuerta: empieza a patrullar y a perseguirte.
  2. **M22:** empújalo (1); después empuja al Centinela normal. El Guardián se desplaza menos y no queda neutralizado.
  3. **M24:** cárgalo (3 o 4): queda inmóvil ~4 s. Repite y suéltalo antes con empuje (1) o gravedad (2).
  4. **M23** (déjala para el final, porque lo neutraliza): empuja `Caja_06`, la caja que tiene al lado, hacia él con fuerza. Queda neutralizado. Camina a través de él y dispárale: tú y los disparos lo atraviesan.
  5. **M25:** tu opinión: ¿se distingue del Centinela normal? ¿Te pareció justo o frustrante?

---

## Paso 2 — N3 individual (solo laptop A)
**Abrir N3:**
```powershell
cd D:\RV\Fracture\Builds\F5-08b-cq
.\Fracture.exe -fracture-scene N3_AccesoNucleo
```
y luego **Individual**.

**2a. Sin ayuda (N1–N7).** Juega hasta la salida sin leer el guion y responde: si terminaste, cuánto tardaste, si entendiste el receptor con viento, las rejillas, la fase 2 y los avisos de NEXUS, y si te quedaste bloqueado.

**2b. Comprobaciones dirigidas (N8–N20).** Partida nueva con el mismo comando. Sigue la tabla **en orden**: algunas filas necesitan que todavía no se haya hecho la siguiente.
- Viento sobre carril y receptor (N8–N9).
- Centinela del pasillo este (N10–N12).
- Contrapeso, rejillas, persianas y pantalla (N13–N16).
- Retroceso y R (N17–N18).
- Victoria (N19–N20).

**2c. Pantalla final de campaña (N21).** Abre `Fracture.exe` **sin** el atajo: Individual → Continuar. Si llegas a N3, gánalo y comprueba que aparece la pantalla final. Si la campaña no está en N3, apúntalo y salta esta fila.

---

## Paso 3 — Cooperativo (laptop A = host, laptop B = cliente)
Las dos laptops necesitan internet. No hace falta tocar nada de la región.

### 3a. N2 cooperativo
1. **Laptop A:** en `D:\RV\Fracture\Builds\F5-08b-cq` ejecuta `.\Fracture.exe -fracture-scene N2_CampoMagnetico` y elige **Cooperativo → Crear**.
2. **Laptop B:** en `C:\Fracture` ejecuta `.\Fracture.exe -fracture-scene N2_CampoMagnetico` y elige **Cooperativo → Unirse**.
3. Haz las filas en este orden:

| Fila | Laptop A (host) | Laptop B (cliente) | Comprobar |
|---|---|---|---|
| M15 | Gravedad (2) a una caja | Carga − (4) a la misma caja | La compuerta se abre en las dos |
| M16 | Carga a la vez que B (con una sola plaza libre) | Carga a la vez que A | Solo entra una carga, igual en las dos |
| M16b | Mira la pantalla | Con 3 o 4 apunta a una caja METAL, luego a una normal | B ve la silueta solo en la METAL; A no la ve |
| M16c | Carga + una caja METAL | Carga − otra cercana | Se unen; las dos ven «· UNIDO» legible |
| M16d | Lanza `Caja_06` al Guardián | Observa | Las dos lo ven neutralizado en el mismo sitio |
| M17 | Deja cargas puestas | Cierra el juego, ábrelo y Cooperativo → Unirse | B ve el estado actual |
| M18 | Con B fuera, termina N2 solo | Juego cerrado | A gana sin problemas |
| M19–M20 | Observa | Observa | ¿Algo distinto entre las dos? ¿Tirones o retraso? |

### 3b. N3 cooperativo (incluye el viento en red)
1. **Laptop A:** `.\Fracture.exe -fracture-scene N3_AccesoNucleo` → **Cooperativo → Crear**.
2. **Laptop B:** `.\Fracture.exe -fracture-scene N3_AccesoNucleo` → **Cooperativo → Unirse**.
3. Haz las filas en este orden (salir y volver a entrar va **antes** de la victoria):

| Fila | Laptop A (host) | Laptop B (cliente) | Comprobar |
|---|---|---|---|
| N22 | Carga − (4) a la caja | Viento (5) hacia el receptor | El acceso se abre en las dos |
| N23 | Sella una rejilla | Sella la otra | Las dos ven los mismos sellos y la fase 2 |
| N24 | Sigue jugando | Cierra el juego, ábrelo y Unirse | B ve hitos, sellos y piezas actuales |
| N25 | Observa | Sube a la pasarela y haz los 2 impactos (3/4 + Retroceso entre uno y otro) | B cabe junto a la caja y los impactos cuentan en las dos |
| N26 | Entra en la salida (o lo hace B) | — | Las dos muestran «Misión completada» |
| N27 | Partida nueva: termina N3 solo | No entres, o sal a mitad | A gana solo |
| N28–N29 | Observa | Observa | ¿Algo distinto? ¿Tirones? ¿Pasos demasiado estrechos para B? |

---

## Si algo sale raro (en cualquier paso)
1. **No vuelvas a abrir el juego** en esa laptop: cada arranque sobrescribe el registro.
2. En el Explorador de archivos, pega `%USERPROFILE%\AppData\LocalLow\AxlRoss\FRACTURE` y copia `Player.log`.
3. Renómbralo con laptop y prueba, por ejemplo `Player_B_N3_N24.log`, y déjalo en `D:\RV\Fracture\QA_Salida\Usuario\`. Si es de B, pásalo a A por USB o nube.

---

## Paso 4 — Medida de FPS (solo laptop A; la lanzo yo)
1. En A: cierra Unity y todo lo demás, deja la laptop enchufada y desactiva la suspensión mientras dure.
2. Escríbeme: **«PC en reposo, mide FPS»**.
3. Yo lanzo N1 T12c 2P, N2 y N3 (Offline, Host y Cliente). Dura unos 90 minutos.
4. Mientras tanto **no toques el ratón ni el teclado** y no cambies de ventana: la medida necesita que la ventana del juego tenga el foco. Te aviso al terminar.

La laptop B no se usa en este paso.

---

## Paso 5 — Lo que me mandas al final
1. Las respuestas: M1–M25 y N1–N29.
2. Los `Player.log`, si hubo algo raro.
3. Cuatro decisiones:
   1. **T7-rechazo-reinicio:** ¿lo aceptas como cubierto por la prueba unitaria y la guarda de conexión? (Recomendado: sí.)
   2. **Guardián:** ¿se queda o se retira? (Plazo D-048: 1-dic.)
   3. **D1:** ¿pasa el control del 27-nov?
   4. **D3** (solo si D1 falla): ¿se retiran los tres enemigos nuevos? (Recomendado: sí.)
