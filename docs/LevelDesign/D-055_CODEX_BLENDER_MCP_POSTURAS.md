# D-055 — Codex + Blender por MCP para el aspecto visual (modifica D-054 p. 1 y el reparto de D-049): posturas

**Petición del usuario (2026-12-03):** «quiero ahorrar los tokens de Claude, por eso quiero que solo Codex y Blender se conecten vía MCP para trabajar el aspecto visual del juego, ya que no me gusta cómo quedan los escenarios: muy genéricos y en cierta forma iguales, no se logran diferenciar».

Contexto:
- D-054 aprobada hoy: Blender 4.5.10 LTS instalado; modelos propios por scripts Python, **sin MCP**; Claude modela y monta.
- Piloto N2 en `claude/D054-N2` (sin integrar): 4 piezas (bobina, viga I, consola, panel), 28 instancias, 45 128 triángulos en Z2/Z3; capturas en `D:/RV/Fracture/QA_Salida/F5/D-054/`.
- CLAUDE.md/D-006: solo Claude opera el Unity Editor; Codex tiene `unityMCP` desactivado en `tools/codex.sh`.
- `uv` 0.12.19 instalado; Codex admite servidores MCP en `~/.codex/config.toml`.
- Congelación de contenido al cierre del 8-dic (D-052). D-049 anotaba que la suscripción de Codex caducaba el 3-dic.
- Sesión D-053 reserva Z1 de N1–N3 y `Assets/02_Prefabs/Dispositivo/`.

## Postura de Claude
1. **De acuerdo con pasar la producción visual a Codex.** Claude se queda en coordinar, montar en Unity y probar; el modelado, los materiales y la propuesta de composición pasan a Codex.
2. **MCP de Blender para Codex: sí, acotado.** Lo que aporta frente a `blender -b` es que Codex **vea** el resultado (captura del visor) e itere. Condiciones:
   - paquete `blender-mcp` (addon + servidor por `uvx`) con versión fijada; es software de terceros que se descarga: lo aprueba el usuario;
   - Blender abierto con el addon solo mientras Codex trabaja; el MCP ejecuta Python arbitrario en Blender, así que las exportaciones van solo al worktree de Codex (`.worktrees/codex/...`) y nunca a la carpeta principal;
   - cada pieza sigue teniendo su script `.py` reproducible (evidencia de autoría, D-054 p. 1); el MCP sirve para mirar e iterar, no sustituye al script.
3. **Unity sigue siendo de Claude**, pero con el mínimo de tokens: Codex entrega, junto a los FBX, un archivo de colocación (JSON con pieza, posición, rotación, material) y un único script de Editor genérico que lo aplica; Claude lo ejecuta, guarda, prueba y captura.
4. **Lo que hace que los niveles parezcan iguales** no es la falta de utilería pequeña: los tres usan paredes de paneles claros parecidas, el mismo techo y la misma luz neutra. La diferencia debe venir de:
   - **envolvente por nivel** (paredes, suelo, techo): N1 laboratorio blanco con vidrio y bancos; N2 nave industrial de acero oscuro con grandes torres de bobinas y grúa; N3 conductos de grafito con turbinas y núcleo violeta;
   - **2–3 piezas protagonistas por nivel**, visibles desde la entrada de cada zona;
   - **luz y niebla** propias (ya en la guía F5-10, pero hoy son poco contrastadas).
   Todo sin colliders nuevos, sin cambiar rutas ni colores reservados (guía F5-10).
5. **Orden:** N2 primero (el piloto ya existe; Codex lo rehace o mejora), luego N3 y N1 fuera de Z1. Calendario: producción hasta el 7-dic, el 8-dic regresión; los lotes de Blender siguen siendo lo primero que se recorta (D-054 p. 5). Cada lote: revisión cruzada (Claude revisa lo de Codex), EditMode, humo y recorrido 1P/2P, FPS b/c en PASA.
6. **Riesgo principal:** que la suscripción o la cuota de Codex se acabe a mitad del pase. Si pasa, Claude retoma con scripts sin MCP (D-054) desde lo ya integrado.

## Postura de Codex (`QA_Salida/Codex/D-055/postura_codex.md`; 36 804 tokens, esfuerzo medium)
**Estoy de acuerdo con D-055, condicionado a un piloto y a ampliar expresamente los archivos autorizados a Codex.** El reparto actual de AGENTS.md no incluye producción `.py`, `.blend` ni FBX. Ahorrar tokens de Claude es razonable; el ahorro total debe medirse, porque las capturas y las iteraciones también consumen cuota.

