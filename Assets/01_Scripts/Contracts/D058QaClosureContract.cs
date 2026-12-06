using System;
using System.Collections.Generic;
using System.Linq;

namespace Fracture.Contracts
{
    // Extensión optativa: los logs anteriores conservan beam vacío.
    [Serializable] public sealed class D058QaBeam
    {
        public int boss = 1002, charges, maximum;
        public string phase = "", state = "", cause = "";
        public ulong start, end, discharge, pulse, pulseTick, healthRevision, shieldRevision;
        public float ox, oy, oz, dx, dy, dz, bx, by, bz, distance, damage, warning, interval, cooldown;
        public double invulnerableUntil;
        public bool available, active, safe, visible, targeted, grace, rules;
    }
    // C# 5 intencional: PowerShell carga ESTE contrato con Add-Type; no hay un segundo validador.
    [Serializable] public sealed class D058QaActor
    {
        public string damageCause = "", playerRole = "";
        public int id, camouflage, checkpoint;
        // Aditivo en v1: -1 significa evidencia antigua sin contador personal, nunca gasto probado.
        public int charged = -1;
        public bool local, active;
        public ulong generation, camouflageRevision;
        public float health, energy, x, y, z, retrySeconds, checkpointSeconds, restartSeconds;
        public float qx, qy, qz, qw = 1;
        public double regenerationAt;
    }
    [Serializable] public sealed class D058QaPart
    {
        public ulong id, generation, bank;
        public int state;
    }
    [Serializable] public sealed class D058QaClosureSample
    {
        public string contract = "d058-closure-v1", scenario = "", role = "", operatorRole = "", key = "", room = "", label = "";
        public string scene = "", level = "", target = "", phase = "", recovery = "", cause = "", diagnostic = "", notice = "", pursuers = "";
        public string inventory = "", logical = "", world = "", census = "", subscriptions = "", durable = "", durableLevel = "", process = "";
        public string provenance = "guiado";
        public ulong run, epoch, operation, saveRevision, station, recoveryId, anchor, durableRevision, durableStation;
        public ulong campaignEpoch;
        public long utcTicks, tick, deadline, inputTick, decisionTick;
        public long requestTick = -1;
        public double simulationTime, sceneStartTime, regenerationRate, regenerationCeiling;
        public int frame, lives, permissions, bosses, weapons, actorCount, avatars, runners, offline, gateways, subject;
        public int charged, movingBodies, bodyRecoveries, retryCheckpoints, baseShots, trapChanges;
        public bool compatible, ready, authority, authorityRules, admission, menu, focused, grenade, flight, canonical;
        public bool writeSucceeded, chasingLocal, canCatchLocal, inCamouflageVolume, pendingWrites, synthetic, canRestart;
        public float delta, reserveHost, reserveCompanion;
        public D058QaActor[] players = new D058QaActor[0];
        public D058QaPart[] parts = new D058QaPart[0];
        public D058QaBeam[] beam = new D058QaBeam[0];
    }

