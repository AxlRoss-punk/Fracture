# F5-3.e — Campaña N2→N3 en el Editor (2026-11-24, Claude)

Cambios (sin código):
- `Campana_Fracture.asset`: nivel 3 «Acceso al Núcleo» habilitado (`_enabled 1`, `_final 1`); `_networkContentVersion` cambia de F5-08a.2 a F5-3c.1, para que un token antiguo no case.
- `EditorBuildSettings`: N3 en el índice 6.
- N3: `OfflineCampaignAdapter._levelId` y `FusionCampaignAdapter._levelId` cambian de 2 (copiados de N2) a 3.

Prueba en Play Offline:
1. `CampaignLaunch.Set(N2, epoch 1, writesProgress false)` y carga de N2. Resultado: IsCampaign=True, Playing, actual N2, final False.
2. **Intervención de QA**: `EndStep(victoryConfirmed=true)` en el tick siguiente al último del flujo. Resultado: VictoryCountdown con destino N3 y 5 s de cuenta atrás.
3. Pasan los 5 s: se carga N3 sola. Resultado: IsCampaign=True, Playing, actual N3, final True, llegada confirmada, contexto N3 epoch 2 op 1, RequireRetryRelease True.
4. **Intervención de QA**: victoria en N3. Resultado: estado **Final**, BlocksGameplay True.
5. La consola no tiene errores ni avisos.

Victoria real de N3 jugada: `recorrido_1P.md`, en escena directa, sin campaña.