Las capturas de N2 muestran que añadir piezas mantiene dominantes los paneles claros y la iluminación similar. Priorizaría envolvente, siluetas grandes y composición; conservaría las piezas útiles del piloto.

**CLI y MCP:** sí, `codex exec` puede utilizar servidores MCP configurados; que Codex sea no interactivo no implica que Blender funcione sin interfaz. Para el flujo propuesto, Blender debe estar abierto con el addon activo. Hay que comprobar que las capturas llegan como imágenes utilizables. [Documentación oficial](https://developers.openai.com/codex/noninteractive/).

Configuración orientativa en `~/.codex/config.toml`; sustituir los marcadores por ruta y versión verificadas, con addon compatible:
```toml
[mcp_servers.blender]
command = "C:/RUTA/VERIFICADA/uvx.exe"
args = ["blender-mcp==VERSION_VALIDADA"]
enabled = true
required = true
startup_timeout_sec = 60
tool_timeout_sec = 120
```
El bloque sigue la [configuración MCP oficial](https://developers.openai.com/codex/mcp/). Verificaría además que el lanzador no lo deshabilita. **Aquí no está conectado Blender MCP y `codex` no aparece en PATH; no he probado esa conexión.**

- **Sandbox y seguridad:** esta sesión es de solo lectura. La producción requerirá una ejecución autorizada con escritura limitada al worktree; nunca desactivar globalmente el sandbox. El Python ejecutado por Blender puede operar fuera del aislamiento de Codex: indicar una carpeta de exportación no constituye protección.
- Exigiría instalación aprobada, servidor/addon revisados y fijados, conexión solo local, sin servicios externos ni descarga de modelos; permisos del proceso restringidos y validación de rutas absolutas para impedir escrituras fuera del worktree. Mantener scripts reproducibles y fuentes propias.
- **Cuota:** D-049 advierte vencimiento el 3-dic; no tengo evidencia de renovación ni saldo. Confirmar capacidad hasta el cierre, incluida revisión. La cuota depende del plan y del trabajo; usar API supone facturación aparte. [Condiciones oficiales](https://developers.openai.com/codex/pricing/).
- **Calendario:** piloto N2 integrado y evaluado el 4-dic; producción e integración cerradas el 7; 8-dic reservado para regresión, rendimiento y build. Si MCP no supera pronto conexión, captura y exportación, continuar con scripts por lotes, que también permiten generar imágenes.
- **D-053:** excluir Z1 de N1–N3 y `Assets/02_Prefabs/Dispositivo/`, también de cualquier colocador automático. Claude mantiene un único responsable por escena.

Diferenciaría los niveles con geometría reconocible incluso sin color:
- **N1:** laboratorio dañado, módulos claros horizontales, bancos de ensayo y marcos de observación; luz fría uniforme.
- **N2:** nave industrial, acero oscuro, pórticos y bobinas monumentales; cobre mate desaturado y luz cenital cálida.
- **N3:** conductos de grafito, costillas profundas y turbinas fijas que encuadren NEXUS; contraste y violeta ambiental, sin ocultar rejillas ni banda alta.

Respetaría colores reservados, rutas y soluciones; sin nuevos colliders, física ni reglas visuales falsas. Evitaría grandes transparencias y efectos costosos.

**Reparto:** Codex produce modelos, scripts, especificaciones de materiales, capturas y manifiesto de colocación; el importador genérico solo si se autoriza expresamente. Claude revisa, opera exclusivamente Unity, crea materiales URP, monta, guarda y prueba. Cada lote exige comparación visual, EditMode, recorrido 1P/2P y rendimiento aceptable; el usuario valida que la diferencia visual le satisface.

MCP sería una ayuda para iterar, no una garantía de calidad: `blender -b` también puede renderizar. No modificaría archivos ni instalaría nada durante esta postura; no he realizado cambios.

## Decisión del usuario
2026-12-03: «Sí, apruebo» (consolidada). Sobre el MCP, a recomendación de Claude: **«Sin MCP primero»**: Codex trabaja con scripts y `blender -b` con renders PNG en su worktree; el MCP de Blender solo se reconsidera si el piloto de N2 demuestra que no basta (nueva aprobación y descarga). Cuota: «continúa con esta cuenta, luego cambiamos de cuenta».