    /// <summary>Contrato de evidencia, sin Unity, E/S, inyección de permisos ni decisiones de juego.
    /// Las marcas delimitan observaciones: nunca convierten una afirmación humana en PASA.</summary>
    public static class D058QaClosureContract
    {
        public const string Version = "d058-closure-v1";
        private static readonly ulong[] PartIds = { 1001, 1002, 1003, 2001, 2002, 2003, 3001, 3002, 3003 };
        public static readonly string[] Scenarios = { "Q2", "Q3early", "Q3edge", "Q3late", "Q4a", "Q4b", "Q5a", "Q5b", "Q6a", "Q6b", "T1", "T1Synthetic", "FPSb", "FPSc", "Camouflage", "QBeam" };
        public static bool CanAuto(string scenario)
        { return scenario == "Q5b" || scenario == "Q6b" || scenario == "T1Synthetic" || scenario == "QBeam"; }
        // Se conserva exactamente el conjunto y los validadores históricos de evidencia B8h.
        // Leer un log anterior no habilita su ruta para nuevas ejecuciones.
        private static bool CanValidateAutoEvidence(string scenario)
        { return CanAuto(scenario) || scenario == "Q6a" || scenario == "Q4b"; }
        public static bool CanAuto(string scenario, string level, string operatorRole)
        { return AutoUnavailableReason(scenario, level, operatorRole).Length == 0; }
        public static string AutoUnavailableReason(string scenario, string level, string operatorRole)
        {
            // B8h-fix1: las cuatro variantes N2 fallaron antes de la primera recogida.
            // No habilitar por proximidad, NavMesh de enemigos ni evidencia de dobles.
            if (scenario == "Q6a" || scenario == "Q4b") return AutoUnavailableReason(scenario);
            if (!CanAuto(scenario)) return AutoUnavailableReason(scenario);
            return "";
        }
        public static string AutoUnavailableReason(string scenario)
        {
            if (scenario == "Q6a") return "Guiado Q6a (B8h-fix1): falta ruta declarada con barridos de cápsula y alcance/visibilidad de E a Parte_2001 y N2_S1. Desde la aparición N2 las tres partes están ocluidas; 2002/2003 requieren Barrera_Magnetismo. Recoger solo 2001 después de guardar es compatible con B8b, pero falta acreditar ese recorrido, el gasto de Empuje y el movimiento de una caja.";
            if (scenario == "Q4b") return "Guiado Q4b (B8h-fix1): falta ruta declarada con barridos de cápsula a Parte_2001 y N2_S1 y captura real por Centinela_Z1. La aproximación directa a partes falla por oclusión y la NavMesh N2 da PathPartial; la cercanía del Centinela no acredita derrota/restauración ni entrada tardía.";
            if (CanAuto(scenario)) return "";
            if (scenario.StartsWith("Q3", StringComparison.Ordinal) || scenario == "Q5a")
                return "Guiado: prólogo, jefe y salida N1 requieren recorrido real; R y corte ya son automáticos.";
            if (scenario == "Q4a") return "Guiado: falta conducir prólogo/jefe/salida y derrotas hasta game over; los intentos de conexión deben coincidir con las cuatro fases reales, sin alargarlas.";
            if (scenario == "FPSc") return "Guiado: R corta es secuenciable, pero falta un circuito natural de expulsión/recuperación acreditado en N1–N3.";
            if (scenario == "Q2") return "Guiado: falta conducir N1→N2, jefe y ambas estaciones respetando el reposo energético entre salida y llegada.";
            if (scenario == "T1") return "Guiado: faltan prólogo, nueve partes, granada con recuperación, derrota colectiva y los jefes/salidas hasta Final en una campaña continua.";
            if (scenario == "FPSb") return "Guiado: falta circuito natural con cápsulas y gasto/movimiento sostenidos en los seis tramos, conservando foco durante 60 s.";
            if (scenario == "Camouflage") return "Guiado: falta ruta a escondite/Centinela que acredite ocultación, salida, sprint, disparo, persecución y captura próxima reales.";
            return "Guiado: el recorrido completo requiere acciones aún no conducidas por este arnés.";
        }
        // La procedencia no sustituye ninguna comprobación de estado/efecto de Validate.
        // También se aplica a los procesos auxiliares (semilla Q5b) que no contienen todos los pasos.
        public static void ValidateProvenance(string scenario, string provenance, D058QaClosureSample[] samples)
        {
            Need(Scenarios.Contains(scenario) && (provenance == "guiado" || provenance == "auto-script"), "Procedencia desconocida");
            Need(samples != null && samples.Length > 0 && samples.All(s => s != null && s.scenario == scenario && s.provenance == provenance), "Procedencias/escenarios mezclados o ausentes");
            if (provenance == "guiado") return;
            Need(CanValidateAutoEvidence(scenario), AutoUnavailableReason(scenario));
            if (scenario == "Q6a" || scenario == "Q4b") ValidateAutoRestore(scenario, samples);
            if (scenario == "Q5b" && samples[0].role != "Client")
                Need(samples.Count(s => s.label == "auto-save") == 1, "Auto Q5b sin orden de interacción real");
            if (scenario == "T1Synthetic" && samples[0].role == samples[0].operatorRole)
                Need(samples.Count(s => s.label == "auto-push") == 1, "Auto T1 sintético sin orden de entrada");
            if (scenario != "Q6b") return;
            Need(samples.Select(s => s.process).Distinct().Count() == 1, "Auto Q6b requiere los mismos procesos durante diez ciclos");
            string launch = samples[0].role == "Client" ? "auto-join" : "auto-new";
            Need(samples.Count(s => s.label == "auto-menu") == 10 && samples.Count(s => s.label == launch) == 9, "Auto Q6b sin diez salidas/nueve arranques");
            for (int cycle = 1; cycle <= 10; ++cycle)
            {
                var play = At(samples, "play" + cycle); var menu = At(samples, "menu" + cycle);
                Need(samples.Count(s => s.label == "auto-menu" && s.utcTicks > play.utcTicks && s.utcTicks < menu.utcTicks) == 1,
                    "Auto Q6b salida fuera de su ciclo");
                if (cycle < 10) Need(samples.Count(s => s.label == launch && s.utcTicks > menu.utcTicks && s.utcTicks < At(samples, "play" + (cycle + 1)).utcTicks) == 1,
                    "Auto Q6b arranque fuera de su ciclo");
            }
        }
        private static void ValidateAutoRestore(string scenario, D058QaClosureSample[] samples)
        {
            // El cliente Q4b solo tiene historia posterior a la restauración. En Q6a observa al host.
            Need(samples.All(s => s.operatorRole != "Client" || scenario == "Q4b"), "Auto Q6a solo conduce Offline/Host");
            Need(samples.Where(s => s.ready).All(s => s.level == "N2"), "Auto B8h solo acredita preparación N2");
            Need(samples.Where(s => s.ready).All(s => s.synthetic), "Auto B8h sin declaración de preparación sintética");
            foreach (var label in new[] { "saved", "mutated", "restored", "resumed", "joined" })
            {
                var marks = samples.Where(s => s.label == label).ToArray();
                if (marks.Length == 0) continue; // Validación también por lanzamiento, antes de concatenar Continuar.
                Need(marks.Length == 1, "Marca Auto duplicada: " + label);
                var mark = marks[0];
                if (label == "resumed" || label == "joined")
                {
                    Need(mark.canonical && mark.ready, "Auto sin pose canónica inmediata: " + label);
                    if (label == "resumed") Need(samples.Count(s => s.process == mark.process && s.label == "watch-resumed"
                        && s.utcTicks < mark.utcTicks) == 1, "Auto Continuar sin observación canónica armada en ambos peers");
                    continue;
                }
                if (mark.role == "Client") continue;
                string[] commands = label == "saved" ? new[] { "auto-part", "auto-push", "auto-save-s1" }
                    : label == "mutated" ? new[] { "auto-part", "auto-push" } : new[] { "auto-defeat" };
                var previous = samples.Where(s => s.process == mark.process && s.utcTicks < mark.utcTicks
                    && (s.label == "start" || s.label == "saved" || s.label == "mutated")).LastOrDefault();
                Need(previous != null, "Auto sin inicio de etapa: " + label);
                long after = previous.utcTicks;
                foreach (string command in commands)
                {
                    var orders = samples.Where(s => s.process == mark.process && s.label == command
                        && s.utcTicks > previous.utcTicks && s.utcTicks < mark.utcTicks).ToArray();
                    Need(orders.Length == 1 && orders[0].utcTicks > after, "Auto sin orden única/en orden: " + command);
                    var order = orders[0];
                    var done = samples.Where(s => s.process == mark.process && s.label == "auto-done"
                        && s.utcTicks > order.utcTicks && s.utcTicks < mark.utcTicks).OrderBy(s => s.utcTicks).FirstOrDefault();
                    Need(done != null, "Auto sin efecto terminado: " + command);
                    after = done.utcTicks;
                    Need(done.run == order.run && done.ready, "Auto cambió de partida o perdió preparación");
                    if (command != "auto-defeat") Need(done.epoch == order.epoch, "Auto tuvo una recuperación inesperada durante la acción");
                    if (command == "auto-part") Need(done.inventory != order.inventory && order.parts.Any(p => p.state == 0
                        && done.parts.Any(q => q.id == p.id && q.generation == p.generation && q.state == 1)), "Auto sin recogida real de parte disponible");
                    if (command == "auto-push")
                    {
                        var actor = Local(order); var end = done.players.Single(p => p.id == actor.id);
                        Need(done.epoch == order.epoch && end.generation == actor.generation && actor.charged >= 0
                            && end.charged > actor.charged && done.movingBodies > order.movingBodies, "Auto sin gasto personal y movimiento nuevos");
                    }
                    if (command == "auto-save-s1") { Saved(done); Need(done.station % 10 == 1 && done.saveRevision > order.saveRevision, "Auto no guardó S1"); }
                    if (command == "auto-defeat") Need(done.canonical && done.epoch > order.epoch && done.lives == order.lives - 1
                        && mark.epoch == done.epoch && mark.recoveryId == done.recoveryId && mark.lives == done.lives
                        && done.cause == "TeamDown" && samples.Any(s => s.process == order.process && s.utcTicks > order.utcTicks
                            && s.utcTicks < done.utcTicks && s.players.Any(p => p.local && p.health <= 0)), "Auto sin derrota real y restauración única");
                }
            }
        }
        public static string[] Steps(string scenario)
        {
            switch (scenario)
            {
                case "QBeam": return new[] { "start", "beam-safe-start", "beam-safe-end", "end" };
                case "Q2": return new[] { "start", "boss", "savedN1", "beforeExit", "arrivedN2", "savedN2" };
                case "Q3early": case "Q3edge": case "Q3late": return new[] { "start", "boss", "armed", "returned" };
                case "Q4a": return new[] { "start", "closedVictory", "closedLoading", "closedRestore", "closedGameOver" };
                case "Q4b": return new[] { "start", "saved", "restored", "joined" };
                case "Q5a": return new[] { "start", "boss", "savedN1", "beforeClose", "resumed" };
                case "Q5b": return new[] { "start", "saved", "clientSeed", "clientMenu" };
                case "Q6a": return new[] { "start", "saved", "mutated", "resumed" };
                case "Q6b": return Enumerable.Range(1, 10).SelectMany(i => new[] { "play" + i, "menu" + i }).ToArray();
                case "T1": return new[] { "start", "boss", "grenadeReady", "grenadeRecovered", "saved", "defeated", "N2boss", "N3boss", "final" };
                case "T1Synthetic": return new[] { "start", "regression" };
                case "FPSb": case "FPSc": return new[] { "start", "window", "windowEnd" };
                case "Camouflage": return new[] { "start", "hidden", "exit", "hiddenAgain", "sprint", "hiddenFire", "fire", "chase", "chaseHidden", "near", "caught" };
                default: throw new ArgumentException("Escenario D058 desconocido: " + scenario);
            }
        }
        private static void Need(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
        private static D058QaClosureSample At(D058QaClosureSample[] samples, string label)
        {
            var rows = samples.Where(s => s.label == label).ToArray();
            Need(rows.Length == 1, "Marca ausente/duplicada: " + label);
            return rows[0];
        }
        private static D058QaActor Local(D058QaClosureSample s)
        {
            Need(s.players.Count(p => p.local) == 1, "Sin avatar local único: " + s.label);
            return s.players.Single(p => p.local);
        }
        private static D058QaActor Subject(D058QaClosureSample s)
        { return s.players.Single(p => p.id == s.subject); }
        private static bool SameEquipment(D058QaClosureSample a, D058QaClosureSample b)
        { return a.inventory.Length > 0 && a.inventory == b.inventory && a.permissions == b.permissions; }
        private static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
        // Los roles son las plazas del carry, no la autoridad de entrada del proceso que observa.
        private static void EnergyTransfer(D058QaClosureSample from, D058QaClosureSample to, bool carried, bool sameWorld)
        {
            Need(from.players.Length > 0 && from.players.Length == to.players.Length
                && from.players.Select(p => p.playerRole).Distinct().Count() == from.players.Length
                && from.players.All(p => p.playerRole == "Host" || p.playerRole == "Companion"), "Q2 sin plazas energéticas únicas");
            Need(Finite(from.regenerationRate) && from.regenerationRate > 0 && Finite(from.regenerationCeiling)
                && from.regenerationCeiling > 0 && from.regenerationRate == to.regenerationRate
                && from.regenerationCeiling == to.regenerationCeiling, "Q2 sin balance energético coherente");
            foreach (var a in from.players)
            {
                var matches = to.players.Where(p => p.playerRole == a.playerRole && p.id == a.id).ToArray();
                Need(matches.Length == 1 && Finite(a.energy) && Finite(matches[0].energy), "Q2 cambió las plazas/recursos personales");
                double maximum = a.energy;
                if (carried)
                {
                    // Solo ticks de la nueva escena: la carga y su reloj anterior no dan energía.
                    double seconds = sameWorld ? 0 : to.simulationTime - Math.Max(to.sceneStartTime, matches[0].regenerationAt);
                    Need(Finite(seconds) && to.sceneStartTime >= 0, "Q2 reloj de llegada inválido");
                    maximum = Math.Max(a.energy, Math.Min(from.regenerationCeiling, a.energy + Math.Max(0, seconds) * from.regenerationRate));
                }
                else
                {
                    Need(!sameWorld || (to.epoch == from.epoch && to.simulationTime >= from.simulationTime), "Q2 cambió de mundo/reloj entre extremos");
                    // Entre marcas se exige reposo. Solo se admite la regeneración, nunca cápsulas/gasto.
                    double seconds = sameWorld ? to.simulationTime - Math.Max(from.simulationTime, a.regenerationAt)
                        : (to.utcTicks - from.utcTicks) / 10000000d;
                    Need(Finite(seconds) && Finite(a.regenerationAt) && a.regenerationAt >= 0, "Q2 reloj energético inválido");
                    maximum = Math.Max(a.energy, Math.Min(from.regenerationCeiling, a.energy + Math.Max(0, seconds) * from.regenerationRate));
                }
                Need(matches[0].energy >= a.energy - .1 && matches[0].energy <= maximum + .1,
                    "Q2 rellenó/perdió energía de " + a.playerRole);
            }
        }
        private static void Saved(D058QaClosureSample s)
        {
            Need(s.ready && !s.pendingWrites && s.saveRevision > 0 && s.station > 0 && s.writeSucceeded, "Sin confirmación de estación: " + s.label);
            if (s.authority) Need(s.durableRevision == s.saveRevision && s.durableStation == s.station && s.durable.Length > 0,
                "Confirmación sin lectura durable del host: " + s.label);
        }
        private static void Restored(D058QaClosureSample saved, D058QaClosureSample restored)
        {
            Need(restored.ready && restored.canonical && restored.anchor == saved.station && restored.level == saved.level && restored.run == saved.run
                && restored.epoch > saved.epoch && restored.station == saved.station && restored.saveRevision >= saved.saveRevision,
                "Restauración sin ancla/poses canónicas declaradas");
            Need(SameEquipment(saved, restored) && saved.logical == restored.logical, "Restauración lógica/inventario divergente");
            Need(saved.players.Length == restored.players.Length && saved.players.OrderBy(p => p.id).Zip(restored.players.OrderBy(p => p.id),
                (a, b) => Math.Abs(a.energy - b.energy) <= .1f).All(v => v), "Restauración rellenó o perdió energía");
            Need(restored.lives <= saved.lives && restored.lives > 0 && restored.players.All(p => p.active && p.health == 100), "Restauración repuso vidas o no recuperó salud segura");
        }
        public static void Validate(string scenario, string role, D058QaClosureSample[] samples)
        {
            Need(Scenarios.Contains(scenario) && samples != null && samples.Length >= 2, "SIN EVIDENCIA: escenario/muestras");
            Need(role == "Offline" || role == "Host" || role == "Client", "Rol desconocido");
            Need(samples.All(s => s != null && s.players != null && s.parts != null && s.diagnostic != null && s.key != null && s.process != null), "Muestra incompleta");
            Need(samples.All(s => s.contract == Version && s.scenario == scenario && s.role == role), "Perfil/rol/contrato mezclados");
            ValidateProvenance(scenario, samples[0].provenance, samples);
            Need(samples.Select(s => s.key).Distinct().Count() == 1 && samples[0].key.StartsWith("fracture.qa.campaign.D058.", StringComparison.Ordinal), "Clave fuera del espacio QA D058");
            Need(samples.All(s => s.diagnostic.Length == 0), "Diagnóstico de error en la observación");
            Need(samples.Zip(samples.Skip(1), (a, b) => b.utcTicks >= a.utcTicks).All(v => v), "Reloj desordenado");
            var steps = Steps(scenario); long previous = -1;
            foreach (var step in steps)
            {
                var s = At(samples, step); Need(s.utcTicks > previous, "Marcas fuera de orden: " + step); previous = s.utcTicks;
                if (!step.StartsWith("closed", StringComparison.Ordinal) && step != "beforeClose" && step != "clientMenu"
                    && !step.StartsWith("menu", StringComparison.Ordinal)) Need(s.ready, "Marca sin mundo preparado: " + step);
                if (!s.menu && s.ready) Need(s.compatible && s.authorityRules && s.authority == (role != "Client"), "Perfil/autoridad incompatible");
            }
            var start = At(samples, steps[0]);
            if (scenario == "QBeam") ValidateBeam(samples);
            Need(start.ready && start.compatible && start.run > 0 && start.epoch > 0, "Inicio no preparado");
            Need(samples.All(s => s.process.Length > 0) && samples.GroupBy(s => s.process).All(g =>
                g.Last().frame > g.First().frame && g.Zip(g.Skip(1), (a, b) => b.frame >= a.frame).All(v => v)), "Frames sin avance dentro de un proceso");
            Need(samples.Where(s => s.ready).All(s => s.compatible && s.authorityRules && s.authority == (role != "Client")
                && s.players.Length == s.avatars && s.players.Select(p => p.id).Distinct().Count() == s.players.Length
                && s.players.Count(p => p.local) == 1 && s.run > 0 && s.epoch > 0
                && s.parts.Select(p => p.id).OrderBy(id => id).SequenceEqual(PartIds) && s.parts.All(p => p.generation > 0)
                && s.inventory.Length > 0 && s.logical.Length > 0), "Composición/autoridad/inventario inválidos");
            if (scenario == "T1")
            {
                long finalTicks = At(samples, "final").utcTicks;
                var continuous = samples.Where(s => s.utcTicks >= start.utcTicks && s.utcTicks <= finalTicks).ToArray();
                Need(continuous.All(s => !s.synthetic && !s.menu && s.recovery != "GameOver" && (s.run == 0 || s.run == start.run))
                    && samples.Select(s => s.process).Distinct().Count() == 1, "T1 continuo contiene otra partida, reinicio de campaña, menú o preparación sintética");
                var epochs = continuous.Where(s => s.run != 0 && s.epoch != 0).ToArray();
                Need(epochs.Zip(epochs.Skip(1), (a, b) => b.epoch >= a.epoch).All(v => v), "T1 retrocedió la época del mundo");
                var operations = continuous.Where(s => s.run != 0 && s.campaignEpoch != 0 && s.operation != 0).ToArray();
                Need(operations.Zip(operations.Skip(1), (a, b) => b.campaignEpoch >= a.campaignEpoch && b.operation >= a.operation).All(v => v),
                    "T1 retrocedió la llegada/operación durante una carga o recuperación");
                // Loading puede conservar RestoreReady del mundo saliente mientras publica la nueva operación.
                var ready = continuous.Where(s => s.ready && (s.phase == "Playing" || s.phase == "Final")).ToArray();
                Need(ready.All(s => (s.level == "N1" || s.level == "N2" || s.level == "N3") && s.campaignEpoch > 0
                    && s.epoch >= s.campaignEpoch && s.epoch - s.campaignEpoch <= 1)
                    && ready.Zip(ready.Skip(1), (a, b) =>
                    b.operation >= a.operation && b.campaignEpoch >= a.campaignEpoch && b.lives <= a.lives
                    && (b.level == a.level ? b.epoch >= a.epoch : b.level[1] == a.level[1] + 1
                        && b.epoch > a.epoch && b.campaignEpoch > a.campaignEpoch && b.operation > a.operation)).All(v => v),
                    "T1 niveles/épocas/operaciones/vidas no forman una campaña continua");
            }
            if (scenario == "Q2" || scenario == "Q5a" || scenario.StartsWith("Q3", StringComparison.Ordinal) || scenario == "T1")
            {
                Need(start.level == "N1" && start.permissions == 0 && start.bosses == 0 && start.weapons == 0 && start.parts.Length == 9
                    && start.lives == 3 && start.saveRevision == 0 && start.players.All(p => p.active && p.health == 100 && p.energy == 100 && p.camouflage == 0)
                    && start.parts.All(p => p.state == 0 && p.generation == 1 && p.bank == 0), "Prólogo N1 no parte de cero");
                var boss = At(samples, "boss");
                Need(boss.level == "N1" && boss.permissions == 3 && (boss.bosses & 1) == 1 && boss.baseShots > start.baseShots
                    && boss.trapChanges > start.trapChanges, "Sin disparo inicial, trampa y concesión real del jefe");
            }
            if (scenario == "Q2" || scenario == "Q5a")
            {
                var saved = At(samples, "savedN1"); Saved(saved); Need(saved.level == "N1", "Estación ajena a N1");
                if (scenario == "Q2")
                {
                    var arrival = At(samples, "arrivedN2");
                    Need(arrival.ready && arrival.level == "N2" && arrival.run == saved.run && arrival.epoch > saved.epoch
                        && arrival.saveRevision == saved.saveRevision && arrival.station == saved.station && arrival.lives == saved.lives
                        && (role == "Client" || arrival.durable == saved.durable), "Llegada N2 inventó un guardado o cambió la partida");
                    var exit = At(samples, "beforeExit");
                    Need(SameEquipment(exit, arrival), "La transición inventó/perdió inventario o permisos");
                    EnergyTransfer(exit, arrival, false, false);
                    if (role != "Client")
                    {
                        var frozen = At(samples, "q2_frozen"); var departure = At(samples, "q2_departure"); var entry = At(samples, "q2_entry");
                        Need(departure.run == exit.run && entry.run == exit.run && departure.level == "N1" && entry.level == "N2"
                            && departure.utcTicks >= exit.utcTicks && entry.utcTicks >= departure.utcTicks && entry.utcTicks <= arrival.utcTicks
                            && departure.phase == "Loading" && entry.epoch > departure.epoch && entry.operation == departure.operation,
                            "Q2 sin extremos observados del transporte energético");
                        Need(frozen.level == "N1" && frozen.run == exit.run && frozen.phase == "VictoryCountdown"
                            && frozen.utcTicks >= exit.utcTicks && frozen.utcTicks <= departure.utcTicks, "Q2 sin comienzo de la suspensión energética");
                        EnergyTransfer(exit, frozen, false, true);
                        EnergyTransfer(frozen, departure, true, true);
                        EnergyTransfer(departure, entry, true, false); // La carga no regenera ni repone el carry.
                        EnergyTransfer(entry, arrival, false, true);
                    }
                    var n2 = At(samples, "savedN2"); Saved(n2);
                    Need(n2.level == "N2" && n2.saveRevision > saved.saveRevision && n2.station != saved.station, "Llegada y guardado no son evidencias distintas");
                }
                else
                {
                    var cut = At(samples, "beforeClose");
                    Need((cut.phase == "VictoryCountdown" || cut.phase == "Loading") && cut.saveRevision == saved.saveRevision,
                        "Q5a no cerró en aviso/carga conservando el guardado N1");
                    Restored(saved, At(samples, "resumed"));
                }
            }
            if (scenario.StartsWith("Q3", StringComparison.Ordinal))
            {
                Need(start.lives == 3, "Q3 requiere ensayo aislado con tres vidas");
                if (role == start.operatorRole)
                {
                    var presses = samples.Where(s => s.label == "q3_press").ToArray();
                    Need(presses.Length == 1 && presses[0].deadline > 0 && presses[0].inputTick > 0, "Q3 sin primera pulsación por tick");
                    var p = presses[0];
                    Need(scenario == "Q3early" ? p.inputTick < p.deadline : scenario == "Q3edge" ? p.inputTick == p.deadline : p.inputTick > p.deadline, "Q3 no muestreó el tick solicitado");
                }
                var end = At(samples, "returned");
                Need(end.ready && end.lives == start.lives - 1 && end.epoch > start.epoch && end.recovery == "Playing", "Q3 no perdió exactamente una vida");
                Need(samples.Any(s => s.recoveryId > 0 && s.cause == "LevelRestart"), "Q3 sin arbitraje real de R completo");
                Need(samples.All(s => s.recovery != "GameOver"), "Ensayo Q3 no aislado: game over incidental");
                Need(samples.Where(s => s.ready).All(s => s.lives >= end.lives), "R arrastrada produjo pérdidas adicionales");
                if (role != "Client") Need(samples.Any(s => s.label == "restart_request"), "Q3 sin solicitud observada por la autoridad");
                if (role == start.operatorRole) Need(samples.Any(s => s.label == "q3_checked"), "Q3 sin observación de R arrastrada/soltada en destino");
                if (role != "Client") Q3Arbitration(scenario, samples, role == start.operatorRole ? At(samples, "q3_press") : null, role == "Offline");
            }
            if (scenario == "Q4a")
            {
                foreach (var label in steps.Skip(1))
                {
                    var s = At(samples, label);
                    bool phase = label == "closedVictory" ? s.phase == "VictoryCountdown" : label == "closedLoading" ? s.phase == "Loading"
                        : label == "closedGameOver" ? s.recovery == "GameOver" : s.recovery != "Playing" && s.recovery != "GameOver";
                    Need(phase && !s.admission && s.avatars <= 1, "Q4a sin cierre real o con avatar parcialmente admitido: " + label);
                }
            }
            if (scenario == "Q4b" || scenario == "Q6a")
            {
                var saved = At(samples, "saved"); Saved(saved); Need(saved.station % 10 == 1, "Usar estación avanzada S1");
                var end = At(samples, scenario == "Q4b" ? "restored" : "resumed"); Restored(saved, end);
                if (scenario == "Q4b")
                {
                    var joined = At(samples, "joined");
                    if (joined.provenance == "auto-script") Need(samples.Where(s => s.ready && s.utcTicks <= end.utcTicks).All(s => s.avatars == 1)
                        && joined.epoch == end.epoch && joined.run == end.run && joined.lives == end.lives, "Auto Q4b no fue entrada tardía tras la misma restauración");
                    Need(joined.ready && joined.canonical && joined.avatars == 2 && joined.anchor == end.anchor && SameEquipment(end, joined)
                        && joined.logical == end.logical && joined.players.OrderBy(p => p.id).Select((p, i) =>
                            Math.Abs(p.energy - (i == 0 ? saved.reserveHost : saved.reserveCompanion)) <= .1f && p.health == 100).All(v => v),
                        "Q4b entrada tardía sin estado/ancla/recursos restaurados");
                }
                else
                {
                    var changed = At(samples, "mutated");
                    Need(changed.inventory != saved.inventory && changed.players.Any(p => saved.players.Any(q => q.id == p.id && q.energy != p.energy))
                        && changed.world != saved.world, "Q6a no modificó partes, energía y mundo antes de cerrar");
                    if (changed.provenance == "auto-script")
                    {
                        var actor = saved.players.Single(p => p.playerRole == "Host");
                        Need(changed.run == saved.run && changed.epoch == saved.epoch && changed.saveRevision == saved.saveRevision
                            && changed.station == saved.station && !changed.pendingWrites && saved.players.Any(p => p.energy < 100)
                            && changed.players.Any(p => p.id == actor.id && p.generation == actor.generation && p.energy != actor.energy
                                && actor.charged >= 0 && p.charged > actor.charged), "Auto Q6a sin gasto del host o volvió a guardar/cambió mundo");
                    }
                }
            }
            if (scenario == "Q5b")
            {
                Saved(At(samples, "saved")); var before = At(samples, "clientSeed"); var end = At(samples, "clientMenu");
                Need(end.menu && end.runners == 0 && end.avatars == 0, "Q5b cliente no volvió limpio al menú");
                Need(before.durable.Length > 0 && end.durable == before.durable, "Q5b sustituyó o perdió el guardado local preexistente");
            }
            if (scenario == "Q6b")
            {
                var plays = steps.Where(s => s.StartsWith("play", StringComparison.Ordinal)).Select(s => At(samples, s)).ToArray();
                var menus = steps.Where(s => s.StartsWith("menu", StringComparison.Ordinal)).Select(s => At(samples, s)).ToArray();
                Need(plays.All(s => s.ready && s.compatible && s.level == "N1" && s.actorCount == 6 /* D-063: 3 microrrobots */ && s.permissions == 0 && s.weapons == 0
                    && s.bosses == 0 && !s.grenade && !s.flight && s.lives == 3 && s.parts.Length == 9 && s.parts.All(p => p.state == 0 && p.generation == 1 && p.bank == 0)
                    && s.players.All(p => p.health == 100 && p.energy == 100) && s.census.Length > 0 && s.subscriptions.Length > 0
                    && s.inventory == plays[0].inventory && s.logical == plays[0].logical && s.durable == plays[0].durable
                    && s.census == plays[0].census && s.subscriptions == plays[0].subscriptions && !s.pendingWrites && s.saveRevision == 0), "Q6b estado/censo/suscripciones no convergen en diez ciclos");
                Need(plays.Select(s => s.run).Distinct().Count() == 10, "Q6b no inició diez campañas nuevas");
                Need(menus.All(s => s.menu && s.runners == 0 && s.avatars == 0 && s.offline == 0 && s.gateways <= 1
                    && !s.pendingWrites && s.census == menus[0].census && s.subscriptions == menus[0].subscriptions), "Q6b quedan sistemas/suscripciones en menú");
            }
            if (scenario == "T1")
            {
                var grenade = At(samples, "grenadeReady"); var recovered = At(samples, "grenadeRecovered");
                Need(grenade.grenade && grenade.parts.Count(p => p.state == 2) == 2, "T1 sin reserva de dos partes para granada");
                Need(samples.Any(s => s.flight && s.utcTicks > grenade.utcTicks && s.utcTicks < recovered.utcTicks) && !recovered.grenade && !recovered.flight && grenade.parts.Where(p => p.state == 2)
                    .All(p => recovered.parts.Any(q => q.id == p.id && q.generation > p.generation && q.bank != p.bank && q.state == 1)), "T1 sin lanzamiento, recuperación y nueva recogida de ambas partes");
                var saved = At(samples, "saved"); Saved(saved); var defeated = At(samples, "defeated");
                Need(defeated.ready && defeated.lives == saved.lives - 1 && defeated.run == saved.run && defeated.epoch > saved.epoch
                    && defeated.players.All(p => p.active && p.health == 100)
                    && samples.Any(s => s.cause == "TeamDown" && s.utcTicks > saved.utcTicks && s.utcTicks <= defeated.utcTicks), "T1 sin derrota colectiva real");
                var n2 = At(samples, "N2boss"); var n3 = At(samples, "N3boss"); var final = At(samples, "final");
                Need(n2.level == "N2" && (n2.bosses & 3) == 3 && (n2.permissions & 7) == 7, "Falta jefe N2");
                Need(n3.level == "N3" && n3.bosses == 7 && n3.permissions == 15, "Falta jefe N3");
                Need(final.level == "N3" && final.phase == "Final" && final.weapons == 7 && final.parts.Length == 9
                    && final.parts.All(p => p.state == 3), "T1 sin campaña terminada y nueve partes instaladas");
            }
            if (scenario == "T1Synthetic") Need(start.synthetic && At(samples, "regression").ready
                && (start.level == "N2" || start.level == "N3") && At(samples, "regression").charged > start.charged
                && At(samples, "regression").movingBodies > start.movingBodies, "Regresión sintética sin preparación declarada o sin acción/efecto real");
            if (scenario == "T1Synthetic" && start.provenance == "auto-script")
            {
                var end = At(samples, "regression");
                Need(start.players.Count(p => p.id == start.subject) == 1 && end.subject == start.subject
                    && end.players.Count(p => p.id == start.subject) == 1 && end.operatorRole == start.operatorRole
                    && (start.operatorRole == "Offline" || start.operatorRole == "Host" || start.operatorRole == "Client")
                    && (role == "Offline") == (start.operatorRole == "Offline")
                    && end.run == start.run && end.epoch == start.epoch && end.level == start.level && end.process == start.process,
                    "Auto T1 cambió jugador actor/partida/época");
                var actor = Subject(start); var after = Subject(end);
                Need(actor.local == (role == start.operatorRole) && after.local == actor.local
                    && actor.generation > 0 && after.generation == actor.generation
                    && actor.charged >= 0 && after.charged > actor.charged,
                    "Auto T1 sin incremento de gasto del jugador actor");
            }
            if (scenario == "Camouflage")
            {
                foreach (var label in new[] { "hidden", "hiddenAgain", "hiddenFire", "chaseHidden", "near" })
                    Need(Subject(At(samples, label)).camouflage == 2 && At(samples, label).inCamouflageVolume, "Camuflaje no publicado: " + label);
                foreach (var label in new[] { "exit", "sprint", "fire" }) Need(Subject(At(samples, label)).camouflage != 2, "No rompe camuflaje: " + label);
                Need(At(samples, "fire").baseShots > At(samples, "hiddenFire").baseShots, "Disparo sin aceptación real");
                if (role != "Client")
                {
                    Need(At(samples, "chase").chasingLocal && At(samples, "chaseHidden").chasingLocal, "No se observó persecución conservada sobre el mismo jugador");
                    var chase = At(samples, "chase"); var hidden = At(samples, "chaseHidden");
                    Need(chase.pursuers.Length > 0 && samples.Where(s => s.utcTicks >= chase.utcTicks && s.utcTicks <= hidden.utcTicks && s.ready)
                        .All(s => s.pursuers.Split(';').Intersect(chase.pursuers.Split(';')).Any()), "La persecución original se interrumpió al esconderse");
                    Need(At(samples, "near").canCatchLocal, "Sin sensor de captura próxima efectivo");
                }
                Need(Subject(At(samples, "caught")).health < Subject(At(samples, "near")).health
                    && Subject(At(samples, "caught")).damageCause == "Sentinel", "Sin captura próxima efectiva del Centinela");
                Need(Subject(At(samples, "caught")).camouflage == 2, "Captura observada después de perder el camuflaje");
            }
        }
        private static void Q3Arbitration(string scenario, D058QaClosureSample[] authority, D058QaClosureSample press, bool offline)
        {
            var origin = At(authority, "q3_countdown"); var arrival = At(authority, "q3_arrival"); var end = At(authority, "returned");
            Need(origin.authority && origin.run == At(authority, "start").run && origin.phase == "VictoryCountdown" && origin.level == "N1" && origin.target == "N2"
                && origin.canRestart && origin.deadline > 0 && origin.campaignEpoch > 0, "Q3 sin deadline/política autoritativos");
            var requests = authority.Where(s => s.label == "restart_request").ToArray();
            var initial = requests.Where(s => s.campaignEpoch == origin.campaignEpoch).ToArray();
            Need(initial.Length <= 1 && requests.All(s => s.authority && s.run == origin.run && s.requestTick >= 0
                && s.requestTick == s.tick && s.subject == origin.subject), "Q3 solicitudes duplicadas/ajenas");
            var r = initial.SingleOrDefault();
            if (r != null) Need(r.level == origin.level && r.utcTicks >= origin.utcTicks
                && (r.phase == "VictoryCountdown" ? r.operation == origin.operation && r.canRestart : r.phase == "Loading"),
                "Q3 solicitud fuera del nivel/operación/política originales");
            bool before = r != null && r.phase == "VictoryCountdown" && r.requestTick <= origin.deadline;
            if (press != null)
                Need(press.deadline == origin.deadline && (r == null || r.requestTick >= press.inputTick)
                    && (r == null || r.subject == press.subject), "Q3 solicitud anterior/ajena a la pulsación programada");
            // Offline consume la entrada en el mismo paso, antes del arbitraje: sin latencia de red, una R hasta el deadline conserva N1.
            if (offline && press != null && press.inputTick <= origin.deadline)
                Need(before && r.requestTick == press.inputTick, "Q3 Offline: la entrada hasta el deadline debe solicitarse en su mismo tick y conservar N1");
            Need(scenario != "Q3early" || (before && r.requestTick < origin.deadline), "Q3 no alcanzó el lado anterior en la autoridad");
            Need(scenario != "Q3late" || !before, "Q3 late fue recibido antes del deadline");
            string target = before ? "N1" : "N2";
            var decisions = authority.Where(s => s.label == "q3_decision").ToArray();
            Need(decisions.Length == (before ? 1 : 2), "Q3 decisiones de carga ausentes/duplicadas");
            var d = decisions[0];
            Need(d.authority && d.run == origin.run && d.phase == "Loading" && !d.canRestart && d.target == target
                && d.level == origin.level && d.campaignEpoch == origin.campaignEpoch && d.operation == origin.operation + 1 && d.decisionTick == d.tick
                && d.utcTicks >= origin.utcTicks && arrival.utcTicks >= d.utcTicks && arrival.level == target && arrival.run == origin.run
                && arrival.campaignEpoch == origin.campaignEpoch + 1 && arrival.epoch > origin.epoch
                && arrival.operation == d.operation && arrival.ready && arrival.authority && arrival.phase == "Playing",
                "Q3 destino/operación de la primera carga no coincide con el arbitraje");
            if (before)
                Need(requests.Length == 1 && d.requestTick == r.requestTick && d.decisionTick >= r.requestTick && d.utcTicks >= r.utcTicks,
                    "Q3 carga no procede de la solicitud ganadora (persistencia puede demorarla)");
            else
            {
                Need(d.decisionTick == origin.deadline && d.requestTick == -1 && (r == null || (r.phase == "Loading"
                    && r.requestTick >= origin.deadline && r.utcTicks >= d.utcTicks)), "Q3 avance fuera del deadline o ignoró una solicitud ganadora");
                var fresh = requests.Where(s => s.campaignEpoch == arrival.campaignEpoch).ToArray(); var last = decisions[1];
                Need(fresh.Length == 1 && requests.Length == initial.Length + 1 && fresh[0].subject == origin.subject
                    && fresh[0].phase == "Playing" && fresh[0].level == target && fresh[0].utcTicks >= arrival.utcTicks
                    && last.authority && last.run == origin.run && last.target == target && last.phase == "Loading" && !last.canRestart
                    && last.operation == d.operation + 1 && last.campaignEpoch == arrival.campaignEpoch
                    && last.requestTick == fresh[0].requestTick && last.decisionTick == last.tick && last.tick >= fresh[0].tick
                    && last.utcTicks >= fresh[0].utcTicks, "Q3 nueva R reinició otro destino o carece de arbitraje");
            }
            Need(end.run == origin.run && end.level == target && end.phase == "Playing" && end.epoch >= arrival.epoch && end.operation == decisions.Last().operation
                && end.campaignEpoch == decisions.Last().campaignEpoch + 1, "Q3 terminó en un destino/época incorrectos");
        }
        public static void ValidateQ3Pair(string scenario, D058QaClosureSample[] host, D058QaClosureSample[] client)
        {
            var actor = host[0].operatorRole == "Host" ? host : client;
            Q3Arbitration(scenario, host, At(actor, "q3_press"), false);
        }
        public static void ValidateFps(string scenario, D058QaClosureSample[] samples)
        {
            Need(scenario == "FPSb" || scenario == "FPSc", "Escenario FPS inválido");
            var first = At(samples, "window"); var end = At(samples, "windowEnd");
            Need(end.utcTicks - first.utcTicks >= 600000000L, "Ventana FPS menor de 60 s");
            var window = samples.Where(s => s.utcTicks >= first.utcTicks && s.utcTicks <= end.utcTicks).ToArray();
            Need(window.Length >= 100 && window.All(s => s.focused && s.ready && s.scene == first.scene && s.run == first.run && s.epoch == first.epoch
                && s.lives == first.lives && s.recovery == "Playing" && s.avatars == first.avatars && s.players.All(p => p.active && p.health > 0)), "Ventana FPS perdió foco/composición/escena o mezcló derrota/restauración");
        }
        public static void ValidateLoad(string scenario, D058QaClosureSample[] samples)
        {
            var first = At(samples, "window"); var end = At(samples, "windowEnd");
            var window = samples.Where(s => s.utcTicks >= first.utcTicks && s.utcTicks <= end.utcTicks).ToArray();
            for (int bin = 0; bin < 6; ++bin)
            {
                long a = first.utcTicks + bin * 100000000L, b = a + 100000000L;
                var rows = window.Where(s => s.utcTicks >= a && s.utcTicks <= b).ToArray();
                Need(rows.Length >= 2 && rows.Last().movingBodies > rows[0].movingBodies, "FPS sin carga física efectiva en tramo " + bin);
                if (scenario == "FPSb") Need(rows.Last().charged > rows[0].charged, "FPS b sin acciones aceptadas con gasto en tramo " + bin);
            }
            if (scenario == "FPSc") Need(end.bodyRecoveries > first.bodyRecoveries && end.retryCheckpoints > first.retryCheckpoints
                && window.Any(s => s.players.Any(p => p.checkpointSeconds > 0 && p.retrySeconds >= p.checkpointSeconds && p.retrySeconds < p.restartSeconds)),
                "FPS c sin expulsión/recuperación de cuerpos y R corto observado");
        }
        private static bool Near(double a, double b) { return Finite(a) && Finite(b) && Math.Abs(a - b) <= .02; }
        private static bool BeamVector(D058QaBeam a, D058QaBeam b)
        { return Near(a.ox, b.ox) && Near(a.oy, b.oy) && Near(a.oz, b.oz) && Near(a.dx, b.dx) && Near(a.dy, b.dy) && Near(a.dz, b.dz); }
        public static void ValidateBeam(D058QaClosureSample[] samples)
        {
            var start = At(samples, "start"); var end = At(samples, "end");
            Need(start.provenance == "auto-script", "QBeam requiere Auto declarado");
            var rows = samples.Where(s => s.utcTicks >= start.utcTicks && s.utcTicks <= end.utcTicks).ToArray();
            Need(rows.All(s => s.ready && s.synthetic && s.level == "N1" && s.run == start.run && s.epoch == start.epoch
                && s.lives == start.lives && s.players.Any(p => p.id == start.subject && p.active && p.generation == Subject(start).generation)
                && s.subject == start.subject && s.beam != null && s.beam.Length == 1), "QBeam perdió composición, actor o época");
            Need(rows.All(s => s.beam[0].boss == 1002 && s.beam[0].rules == s.authority && s.beam[0].available
                && s.beam[0].maximum == 3 && s.beam[0].charges >= 0 && s.beam[0].charges <= 3
                && Near(s.beam[0].damage, 15) && Near(s.beam[0].warning, 1.2) && Near(s.beam[0].interval, 1)
                && Near(s.beam[0].cooldown, 3.5) && Finite(s.beam[0].invulnerableUntil)), "QBeam sin reglas/replica/balance D-060");
            Need(rows.Zip(rows.Skip(1), (a, b) => Subject(b).health <= Subject(a).health && b.beam[0].charges <= a.beam[0].charges
                && b.beam[0].healthRevision >= a.beam[0].healthRevision && b.beam[0].shieldRevision >= a.beam[0].shieldRevision).All(v => v),
                "QBeam restauró salud/cargas o retrocedió revisiones");
            var ids = rows.Where(s => s.beam[0].phase == "Warning").Select(s => s.beam[0].discharge).Distinct().ToArray();
            Need(ids.Length == 2 && ids[0] > 0 && ids[1] == ids[0] + 1, "QBeam requiere dos avisos/ráfagas completos");
            D058QaClosureSample last = null;
            for (int burst = 0; burst < 2; ++burst)
            {
                var warning = rows.Where(s => s.beam[0].discharge == ids[burst] && s.beam[0].phase == "Warning").ToArray();
                var first = warning[0]; var b = first.beam[0];
                Need(warning.Length >= 2 && warning.Last().tick > first.tick && b.state == "Chase"
                    && (!first.authority || (!b.safe && b.visible && b.targeted && !b.grace && b.distance <= 10.02)) && b.distance > 0
                    && Near(b.dx * b.dx + b.dy * b.dy + b.dz * b.dz, 1), "QBeam aviso sin persecución/LOS/rango exterior");
                Need(warning.All(s => BeamVector(b, s.beam[0]) && s.beam[0].active == (burst == 1))
                    && b.end > b.start && Near((b.end - b.start) * first.delta, b.warning),
                    "QBeam dirección/aviso no fijo o demasiado corto");
                Need(b.active == (burst == 1) && b.charges == 3, "QBeam primera ráfaga sin Q y segunda con Q/cargas 3");
                // Solo en la autoridad: el cliente puede recibir el pulso un tick antes que la salud replicada (QBeam-07).
                Need(!first.authority || Near(Subject(first).health, last == null ? Subject(start).health : Subject(last).health), "QBeam salud restaurada/captura incidental entre ráfagas");
                var previous = warning.Last();
                for (ulong pulse = b.pulse + 1; pulse <= b.pulse + 2; ++pulse)
                {
                    var hits = rows.Where(s => s.beam[0].discharge == b.discharge && s.beam[0].pulse == pulse).ToArray();
                    Need(hits.Length > 0, "QBeam pulso ausente: " + pulse);
                    var hit = hits[0]; var h = hit.beam[0]; var old = previous.beam[0];
                    Need(h.phase == (pulse == b.pulse + 1 ? "Firing" : "Cooldown") && h.pulseTick > b.start
                        && h.pulseTick <= (ulong)hit.tick && BeamVector(b, h) && (!hit.authority || !h.safe) && h.active == (burst == 1),
                        "QBeam pulso/fase/dirección inválidos");
                    var fixedRows = rows.Where(s => s.utcTicks >= first.utcTicks && s.utcTicks <= hit.utcTicks).ToArray();
                    Need(fixedRows.All(s => BeamVector(b, s.beam[0])), "QBeam cambió dirección durante la descarga");
                    Need(!first.authority || fixedRows.All(s => Near(b.bx, s.beam[0].bx) && Near(b.by, s.beam[0].by) && Near(b.bz, s.beam[0].bz)), "QBeam jefe se movió durante aviso/descarga");
                    if (pulse == b.pulse + 1) Need(Near((h.pulseTick - b.start) * hit.delta, b.warning), "QBeam no respetó el aviso de 1,2 s");
                    else Need(Near((h.pulseTick - old.pulseTick) * hit.delta, b.interval), "QBeam intervalo de pulsos distinto de 1 s");
                    // El cliente observa saltos de réplica; la admisión exacta solo se decide en la autoridad.
                    if (hit.authority)
                    {
                        double impactTime = h.pulseTick * (double)hit.delta;
                        bool admitted = !h.grace && impactTime + .000001 >= old.invulnerableUntil;
                        Need(pulse != b.pulse + 1 || admitted, "QBeam primer pulso aún bajo gracia/invulnerabilidad");
                        float loss = Subject(previous).health - Subject(hit).health;
                        Need(Near(loss, burst == 0 && admitted ? 15 : 0)
                            && h.charges == old.charges - (burst == 1 && admitted ? 1 : 0),
                            "QBeam salud/cargas no corresponden al pulso y la invulnerabilidad");
                        Need(!admitted || (h.cause == "Beam" && h.healthRevision > old.healthRevision && h.invulnerableUntil > impactTime), "QBeam sin impacto de salud real");
                        Need(burst == 0 || (h.active && (!admitted || h.shieldRevision > old.shieldRevision)), "QBeam bloqueo sin escudo activo/revisión");
                    }
                    previous = hit;
                }
                if (burst == 0) Need(Subject(previous).health < Subject(first).health, "QBeam sin daño real");
                else Need(Near(Subject(previous).health, Subject(first).health) && previous.beam[0].charges < 3, "QBeam sin bloqueo real");
                last = previous;
            }
            var safe = At(samples, "beam-safe-start"); var safeEnd = At(samples, "beam-safe-end");
            var safeRows = rows.Where(s => s.utcTicks >= safe.utcTicks && s.utcTicks <= safeEnd.utcTicks).ToArray();
            Need(safeEnd.utcTicks < rows.First(s => s.beam[0].phase == "Warning").utcTicks
                && safe.beam[0].discharge == 0 && safe.beam[0].pulse == 0, "QBeam zona segura debe probarse antes de las ráfagas");
            Need(safeRows.Length >= 10 && safeEnd.simulationTime - safe.simulationTime >= safe.beam[0].cooldown + safe.beam[0].warning
                && safeRows.All(s => s.beam[0].safe && s.beam[0].phase != "Warning" && s.beam[0].phase != "Firing"
                    && s.beam[0].discharge == safe.beam[0].discharge && s.beam[0].pulse == safe.beam[0].pulse
                    && s.beam[0].charges == safe.beam[0].charges && s.beam[0].shieldRevision == safe.beam[0].shieldRevision
                    && s.beam[0].healthRevision == safe.beam[0].healthRevision && s.beam[0].cause == "None"
                    && Near(Subject(s).health, Subject(start).health)), "QBeam zona segura sin ventana suficiente, con captura o inició otro aviso");
            if (safe.authority)
            {
                Need(safeRows.All(s => s.beam[0].targeted && s.beam[0].distance <= 10.02
                    && s.beam[0].distance >= 1.5 && s.beam[0].state == "Chase" && !s.beam[0].grace),
                    "QBeam zona segura no era objetivo elegible con rango/persecución");
                // El jefe sigue en Chase y se mueve: una fila sin LOS solo se admite si el arnés la
                // corrige en el mismo tick (beam-standoff visible). Nunca se relaja aviso, daño ni gasto.
                Need(safeRows.Where(s => !s.beam[0].visible).All(s => rows.Any(c => c.tick == s.tick
                    && c.utcTicks >= s.utcTicks && c.label == "beam-standoff" && c.beam[0].visible)),
                    "QBeam zona segura perdió LOS sin recolocación en el mismo tick");
                Need(safeRows.Count(s => s.beam[0].visible) * 2 > safeRows.Length, "QBeam zona segura con LOS en minoría de filas");
                // Con el rayo listo (Idle), un tramo visible continuo de un aviso completo habría bastado
                // fuera de la zona para avisar y disparar.
                double best = 0; D058QaClosureSample from = null;
                foreach (var s in safeRows)
                    if (s.beam[0].visible && s.beam[0].phase == "Idle") { if (from == null) from = s; best = Math.Max(best, s.simulationTime - from.simulationTime); }
                    else from = null;
                Need(best + 1e-6 >= safe.beam[0].warning, "QBeam zona segura sin tramo visible continuo de un aviso completo");
            }
            if (start.authority) Need(samples.Count(s => s.label == "auto-beam-first") == 1 && samples.Count(s => s.label == "auto-beam-second") == 1
                && samples.Count(s => s.label == "auto-beam-safe") == 1, "QBeam sin preparación autoritativa única");
            if (start.role == start.operatorRole) Need(samples.Count(s => s.label == "auto-beam-shield") == 1, "QBeam Q no inyectada por input");
        }
        public static void ValidateBeamPair(D058QaClosureSample[] host, D058QaClosureSample[] client)
        {
            var h = host.Where(s => s.beam.Length == 1 && s.beam[0].discharge > 0).ToArray();
            foreach (var c in client.Where(s => s.beam.Length == 1 && (s.beam[0].phase == "Warning" || s.beam[0].pulse > 0))
                .GroupBy(s => s.beam[0].discharge + "/" + s.beam[0].phase + "/" + s.beam[0].pulse).Select(g => g.Last()))
                Need(h.Any(s => s.subject == c.subject && s.run == c.run && s.epoch == c.epoch && s.beam[0].phase == c.beam[0].phase
                    && s.beam[0].discharge == c.beam[0].discharge && s.beam[0].pulse == c.beam[0].pulse && s.beam[0].start == c.beam[0].start
                    && s.beam[0].end == c.beam[0].end && s.beam[0].pulseTick == c.beam[0].pulseTick && BeamVector(s.beam[0], c.beam[0])
                    && s.beam[0].charges == c.beam[0].charges && s.beam[0].active == c.beam[0].active
                    && s.beam[0].healthRevision == c.beam[0].healthRevision && s.beam[0].shieldRevision == c.beam[0].shieldRevision
                    && Near(Subject(s).health, Subject(c).health)), "QBeam cliente sin fase/pulsos/cargas de la autoridad");
        }
        public static void ValidatePair(D058QaClosureSample[] host, D058QaClosureSample[] client, string[] labels)
        {
            foreach (var label in labels)
            {
                var h = At(host, label); var c = At(client, label);
                Need(h.key != c.key && h.room == c.room && h.ready && c.ready && h.run == c.run && h.epoch == c.epoch
                    && h.role == "Host" && c.role == "Client" && h.contract == Version && c.contract == Version && h.scenario == c.scenario
                    && h.authority && !c.authority && h.authorityRules && c.authorityRules && h.compatible && c.compatible
                    && h.lives == c.lives && h.saveRevision == c.saveRevision && h.station == c.station
                    && SameEquipment(h, c) && h.logical == c.logical, "Réplica divergente: " + label);
                Need(h.players.Select(p => p.id).SequenceEqual(c.players.Select(p => p.id)) && Local(h).id != Local(c).id,
                    "Peers con pareja/input incoherentes: " + label);
                if (h.scenario == "T1Synthetic" && (h.provenance == "auto-script" || c.provenance == "auto-script"))
                    Need(h.provenance == c.provenance && h.operatorRole == c.operatorRole && h.subject == c.subject
                        && h.subject == Local(h.operatorRole == "Host" ? h : c).id,
                        "Auto T1 observa distintos jugadores actores entre peers");
                Need(h.players.Zip(c.players, (a, b) => a.generation == b.generation && Math.Abs(a.energy - b.energy) <= .1f
                    && Math.Abs(a.health - b.health) <= .1f && a.camouflage == b.camouflage).All(v => v), "Recursos/camuflaje de réplica divergentes: " + label);
            }
        }
        public static int CapsulesNeeded(int actions, float cost, float initial, float capsule)
        {
            if (actions < 0 || float.IsNaN(cost) || float.IsInfinity(cost) || float.IsNaN(initial) || float.IsInfinity(initial)
                || float.IsNaN(capsule) || float.IsInfinity(capsule) || cost <= 0 || initial < 0 || capsule <= 0) throw new ArgumentException("Presupuesto QA inválido");
            return checked((int)Math.Ceiling(Math.Max(0, actions * (double)cost - initial) / capsule));
        }
    }
}
