using System;
using Fracture.Contracts;
using Fracture.QA;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>Datos congelados de fix9d a fix9g, sin dependencias de QA_Salida ni del Editor.
    /// Offline: poses 1708..1792 (1793 aborta antes de Capture); cliente: 2930..3044.
    /// Fuentes: fix9d-T1-cont-r1/equiv_n1_Offline.csv y fix9d-T1-cont-cli-r1/equiv_n1_Cliente.csv.
    /// SHA-256: CDB5ECC4E84764C9A4340E6FA74341B9960EDDE56C63CA5F86135E0B43C43F81 (Offline);
    /// EEFF0B8D532FA75DBD81E029F4A06B7D41AD67C8F95711D101A009301FD08EE9 (cliente).
    /// Columnas: S1 x,z y rotación y,w; altura Offline 0,083333969 / cliente 0,0830078125.
    /// El replay conserva al operador quieto y consume la pose del tick anterior, como BeforeStep.
    /// No simula contactos: LOS y barrido completos se comprueban en EquivalenceRouteSceneTests.</summary>
    public sealed class EquivalenceImpactReplayTests
    {
        private static readonly Vector3 Box = new Vector3(-.25000003f, .5f, 24);
        private static readonly Vector3 OfflineFeet = new Vector3(-.28669444f, .049999893f, 22.898851f);
        private static readonly Vector3 ClientFeet = new Vector3(-.2890625f, .079999924f, 22.8984375f);

        [TestCase(.019999992102384567f, 0f), TestCase(1f / 64, 0f), TestCase(1f / 64, 1f / 64)]
        public void C3FollowupRequiresImmediateContactWithMomentumAlsoAfterSpeedLoss(float dt, float lead)
        {
            Vector3 a = new Vector3(0, .533333969f, 47), b = a + Vector3.up;
            Vector3 velocity = Vector3.forward * 8, patrol = Vector3.right * 2.5f;
            Assert.That(EquivalenceShotGeometry.PredictImmediateContact(new Vector3(0, .5f, 44.5f),
                Quaternion.identity, Vector3.one * .5f, velocity, Vector3.zero, a, b, .45f,
                patrol, lead, dt, out _, out _, out _), Is.False,
                "Un vuelo largo sobre suelo no es un contacto inmediato.");
            Assert.That(EquivalenceShotGeometry.PredictImmediateContact(new Vector3(0, .5f, 46),
                Quaternion.identity, Vector3.one * .5f, velocity, Vector3.zero, a, b, .45f,
                patrol, lead, dt, out var normal, out var end, out float speed), Is.True);
            Assert.That(speed * 10, Is.GreaterThanOrEqualTo(40));
            Assert.That(normal.z, Is.GreaterThan(.9f));
            Assert.That(end.z - 46, Is.LessThanOrEqualTo(8 * dt * 2));
            Vector3 side = Vector3.right * .88f;
            bool grazes = EquivalenceShotGeometry.PredictImmediateContact(new Vector3(0, .5f, 46),
                Quaternion.identity, Vector3.one * .5f, velocity, Vector3.zero, a + side, b + side, .45f,
                patrol, lead, dt, out _, out _, out float grazingSpeed);
            Assert.That(grazes && grazingSpeed * 10 >= 40, Is.False,
                "Rechazar el costado aunque el impulso total sea 80 kg·m/s.");
        }

        // Fuentes adicionales, SHA-256 para reconstruir las fixtures sin depender de QA_Salida:
        // fix9g-T1-cont-r1/Offline: 6152E0495C970F19ED049E968127953583E2E7044438768BF14E14287C73198F
        // fix9g-T1-cont-r1/Host: 810C35FE57F2300D241FD0AD1EC68A28ABFF2C0D0EA110FA413D0B73BD663556
        // fix9g-T1-cont-cli-r1/Cliente: 1EED1D7A13D5118A446983569125618D54F58E8A24FA2D82548EC3D318C8550D
        // fix9g-T1-cont-cli-r1/Host: 5C7678B809A0A7B87AA24C4A9DEF79E44D80F70D4352D78A434859DC48324E0F
        // fix9f-T1-cont-r1/Offline: 623BA5A5AE02CFA492D063FA33A6751E9EA87CB4E85F30613094976588B48A3F
        // fix9g-T1-cont-r1: poses inmediatamente ANTES del segundo empuje observado.
        // Offline 3561 -> Push 3562 (falla); Host 5623 -> Push 5624 (Impact 5625).
        // fix9f Offline 3574 -> Push 3575 (Impact 3576). No hay trayectorias inventadas
        // después del tiro rechazado: la continuación contrafactual se prueba con PhysX en escena.
        [TestCase(0, false, 3531, 3562)]
        [TestCase(1, true, 5584, 5623)]
        [TestCase(2, true, 3535, 3575)]
        public void FrozenC3FollowupRequiresActualNormalMomentumAfterCooldown(int fixture, bool ready,
            int preparationTick, int decisionTick)
        {
            float dt = fixture == 1 ? 1f / 64 : .019999992102384567f;
            Vector3 p, v, s; Quaternion q;
            if (fixture == 0)
            {
                p = new Vector3(.5685643554f, .8341691494f, 46.120990753f);
                v = new Vector3(1.271304965f, .1186185479f, .0471376181f);
                q = new Quaternion(.4505794048f, -.0582127646f, -.2550715804f, .8535385728f);
                s = new Vector3(-.1892715544f, .083333969f, 47);
            }
            else if (fixture == 1)
            {
                p = new Vector3(.4433987439f, .835793078f, 46.091983795f);
                v = new Vector3(.8950520754f, .0996491387f, .6277313828f);
                q = new Quaternion(.5267589092f, -.3113588989f, -.0916316807f, .7856108546f);
                s = new Vector3(-.1669922918f, .083333969f, 47);
            }
            else
            {
                p = new Vector3(.796431005f, .8376386166f, 45.964138031f);
                v = new Vector3(1.434276342f, -.306655854f, -.077123031f);
                q = new Quaternion(.5276028514f, -.4646545351f, -.1781444997f, .6884736419f);
                s = new Vector3(.3392598629f, .083333969f, 47);
            }
            Vector3 feet = new Vector3(0, .05f, 40.9637756f);
            Vector3 aim = p - feet; aim.y = 0;
            Vector3 pushed = Vector3.ClampMagnitude(v + aim.normalized * 8, 12);
            Assert.That(EquivalenceShotGeometry.PredictContact(p, q, Vector3.one * .5f, pushed,
                Vector3.zero, s + Vector3.up * .45f, s + Vector3.up * 1.45f, .45f,
                Vector3.right * 2.5f, 0, .25f, dt * .25f, out var normal, out _), Is.True);
            float speed = Vector3.Dot(pushed, normal);
            Assert.That(speed * 10 >= 40, Is.EqualTo(ready));
            Assert.That(speed, fixture == 0 ? Is.InRange(1.4f, 1.7f) : Is.GreaterThan(5.5f));
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ConfigureContinuousPush(.6f);
            source.ResumeAt(22.3 - dt * .5);
            source.Sample(new SimulationStep((ulong)(preparationTick - 1), dt, (preparationTick - 1) * (double)dt));
            int shots = 0;
            for (int tick = preparationTick; tick <= decisionTick; ++tick)
            {
                var step = new SimulationStep((ulong)tick, dt, tick * (double)dt);
                source.ObserveC3Followup(step, tick == decisionTick && ready);
                if (source.Sample(step).AbilityPressed) ++shots;
            }
            Assert.That(shots, Is.EqualTo(ready ? 2 : 1));
            Assert.That(source.C3FollowupPending, Is.EqualTo(!ready));
            if (ready) return;
            var stale = new SimulationStep((ulong)(decisionTick + 1), dt, (decisionTick + 1) * (double)dt);
            Assert.That(source.Sample(stale).AbilityPressed, Is.False, "Una observación anterior nunca concede otro tiro.");
            var timeout = new SimulationStep((ulong)(preparationTick + 76), dt, (preparationTick + 76) * (double)dt);
            source.Sample(timeout);
            Assert.That(source.Failure, Is.EqualTo("impacto_no_disponible:C3"));
        }

        [TestCase(false), TestCase(true)]
        public void FrozenClientC2WindowStillSubmitsAndHeldButtonSurvivesRecordedInputGap(bool fix9g)
        {
            // fix9e: ready 3011, fire enviado 3031, consumido 3032.
            // fix9g: ready 3012, fire enviado 3032; el host no consume 3033..3043.
            int readyTick = fix9g ? 3012 : 3011, fireTick = readyTick + 20;
            const float dt = 1f / 64;
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ResumeAt(12);
            source.ObserveArrival(new SimulationStep((ulong)(readyTick - 2), dt, (readyTick - 2) * dt), true);
            var previousStep = new SimulationStep((ulong)(readyTick - 1), dt, (readyTick - 1) * dt);
            source.ObserveArrival(previousStep, true);
            source.ObserveSentinelWindow(previousStep, false); source.Sample(previousStep);
            Vector3 s = fix9g ? new Vector3(-.8966838121f, .0830078125f, 26.731903076f)
                : new Vector3(-.8952169418f, .0830078125f, 26.739927292f);
            Vector3 velocity = new Vector3(-.7623125911f, 0, -3.7227516174f);
            var aim = new Vector3(-.6875f, .5f, 23.498620987f);
            var check = EquivalenceContinuousRoute.CheckIntercept(s, velocity, SentinelState.Chase,
                Box, ClientFeet, 8, .95f, .3f, .25f, aim, .3f);
            Assert.That(check.Reason, Is.EqualTo("ready"));
            Assert.That(check.Lateral, Is.EqualTo(fix9g ? .5323186f : .5292662f).Within(.00002f));
            int edges = 0, bareReceived = 0, heldReceived = 0, consumedTick = -1;
            bool priorBare = false, priorHeld = false;
            ulong sequence = 0;
            for (int tick = readyTick; tick <= fireTick + 20; ++tick)
            {
                var step = new SimulationStep((ulong)tick, dt, tick * (double)dt);
                if (tick == readyTick) Assert.That(source.ObserveSentinelWindow(step, true), Is.EqualTo("ready"));
                else Assert.That(source.ObserveSentinelWindow(step, tick < readyTick + 6), Is.Null,
                    "La ventana se cierra en lateral a los seis ticks; no cancela el tiro ya programado.");
                var frame = source.Sample(step);
                Assert.That(source.PreparationShot, Is.False, "La preparación de C3 no puede afectar al tiro de C2.");
                Assert.That(source.ShotDelay, Is.EqualTo(.3));
                if (frame.AbilityPressed)
                { ++edges; Assert.That(tick, Is.EqualTo(fireTick)); sequence = frame.AbilitySequence; }
                if (tick >= fireTick) Assert.That(frame.AbilitySequence, Is.EqualTo(sequence));
                int hostTick = tick + 1;
                if (fix9g && hostTick >= 3033 && hostTick <= 3043) continue;
                if (frame.AbilityPressed && !priorBare) ++bareReceived;
                if (source.AbilityHeld && !priorHeld) { ++heldReceived; consumedTick = hostTick; }
                priorBare = frame.AbilityPressed; priorHeld = source.AbilityHeld;
            }
            Assert.That(edges, Is.EqualTo(1));
            Assert.That(bareReceived, Is.EqualTo(fix9g ? 0 : 1), "Reproducir la pérdida del pulso, no atribuirla al filtro lateral.");
            Assert.That(heldReceived, Is.EqualTo(1));
            Assert.That(consumedTick, Is.EqualTo(fix9g ? 3044 : 3032));
            Assert.That(source.AbilityHeld, Is.False, "La pulsación tiene final acotado.");
            source.Fail("derribado_en_ruta:C2_impacto");
            Assert.That(source.AbilityHeld, Is.False);
        }

        [Test]
        public void C3ReadyBeforeCooldownCannotAuthorizeALaterTickWithoutObservation()
        {
            const float dt = .02f;
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ConfigureContinuousPush(.6f); source.ResumeAt(22.29);
            source.Sample(new SimulationStep(0, dt, 0));
            Assert.That(source.Sample(new SimulationStep(1, dt, .02)).AbilityPressed, Is.True);
            for (ulong tick = 2; tick <= 31; ++tick)
            {
                var step = new SimulationStep(tick, dt, tick * .02);
                source.ObserveC3Followup(step, true);
                Assert.That(source.Sample(step).AbilityPressed, Is.False);
            }
            Assert.That(source.Sample(new SimulationStep(32, dt, .64)).AbilityPressed, Is.False,
                "La observación de 31 era válida pero todavía no había recarga; no se puede reutilizar.");
            var current = new SimulationStep(33, dt, .66);
            source.ObserveC3Followup(current, true);
            Assert.That(source.Sample(current).AbilityPressed, Is.True);
            Assert.That(source.PreparationShot, Is.False);
        }

        [Test]
        public void FrozenClientC2LateDeliveryStillHasAContactWithNeutralizingMomentum()
        {
            // Host fix9g, pose S1 de 3043 antes del primer input recuperado en 3044.
            Vector3 s = new Vector3(-1.2702385187f, .083333969f, 24.603069305f);
            Vector3 velocity = new Quaternion(0, .999980092f, 0, .0063120411f) * Vector3.forward * 3.8f;
            Vector3 direction = new Vector3(-.6875f, 0, 23.498620987f) - new Vector3(ClientFeet.x, 0, ClientFeet.z);
            Vector3 pushed = direction.normalized * 8;
            Assert.That(EquivalenceShotGeometry.PredictContact(Box, Quaternion.identity, Vector3.one * .5f,
                pushed, Vector3.zero, s + Vector3.up * .45f, s + Vector3.up * 1.45f, .45f,
                velocity, 0, .25f, 1f / 256, out var normal, out var end), Is.True);
            Assert.That(Vector3.Dot(pushed - velocity, normal), Is.GreaterThan(0));
            Assert.That(10 * Vector3.Dot(pushed, normal), Is.GreaterThanOrEqualTo(40));
            Assert.That((end - Box).magnitude / 8, Is.LessThan((3062 - 3044) / 64f));
        }

        [TestCase(false), TestCase(true)]
        public void Fix9dCenterShotNeverOpensAndReportsLateralBeforeDistance(bool client)
        {
            var trace = client ? ClientTrace : OfflineTrace;
            Vector3 feet = client ? ClientFeet : OfflineFeet;
            int lateral = 0, ready = 0;
            for (int i = 1; i < trace.GetLength(0); ++i)
            {
                Vector3 p = Position(trace, i, client), v = Velocity(trace, i, client);
                var check = EquivalenceContinuousRoute.CheckIntercept(p, v, SentinelState.Chase,
                    Box, feet, 8, .95f, .3f, .25f, Box, .3f);
                if (check.Reason == "ready") ++ready;
                if (check.Reason != "lateral") continue;
                ++lateral;
                Assert.That(check.Lateral, Is.GreaterThan(check.Allowed));
                Assert.That(check.Distance, Is.GreaterThanOrEqualTo(3));
                Assert.That(check.Flight, Is.InRange(0, .25f));
            }
            Assert.That(ready, Is.Zero, "La prueba ideal de x=0 no reproducía el CSV.");
            Assert.That(lateral, Is.GreaterThan(10));
            var at1762 = EquivalenceContinuousRoute.CheckIntercept(Position(OfflineTrace, 1762 - 1708, false),
                Velocity(OfflineTrace, 1762 - 1708, false), SentinelState.Chase, Box, OfflineFeet,
                8, .95f, .3f, .25f, Box, .3f);
            Assert.That(at1762.Reason, Is.EqualTo("lateral"));
            Assert.That(at1762.Lateral, Is.InRange(.96f, .98f));
            Assert.That(at1762.Allowed, Is.EqualTo(.65f).Within(.00001f));
        }

        [TestCase(false), TestCase(true)]
        public void ReplayReleasesAndSubmitsExactlyOnceBeforeRecordedAbort(bool client)
        {
            var trace = client ? ClientTrace : OfflineTrace;
            Vector3 feet = client ? ClientFeet : OfflineFeet;
            float dt = client ? 1f / 64 : .019999992102384567f;
            int firstTick = client ? 2930 : 1708, abortTick = client ? 3045 : 1793;
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ResumeAt(12);
            source.ObserveArrival(new SimulationStep(0, dt, 0), true);
            source.ObserveArrival(new SimulationStep(1, dt, dt), true);
            source.ObserveSentinelWindow(new SimulationStep(1, dt, dt), false);
            source.Sample(new SimulationStep(1, dt, dt));
            int released = -1, submitted = -1, shots = 0;
            Vector3 aim = EquivalenceContinuousRoute.AimPoint("C2_impacto", new Bounds(Box, Vector3.one));
            for (int i = 2; i < trace.GetLength(0); ++i)
            {
                int tick = firstTick + i;
                var step = new SimulationStep((ulong)tick, dt, i * (double)dt);
                // World observa antes de consumir la entrada; CSV captura después del paso.
                Vector3 p = Position(trace, i - 1, client), v = Velocity(trace, i - 1, client);
                if (submitted < 0)
                    Assert.That(EquivalenceContinuousRoute.ImpactUnavailable(p, v, SentinelState.Chase,
                        feet, 1.2f, (float)source.ShotDelay, dt), Is.False, "Aborto antes del flanco: " + tick);
                bool ready = ContinuousImpactReadyEquivalent(p, v, feet, aim, (float)source.ShotDelay);
                if (source.ObserveSentinelWindow(step, ready) == "ready") released = tick;
                if (!source.Sample(step).AbilityPressed) continue;
                ++shots; submitted = tick;
                // Los 3 m guardan la apertura de ventana; después del lead la distancia es menor.
                // Verificar contacto caja/cápsula, en vez de intentar abrir otra ventana al disparar.
                AssertContactBeforeCatch(p, v, feet, aim, dt);
                Assert.That(source.Failure, Is.Null);
            }
            Assert.That(released, Is.GreaterThan(firstTick));
            Assert.That(shots, Is.EqualTo(1));
            Assert.That(submitted - released, Is.InRange((int)Math.Floor(.3 / dt), (int)Math.Ceiling(.3 / dt) + 1));
            Assert.That(submitted, Is.LessThan(abortTick));
            Assert.That(released, Is.EqualTo(client ? 3013 : 1768));
            Assert.That(submitted, Is.EqualTo(client ? 3033 : 1784));
            Console.WriteLine("fix9d " + (client ? "Cliente" : "Offline") + ": ready=" + released
                + "; fire=" + submitted + "; abort registrado=" + abortTick);
        }

        [Test]
        public void AimHitsInsideSouthFaceAndC3KeepsCenterAim()
        {
            var bounds = new Bounds(Box, Vector3.one);
            var aim = EquivalenceContinuousRoute.AimPoint("C2_impacto", bounds);
            Assert.That(aim.z, Is.EqualTo(bounds.min.z));
            Assert.That(aim.x - bounds.min.x, Is.EqualTo(.0625f).Within(.00001f));
            Assert.That(aim.y, Is.EqualTo(bounds.center.y));
            Assert.That(EquivalenceContinuousRoute.AimPoint("C3", bounds), Is.EqualTo(bounds.center));
        }

        [TestCase(-2.4107489585876465f, false)] // Offline, 3519 antes de ready=3520
        [TestCase(-2.4329242706298828f, false)] // Host, 4482 antes de ready=4483
        [TestCase(-2.4393150806f, false)] // Apertura 3516: no iniciar la trayectoria que falla en PhysX.
        [TestCase(-1.7910995483398438f, true)] // Fase más centrada, antes rechazada por el cliente.
        [TestCase(-1.9f, true), TestCase(-1.75f, true), TestCase(-1.7f, false)]
        public void C3PreparationRejectsFrozenGrazingOpeningsAndWaitsForCenteredContact(float x, bool expected)
        {
            // fix9e: S2 cruza z=47 a 2,5 m/s. El cliente abrió tarde desde su primer snapshot.
            // Datos congelados de las tres capturas citadas en la delegación de fix9f.
            var box = new Vector3(0, .5f, 44.5f);
            var feet = new Vector3(-.0003958446f, .05f, 40.9637756f);
            var position = new Vector3(x, .083333969f, 47);
            var velocity = Vector3.right * 2.5f;
            Assert.That(EquivalenceContinuousRoute.C3PreparationWindow(position, velocity, box, .3f), Is.EqualTo(expected));
            Assert.That(EquivalenceContinuousRoute.CheckC3Preparation(position, velocity, box, feet, .3f).Reason == "ready",
                Is.EqualTo(expected), "El adaptador usa la preparación de dos pulsos, también para rechazar al cliente tardío.");
            Assert.That(EquivalenceContinuousRoute.C3PreparationWindow(position, Vector3.zero, box, .3f), Is.False);
            // Simetría del cruce: el signo del mundo no es un reloj ni una identidad de rol.
            position.x = -position.x; velocity.x = -velocity.x;
            Assert.That(EquivalenceContinuousRoute.C3PreparationWindow(position, velocity, box, .3f), Is.EqualTo(expected));
        }

        [Test]
        public void C3FrozenHostBuildRejectsOldOpeningThenCanWaitForCenteredPreparation()
        {
            // fix9f-T1-cont-coop-r2/equiv_n1_Host.csv, impact_check: agent.nextPosition,
            // no Transform del CSV (la navegación puede avanzar varios pasos entre muestras).
            var box = new Vector3(0, .5f, 44.5f);
            var feet = new Vector3(-.0004625606f, .0799999237f, 40.96240616f);
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ConfigureContinuousPush(.6f);
            source.ResumeAt(22);
            const float dt = 1f / 64;
            source.ObserveArrival(new SimulationStep(4498, dt, 0), true);
            source.ObserveArrival(new SimulationStep(4514, dt, 16 * dt), true);
            source.ObserveRouteWindow(new SimulationStep(4514, dt, 16 * dt), false, 21);
            int ready = -1, preparation = -1, final = -1, oldReady = 0;
            foreach (var sample in new[] {
                (4515, -1.2214967012f, 2.4998736382f),
                (5561, -2.4328911304f, 2.4996497631f),
                (5562, -2.3928723335f, 2.5000019073f),
                (5563, -2.2378401756f, 2.5000019073f) })
            {
                var position = new Vector3(sample.Item2, .083333969f, 47);
                var velocity = Vector3.right * sample.Item3;
                bool phase = EquivalenceContinuousRoute.C3PreparationWindow(position, velocity, box, .3f);
                var single = EquivalenceContinuousRoute.CheckIntercept(position, velocity, SentinelState.Patrol,
                    box, feet, 8, .95f, .3f, 1.25f);
                if (phase && single.Reason == "ready") ++oldReady;
                var check = EquivalenceContinuousRoute.CheckC3Preparation(position, velocity, box, feet, .3f);
                var step = new SimulationStep((ulong)sample.Item1, dt, (sample.Item1 - 4498) * (double)dt);
                if (source.ObserveRouteWindow(step, check.Reason == "ready", 21) == "ready")
                {
                    ready = sample.Item1;
                    Assert.That(check.End.z, Is.EqualTo(47).Within(.001), "Barrer todo el cruce, no solo el primer vuelo.");
                }
                Assert.That(source.Sample(step).AbilityPressed, Is.False);
            }
            Assert.That(ready, Is.EqualTo(-1), "Ninguna apertura antigua inicia el roce lateral.");
            // Continuación de la misma patrulla a 2,5 m/s; no es una pose capturada.
            var centered = new Vector3(-1.85f, .083333969f, 47);
            var centeredStep = new SimulationStep(5573, dt, (5573 - 4498) * (double)dt);
            Assert.That(source.ObserveRouteWindow(centeredStep,
                EquivalenceContinuousRoute.CheckC3Preparation(centered, Vector3.right * 2.5f, box, feet, .3f).Reason == "ready", 21),
                Is.EqualTo("ready"));
            source.Sample(centeredStep);
            for (int tick = 5574; tick <= 5645; ++tick)
            {
                var step = new SimulationStep((ulong)tick, dt, (tick - 4498) * (double)dt);
                source.ObserveC3Followup(step, true); // Este caso aísla la cuantización, no el contacto.
                if (!source.Sample(step).AbilityPressed) continue;
                if (source.PreparationShot) preparation = tick; else final = tick;
            }
            Assert.That(oldReady, Is.Zero, "Reproducir la ausencia de tiros de la build fix9f.");
            Assert.That(preparation, Is.EqualTo(5593));
            Assert.That(final, Is.EqualTo(5632));
            Assert.That(source.Failure, Is.Null);
        }

        [Test]
        public void C3FrozenFloorFlightLosesNeutralizingMomentumBeforeDeflection()
        {
            // c3_stage_extract.csv, SHA-256 6641089E8FEB54BDEDEA736C6AE55724D7844FA4C67704ACF4943BDD7E37C27B.
            // Offline 3550 (antes del desvío al este) -> 3551 (después). No sumar velocidad angular:
            // SentinelController usa Collision.relativeVelocity, que es velocidad lineal.
            Vector3 before = new Vector3(-.0460282601f, .6868622303f, 3.644122839f);
            Vector3 after = new Vector3(1.450747609f, .810870707f, .634003878f);
            Assert.That(10 * before.magnitude, Is.LessThan(40), "Ni la mejor normal alcanzaría 40 kg·m/s.");
            Assert.That(10 * after.magnitude, Is.LessThan(40));
            // Retrasar ~15 ticks alinea S2, pero el mismo vuelo sobre suelo no recupera el momento.
            var at3546 = new Vector3(-.0613221005f, 1.442331553f, 3.679069042f);
            Assert.That(10 * at3546.magnitude, Is.LessThan(40));
            // En 3545 aún hay 4,05 m/s longitudinales, pero ni la caja inclinada llega al
            // plano sur de la cápsula (47 - 0,45). Alinear x no acorta esta separación en z.
            var rotation3545 = new Quaternion(.1392512918f, -.0010835935f, .0004177289f, .9902563691f);
            float extentZ = .5f * (Mathf.Abs((rotation3545 * Vector3.right).z)
                + Mathf.Abs((rotation3545 * Vector3.up).z) + Mathf.Abs((rotation3545 * Vector3.forward).z));
            Assert.That(45.701763153f + extentZ, Is.LessThan(47 - .45f - .02f));
        }

        [TestCase(.019999992102384567f, 18, 49)] // Offline: 16 ticks hasta preparar, 31 de recarga.
        [TestCase(1f / 64, 22, 61)] // Host/cliente: 20 ticks hasta preparar, 39 de recarga.
        public void C3TwoNormalPushesAreQuantizedOnceAndOnlyFinalShotStartsFailureGuards(float dt, int preparationTick, int finalTick)
        {
            var source = new EquivalenceInputSequence("T1", continuous: true);
            const float cooldown = .6f; // El test de escena usa el asset serializado.
            source.ConfigureContinuousPush(cooldown);
            source.ResumeAt(22);
            source.ObserveArrival(new SimulationStep(0, dt, 0), true);
            source.ObserveArrival(new SimulationStep(1, dt, dt), true);
            source.ObserveRouteWindow(new SimulationStep(1, dt, dt), false, 21);
            source.Sample(new SimulationStep(1, dt, dt));
            source.ObserveRouteWindow(new SimulationStep(2, dt, 2 * dt), true, 21);
            Vector3 box = new Vector3(0, .5f, 44.5f), feet = new Vector3(0, .05f, 40.9637756f);
            int shots = 0; double preparationAt = 0, finalAt = 0;
            for (int tick = 2; tick * dt < 1.4; ++tick)
            {
                var step = new SimulationStep((ulong)tick, dt, tick * (double)dt);
                source.ObserveC3Followup(step, true); // Geometría viable; conservar las exigencias de cooldown.
                var frame = source.Sample(step);
                Assert.That(source.Sample(step), Is.EqualTo(frame), "OnInput/BeforeTick no duplican flancos.");
                if (frame.AbilityPressed)
                {
                    ++shots;
                    if (source.PreparationShot)
                    { preparationAt = step.Time; Assert.That(tick, Is.EqualTo(preparationTick)); }
                    else
                    { finalAt = step.Time; Assert.That(tick, Is.EqualTo(finalTick)); }
                    source.Outcome.Begin("C3", step.Time, box, feet, submittedTick: step.Tick, preparation: source.PreparationShot);
                    source.Outcome.AcceptPush(step.Tick, step.Time, box);
                }
                Assert.That(source.Outcome.Observe(step.Time, false, false, box), Is.Null,
                    "La preparación no es todavía el intento final; no ampliar los límites de Outcome.");
            }
            Assert.That(shots, Is.EqualTo(2));
            Assert.That(finalAt - preparationAt, Is.GreaterThanOrEqualTo((double)cooldown));
            Assert.That(finalAt - preparationAt, Is.LessThan(cooldown + (double)dt),
                "Renovar en el primer tick legal, sin esperar hasta 1,1 s ni adelantar la recarga por épsilon.");
            Assert.That(source.Outcome.Observe(finalAt + .51, false, false, box), Is.EqualTo("impacto_fallido:C3"));
            // El catálogo con Teleport conserva un solo tiro y FireAt=1,2; los demás guiones también.
            var teleport = new EquivalenceInputSequence("T1");
            var c3 = Array.Find(teleport.Legs, l => l.Name == "C3");
            Assert.That(c3.Pulses, Is.EqualTo(1));
            Assert.That(c3.FireAt, Is.EqualTo(1.2).Within(1e-7));
        }

        [TestCase(.019999992102384567f, 0d), TestCase(1f / 64, 0d), TestCase(1f / 64, .25d)]
        public void C3FirstPushConfirmedImpactCancelsFollowupEvenAfterItsTimeout(float dt, double transportGrace)
        {
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ConfigureContinuousPush(.6f);
            source.ResumeAt(22.3 - dt * .5);
            source.Sample(new SimulationStep(0, dt, 0));
            var first = new SimulationStep(1, dt, dt);
            Assert.That(source.Sample(first).AbilityPressed, Is.True);
            Assert.That(source.PreparationShot, Is.True);
            Vector3 box = new Vector3(0, .5f, 44.5f), feet = new Vector3(0, .05f, 40.9637756f);
            source.Outcome.Begin("C3", first.Time, box, feet, transportGrace: transportGrace,
                submittedTick: first.Tick, preparation: true);
            source.Outcome.AcceptPush(first.Tick, first.Time, box);
            source.Outcome.ConfirmImpact("S2", "Impact", "C3", first.Tick + 1);
            Assert.That(source.Outcome.Observe(2 * (double)dt, false, true, box), Is.Null);
            Assert.That(source.Outcome.Active, Is.False);
            Assert.That(source.C3FollowupPending, Is.False);
            for (int tick = 2; tick * dt < 1.8; ++tick)
            {
                var step = new SimulationStep((ulong)tick, dt, tick * (double)dt);
                source.ObserveC3Followup(step, true); // Incluso si la geometría vuelve a conceder tiro.
                var frame = source.Sample(step);
                Assert.That(frame.AbilityPressed, Is.False, "Impact del primer tiro ya resolvió C3; tick=" + tick);
                Assert.That(frame.AbilitySequence, Is.EqualTo(1), "No sumar un segundo flanco; tick=" + tick);
                Assert.That(source.Failure, Is.Null, "No expirar un segundo tiro innecesario; tick=" + tick);
            }
        }

        [Test]
        public void C3FrozenOfflineFlightReproducesOldAbortAndSubmitsFinalPushAt3566()
        {
            const float dt = .019999992102384567f;
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ConfigureContinuousPush(.6f);
            source.ResumeAt(22.019991304725409); // logical_t de route_window ready=3520
            var oldOutcome = new EquivalenceContinuousOutcome();
            Vector3 feet = new Vector3(-.0003958446f, .05f, 40.9637756f);
            int shots = 0, preparation = -1, final = -1, oldAbort = -1;
            for (int tick = 3520; tick <= 3575; ++tick)
            {
                int index = Math.Min(Math.Max(tick - 3535, 0), C3OfflineFlight.GetLength(0) - 1);
                Vector3 box = new Vector3(C3OfflineFlight[index, 0], C3OfflineFlight[index, 1], C3OfflineFlight[index, 2]);
                var step = new SimulationStep((ulong)tick, dt, (tick - 3520) * (double)dt);
                source.ObserveC3Followup(step, true); // Replay del reloj de fix9g, condicionado por el adaptador.
                var frame = source.Sample(step);
                if (frame.AbilityPressed)
                {
                    ++shots;
                    if (source.PreparationShot)
                    { preparation = tick; oldOutcome.Begin("C3", step.Time, box, feet); }
                    else { final = tick; source.Outcome.Begin("C3", step.Time, box, feet); }
                }
                if (oldAbort < 0 && oldOutcome.Observe(step.Time, false, false, box) != null) oldAbort = tick;
                Assert.That(source.Outcome.Observe(step.Time, false, false, box), Is.Null);
            }
            Assert.That(shots, Is.EqualTo(2));
            Assert.That(preparation, Is.EqualTo(3535));
            Assert.That(final, Is.EqualTo(3566));
            Assert.That(oldAbort, Is.EqualTo(3575), "Reproducir el aborto con las poses congeladas y el guard original.");
            Assert.That(source.Outcome.Active, Is.True, "Aún debe demostrar S2 neutralizado tras el segundo empuje.");
            Assert.That(source.Outcome.Observe((final - 3520) * (double)dt + 1.51, false, false,
                new Vector3(C3OfflineFlight[39, 0], C3OfflineFlight[39, 1], C3OfflineFlight[39, 2])),
                Is.EqualTo("impacto_fallido:C3"), "Sin neutralización real, el nuevo intento también debe fallar.");
        }

        // fix9e Offline, C1 del catálogo (lógica C3), poses 3535..3574, sin datos externos.
        private static readonly float[,] C3OfflineFlight = {
            { -2.7226079168940487E-08f, 0.5f, 44.5f }, // 3535
            { -0.00090215442469343543f, 0.50169610977172852f, 44.653255462646484f }, // 3536
            { -0.0016119724605232477f, 0.50315284729003906f, 44.802089691162109f }, // 3537
            { -0.0028099371120333672f, 0.50686049461364746f, 44.943511962890625f }, // 3538
            { -0.0045295343734323978f, 0.51343560218811035f, 45.076778411865234f }, // 3539
            { -0.0056921043433248997f, 0.52278667688369751f, 45.202011108398438f }, // 3540
            { -0.0067376657389104366f, 0.53476512432098389f, 45.319381713867188f }, // 3541
            { -0.0078591369092464447f, 0.54960602521896362f, 45.428607940673828f }, // 3542
            { -0.0091561917215585709f, 0.56781607866287231f, 45.529079437255859f }, // 3543
            { -0.010597703047096729f, 0.58992594480514526f, 45.620162963867188f }, // 3544
            { -0.012044734321534634f, 0.61601263284683228f, 45.701763153076172f }, // 3545
            { -0.013287629000842571f, 0.64451700448989868f, 45.7757568359375f }, // 3546
            { -0.014192976988852024f, 0.67024219036102295f, 45.848381042480469f }, // 3547
            { -0.015113541856408119f, 0.69182741641998291f, 45.9212646484375f }, // 3548
            { -0.016034107655286789f, 0.7094886302947998f, 45.994148254394531f }, // 3549
            { -0.016954671591520309f, 0.72322589159011841f, 46.067031860351563f }, // 3550
            { 0.021173212677240372f, 0.73899513483047485f, 46.070972442626953f }, // 3551
            { 0.072590835392475128f, 0.75077348947525024f, 46.057327270507813f }, // 3552
            { 0.12293864786624908f, 0.75953656435012817f, 46.045146942138672f }, // 3553
            { 0.17102748155593872f, 0.76515954732894897f, 46.035953521728516f }, // 3554
            { 0.21473746001720428f, 0.76935619115829468f, 46.029979705810547f }, // 3555
            { 0.25190389156341553f, 0.77883440256118774f, 46.026508331298828f }, // 3556
            { 0.28339913487434387f, 0.78785336017608643f, 46.027610778808594f }, // 3557
            { 0.30700302124023438f, 0.80086654424667358f, 46.033348083496094f }, // 3558
            { 0.32653129100799561f, 0.81287300586700439f, 46.043380737304688f }, // 3559
            { 0.34626391530036926f, 0.82089442014694214f, 46.053642272949219f }, // 3560
            { 0.3664909303188324f, 0.82578426599502563f, 46.063282012939453f }, // 3561
            { 0.38973847031593323f, 0.82844340801239014f, 46.070392608642578f }, // 3562
            { 0.41833847761154175f, 0.83095413446426392f, 46.072349548339844f }, // 3563
            { 0.44912829995155334f, 0.83347684144973755f, 46.070941925048828f }, // 3564
            { 0.48182037472724915f, 0.83587169647216797f, 46.06646728515625f }, // 3565
            { 0.5158618688583374f, 0.83824759721755981f, 46.059391021728516f }, // 3566
            { 0.55084407329559326f, 0.84054011106491089f, 46.050083160400391f }, // 3567
            { 0.58646249771118164f, 0.84268569946289063f, 46.038795471191406f }, // 3568
            { 0.62228751182556152f, 0.84458291530609131f, 46.026115417480469f }, // 3569
            { 0.65849828720092773f, 0.8457489013671875f, 46.011672973632813f }, // 3570
            { 0.69430118799209595f, 0.84551787376403809f, 45.997245788574219f }, // 3571
            { 0.72937959432601929f, 0.84413337707519531f, 45.984119415283203f }, // 3572
            { 0.76354455947875977f, 0.84152406454086304f, 45.972969055175781f }, // 3573
            { 0.79669725894927979f, 0.83758550882339478f, 45.964454650878906f }, // 3574
        };

        // Equivalente puro de la parte geométrica de ContinuousImpactReady: la caja medida
        // está quieta, tiene altura de contacto y el impulso observado es 80 N*s / 10 kg.
        // Visible/ClearSweep requieren PhysX y se validan aparte contra la escena real.
        private static bool ContinuousImpactReadyEquivalent(Vector3 position, Vector3 velocity,
            Vector3 feet, Vector3 aim, float lead)
            => EquivalenceContinuousRoute.TryIntercept(position, velocity, SentinelState.Chase,
                Box, feet, 8, .95f, lead, EquivalenceContinuousRoute.ImpactFlightLimit, out _, aim,
                EquivalenceContinuousRoute.ImpactContactMargin);

        private static void AssertContactBeforeCatch(Vector3 sentinel, Vector3 velocity, Vector3 feet, Vector3 aim, float dt)
        {
            Vector3 direction = aim - feet; direction.y = 0; direction.Normalize();
            foreach (float speed in new[] { 4f, 6f, 8f })
            {
                bool hit = false;
                for (float time = 0; time <= EquivalenceContinuousRoute.ImpactFlightLimit; time += dt / 10)
                {
                    Vector3 crate = Box + direction * (speed * time), target = sentinel + velocity * time;
                    float dx = Mathf.Max(0, Mathf.Abs(crate.x - target.x) - .5f);
                    float dz = Mathf.Max(0, Mathf.Abs(crate.z - target.z) - .5f);
                    if (dx * dx + dz * dz > .45f * .45f) continue;
                    hit = true;
                    Assert.That(EquivalenceContinuousRoute.Horizontal(target - feet), Is.GreaterThan(1.2f));
                    break;
                }
                Assert.That(hit, Is.True, "Contacto corto a " + speed + " m/s tras el flanco real.");
            }
        }

        private static Vector3 Position(float[,] trace, int i, bool client)
            => new Vector3(trace[i, 0], client ? .0830078125f : .083333969f, trace[i, 1]);
        private static Vector3 Velocity(float[,] trace, int i, bool client)
            // Autoridad: estimar la traslación observada por paso. Proxy: mismo fallback de World.
            => client ? new Quaternion(0, trace[i, 2], 0, trace[i, 3]) * Vector3.forward * 3.8f
                : (Position(trace, i, false) - Position(trace, i - 1, false)) / .019999992102384567f;

        internal static void ObserveRelease(bool client, out Vector3 feet, out Vector3 position, out Vector3 velocity)
        {
            var trace = client ? ClientTrace : OfflineTrace;
            int index = client ? 3012 - 2930 : 1767 - 1708;
            feet = client ? ClientFeet : OfflineFeet;
            position = Position(trace, index, client);
            velocity = Velocity(trace, index, client);
        }
        private static readonly float[,] OfflineTrace = {
            { 0f, 31.010810852050781f, -0.98423153162002563f, 0.17688509821891785f }, // 1708
            { 0f, 30.960559844970703f, -0.98629719018936157f, 0.16497890651226044f }, // 1709
            { -0.0012722300598397851f, 30.908550262451172f, -0.98799794912338257f, 0.15446709096431732f }, // 1710
            { -0.005084481555968523f, 30.852664947509766f, -0.98931986093521118f, 0.14576101303100586f }, // 1711
            { -0.011588458903133869f, 30.792610168457031f, -0.99033236503601074f, 0.13871517777442932f }, // 1712
            { -0.020616216585040092f, 30.729265213012695f, -0.9910772442817688f, 0.13328908383846283f }, // 1713
            { -0.032489307224750519f, 30.660690307617188f, -0.99161529541015625f, 0.1292254775762558f }, // 1714
            { -0.046952780336141586f, 30.588659286499023f, -0.99196100234985352f, 0.12654389441013336f }, // 1715
            { -0.062968865036964417f, 30.51423454284668f, -0.99220168590545654f, 0.12464326620101929f }, // 1716
            { -0.078841738402843475f, 30.440498352050781f, -0.99241495132446289f, 0.12293319404125214f }, // 1717
            { -0.094978541135787964f, 30.365535736083984f, -0.99260938167572021f, 0.12135370820760727f }, // 1718
            { -0.11090056598186493f, 30.291570663452148f, -0.99278140068054199f, 0.1199379563331604f }, // 1719
            { -0.12679140269756317f, 30.217748641967773f, -0.99293577671051025f, 0.1186533123254776f }, // 1720
            { -0.14281921088695526f, 30.14329719543457f, -0.99307572841644287f, 0.11747603118419647f }, // 1721
            { -0.15883184969425201f, 30.068918228149414f, -0.99320155382156372f, 0.11640766263008118f }, // 1722
            { -0.17476972937583923f, 29.994882583618164f, -0.99331432580947876f, 0.11544132232666016f }, // 1723
            { -0.19092743098735809f, 29.919818878173828f, -0.99341732263565063f, 0.11455172300338745f }, // 1724
            { -0.20690549910068512f, 29.845590591430664f, -0.99350911378860474f, 0.11375287175178528f }, // 1725
            { -0.22281244397163391f, 29.771699905395508f, -0.99359160661697388f, 0.11303006112575531f }, // 1726
            { -0.23889049887657166f, 29.697011947631836f, -0.99366682767868042f, 0.11236631125211716f }, // 1727
            { -0.25489425659179688f, 29.622671127319336f, -0.99373453855514526f, 0.11176637560129166f }, // 1728
            { -0.27082434296607971f, 29.548679351806641f, -0.99379545450210571f, 0.11122366786003113f }, // 1729
            { -0.28682741522789001f, 29.474344253540039f, -0.99385076761245728f, 0.11072833091020584f }, // 1730
            { -0.30290666222572327f, 29.399648666381836f, -0.99390095472335815f, 0.1102762445807457f }, // 1731
            { -0.31883370876312256f, 29.325658798217773f, -0.99394601583480835f, 0.10986953973770142f }, // 1732
            { -0.33485889434814453f, 29.251218795776367f, -0.99398708343505859f, 0.10949767380952835f }, // 1733
            { -0.35082876682281494f, 29.177032470703125f, -0.99402409791946411f, 0.10916104912757874f }, // 1734
            { -0.36677512526512146f, 29.102951049804688f, -0.99405759572982788f, 0.10885562002658844f }, // 1735
            { -0.38285407423973083f, 29.028257369995117f, -0.99408817291259766f, 0.10857591032981873f }, // 1736
            { -0.39878576993942261f, 28.954242706298828f, -0.99411571025848389f, 0.10832411795854568f }, // 1737
            { -0.41487038135528564f, 28.879518508911133f, -0.99414080381393433f, 0.10809328407049179f }, // 1738
            { -0.43071982264518738f, 28.805892944335938f, -0.99416321516036987f, 0.10788659751415253f }, // 1739
            { -0.44669619202613831f, 28.73167610168457f, -0.99418377876281738f, 0.10769724100828171f }, // 1740
            { -0.46272307634353638f, 28.6572265625f, -0.99420243501663208f, 0.10752468556165695f }, // 1741
            { -0.47873499989509583f, 28.58283805847168f, -0.99421936273574829f, 0.1073680967092514f }, // 1742
            { -0.494770348072052f, 28.508342742919922f, -0.99423474073410034f, 0.1072256788611412f }, // 1743
            { -0.51070737838745117f, 28.434309005737305f, -0.99424856901168823f, 0.10709716379642487f }, // 1744
            { -0.5267033576965332f, 28.360000610351563f, -0.99426114559173584f, 0.10697989910840988f }, // 1745
            { -0.54270797967910767f, 28.285642623901367f, -0.99427270889282227f, 0.10687331110239029f }, // 1746
            { -0.55878257751464844f, 28.210973739624023f, -0.99428313970565796f, 0.10677606612443924f }, // 1747
            { -0.57477098703384399f, 28.136690139770508f, -0.9942924976348877f, 0.1066882535815239f }, // 1748
            { -0.59069758653640747f, 28.062704086303711f, -0.99430108070373535f, 0.1066087931394577f }, // 1749
            { -0.60672527551651001f, 27.988256454467773f, -0.99430882930755615f, 0.10653620958328247f }, // 1750
            { -0.62273019552230835f, 27.913906097412109f, -0.99431586265563965f, 0.10647040605545044f }, // 1751
            { -0.63862884044647217f, 27.840051651000977f, -0.99432224035263062f, 0.10641102492809296f }, // 1752
            { -0.65469634532928467f, 27.765407562255859f, -0.9943280816078186f, 0.10635647922754288f }, // 1753
            { -0.67061334848403931f, 27.691465377807617f, -0.99433332681655884f, 0.10630732029676437f }, // 1754
            { -0.68668532371520996f, 27.616802215576172f, -0.99433815479278564f, 0.10626225918531418f }, // 1755
            { -0.70271259546279907f, 27.542352676391602f, -0.99434256553649902f, 0.10622130334377289f }, // 1756
            { -0.71871531009674072f, 27.468015670776367f, -0.99434655904769897f, 0.10618413984775543f }, // 1757
            { -0.73467320203781128f, 27.393890380859375f, -0.9943501353263855f, 0.10615048557519913f }, // 1758
            { -0.75064414739608765f, 27.319711685180664f, -0.99435341358184814f, 0.10611984878778458f }, // 1759
            { -0.76664113998413086f, 27.245401382446289f, -0.99435633420944214f, 0.10609203577041626f }, // 1760
            { -0.78267574310302734f, 27.170921325683594f, -0.99435901641845703f, 0.10606677830219269f }, // 1761
            { -0.79872292280197144f, 27.09637451171875f, -0.99436146020889282f, 0.10604396462440491f }, // 1762
            { -0.81470656394958496f, 27.022136688232422f, -0.99436366558074951f, 0.10602332651615143f }, // 1763
            { -0.83054393529891968f, 26.948570251464844f, -0.9943656325340271f, 0.1060047447681427f }, // 1764
            { -0.84667569398880005f, 26.873628616333008f, -0.99436748027801514f, 0.10598749667406082f }, // 1765
            { -0.86256140470504761f, 26.799835205078125f, -0.99436914920806885f, 0.1059720367193222f }, // 1766
            { -0.87856507301330566f, 26.725496292114258f, -0.99437063932418823f, 0.10595783591270447f }, // 1767
            { -0.89468508958816528f, 26.650619506835938f, -0.99437201023101807f, 0.10594481229782104f }, // 1768
            { -0.91067337989807129f, 26.576351165771484f, -0.99437332153320313f, 0.10593298077583313f }, // 1769
            { -0.92667269706726074f, 26.502025604248047f, -0.99437445402145386f, 0.10592225939035416f }, // 1770
            { -0.94253325462341309f, 26.428348541259766f, -0.99437546730041504f, 0.10591250658035278f }, // 1771
            { -0.95851194858551025f, 26.354118347167969f, -0.99437642097473145f, 0.10590358823537827f }, // 1772
            { -0.9746285080909729f, 26.27924919128418f, -0.99437731504440308f, 0.10589543730020523f }, // 1773
            { -0.99058067798614502f, 26.205144882202148f, -0.99437808990478516f, 0.10588805377483368f }, // 1774
            { -1.0065912008285522f, 26.130765914916992f, -0.99437880516052246f, 0.10588134080171585f }, // 1775
            { -1.0226043462753296f, 26.056373596191406f, -0.99437946081161499f, 0.10587522387504578f }, // 1776
            { -1.0384681224822998f, 25.982685089111328f, -0.99437999725341797f, 0.10586970299482346f }, // 1777
            { -1.0544902086257935f, 25.908241271972656f, -0.99438053369522095f, 0.10586471110582352f }, // 1778
            { -1.0706140995025635f, 25.833330154418945f, -0.99438101053237915f, 0.10586018115282059f }, // 1779
            { -1.086594820022583f, 25.75909423828125f, -0.99438148736953735f, 0.10585610568523407f }, // 1780
            { -1.1024203300476074f, 25.685586929321289f, -0.99438184499740601f, 0.105852410197258f }, // 1781
            { -1.1183680295944214f, 25.611501693725586f, -0.99438226222991943f, 0.10584894567728043f }, // 1782
            { -1.1345014572143555f, 25.536554336547852f, -0.99438256025314331f, 0.10584574937820435f }, // 1783
            { -1.1504848003387451f, 25.462308883666992f, -0.99438291788101196f, 0.10584286600351334f }, // 1784
            { -1.1664091348648071f, 25.388330459594727f, -0.99438315629959106f, 0.10584011673927307f }, // 1785
            { -1.1825692653656006f, 25.313253402709961f, -0.99438345432281494f, 0.10583759844303131f }, // 1786
            { -1.1984754800796509f, 25.239368438720703f, -0.99438369274139404f, 0.10583516955375671f }, // 1787
            { -1.2144995927810669f, 25.164922714233398f, -0.99438393115997314f, 0.10583297908306122f }, // 1788
            { -1.230377197265625f, 25.091159820556641f, -0.99438410997390747f, 0.10583118349313736f }, // 1789
            { -1.2463160753250122f, 25.017110824584961f, -0.9943842887878418f, 0.10582982003688812f }, // 1790
            { -1.2604955434799194f, 24.942304611206055f, -0.99450951814651489f, 0.10464677214622498f }, // 1791
            { -1.2698667049407959f, 24.867259979248047f, -0.99491584300994873f, 0.10071027278900146f }, // 1792
        };
        private static readonly float[,] ClientTrace = {
            { 0f, 31.384897232055664f, 1f, 0f }, // 2930
            { 0f, 31.345863342285156f, 1f, 0f }, // 2931
            { -0.00020420551300048828f, 31.30670166015625f, 0.99994593858718872f, -0.010398576036095619f }, // 2932
            { -0.00069367885589599609f, 31.267053604125977f, 0.99937587976455688f, -0.035325359553098679f }, // 2933
            { -0.0022068023681640625f, 31.225687026977539f, 0.99817061424255371f, -0.06046053022146225f }, // 2934
            { -0.0051171779632568359f, 31.182031631469727f, 0.99630790948867798f, -0.085852064192295074f }, // 2935
            { -0.0094766616821289063f, 31.135734558105469f, 0.99490487575531006f, -0.10081797093153f }, // 2936
            { -0.015791773796081543f, 31.086669921875f, 0.99490487575531006f, -0.10081797093153f }, // 2937
            { -0.023179054260253906f, 31.035324096679688f, 0.99490487575531006f, -0.10081797093153f }, // 2938
            { -0.03195953369140625f, 30.981666564941406f, 0.99490487575531006f, -0.10081797093153f }, // 2939
            { -0.042157888412475586f, 30.925558090209961f, 0.99490487575531006f, -0.10081797093153f }, // 2940
            { -0.054350018501281738f, 30.866060256958008f, 0.99490487575531006f, -0.10081797093153f }, // 2941
            { -0.066341400146484375f, 30.807767868041992f, 0.99490487575531006f, -0.10081797093153f }, // 2942
            { -0.078157424926757813f, 30.750656127929688f, 0.99490487575531006f, -0.10081797093153f }, // 2943
            { -0.089761734008789063f, 30.6939697265625f, 0.99490487575531006f, -0.10081797093153f }, // 2944
            { -0.10147476196289063f, 30.635892868041992f, 0.99490487575531006f, -0.10081797093153f }, // 2945
            { -0.11320781707763672f, 30.577716827392578f, 0.99490487575531006f, -0.10081797093153f }, // 2946
            { -0.12498664855957031f, 30.519311904907227f, 0.99490487575531006f, -0.10081797093153f }, // 2947
            { -0.13669109344482422f, 30.461278915405273f, 0.99490487575531006f, -0.10081797093153f }, // 2948
            { -0.14838981628417969f, 30.40327262878418f, 0.99490487575531006f, -0.10081797093153f }, // 2949
            { -0.16031002998352051f, 30.34516716003418f, 0.99490487575531006f, -0.10081797093153f }, // 2950
            { -0.17191505432128906f, 30.289926528930664f, 0.99490487575531006f, -0.10081797093153f }, // 2951
            { -0.18455123901367188f, 30.228813171386719f, 0.99490487575531006f, -0.10081797093153f }, // 2952
            { -0.19623279571533203f, 30.170892715454102f, 0.99490487575531006f, -0.10081797093153f }, // 2953
            { -0.20798301696777344f, 30.112428665161133f, 0.99490487575531006f, -0.10081797093153f }, // 2954
            { -0.21964740753173828f, 30.054107666015625f, 0.99490487575531006f, -0.10081797093153f }, // 2955
            { -0.23160803318023682f, 29.995513916015625f, 0.99490487575531006f, -0.10081797093153f }, // 2956
            { -0.24382996559143066f, 29.937337875366211f, 0.99490487575531006f, -0.10081797093153f }, // 2957
            { -0.25583171844482422f, 29.879247665405273f, 0.99490487575531006f, -0.10081797093153f }, // 2958
            { -0.26760196685791016f, 29.820886611938477f, 0.99490487575531006f, -0.10081797093153f }, // 2959
            { -0.27926349639892578f, 29.763063430786133f, 0.99490487575531006f, -0.10081797093153f }, // 2960
            { -0.29100799560546875f, 29.704830169677734f, 0.99490487575531006f, -0.10081797093153f }, // 2961
            { -0.30271530151367188f, 29.646579742431641f, 0.99490487575531006f, -0.10081797093153f }, // 2962
            { -0.31445980072021484f, 29.587856292724609f, 0.99490487575531006f, -0.10081797093153f }, // 2963
            { -0.32633161544799805f, 29.529708862304688f, 0.99490487575531006f, -0.10081797093153f }, // 2964
            { -0.33859527111053467f, 29.471332550048828f, 0.99490487575531006f, -0.10081797093153f }, // 2965
            { -0.3505096435546875f, 29.413867950439453f, 0.99490487575531006f, -0.10081797093153f }, // 2966
            { -0.36224269866943359f, 29.356180191040039f, 0.99490487575531006f, -0.10081797093153f }, // 2967
            { -0.37392997741699219f, 29.298318862915039f, 0.99490487575531006f, -0.10081797093153f }, // 2968
            { -0.38574028015136719f, 29.239267349243164f, 0.99490487575531006f, -0.10081797093153f }, // 2969
            { -0.39761173725128174f, 29.181118011474609f, 0.99490487575531006f, -0.10081797093153f }, // 2970
            { -0.40976512432098389f, 29.123268127441406f, 0.99490487575531006f, -0.10081797093153f }, // 2971
            { -0.42181587219238281f, 29.064949035644531f, 0.99490487575531006f, -0.10081797093153f }, // 2972
            { -0.43352890014648438f, 29.006872177124023f, 0.99490487575531006f, -0.10081797093153f }, // 2973
            { -0.44529628753662109f, 28.948526382446289f, 0.99490487575531006f, -0.10081797093153f }, // 2974
            { -0.45664310455322266f, 28.892265319824219f, 0.99490487575531006f, -0.10081797093153f }, // 2975
            { -0.46872520446777344f, 28.832357406616211f, 0.99490487575531006f, -0.10081797093153f }, // 2976
            { -0.48046112060546875f, 28.774166107177734f, 0.99490487575531006f, -0.10081797093153f }, // 2977
            { -0.49232339859008789f, 28.716344833374023f, 0.99490487575531006f, -0.10081797093153f }, // 2978
            { -0.50460195541381836f, 28.657899856567383f, 0.99490487575531006f, -0.10081797093153f }, // 2979
            { -0.51648807525634766f, 28.600177764892578f, 0.99490487575531006f, -0.10081797093153f }, // 2980
            { -0.52832412719726563f, 28.540996551513672f, 0.99490487575531006f, -0.10081797093153f }, // 2981
            { -0.53995132446289063f, 28.483060836791992f, 0.99490487575531006f, -0.10081797093153f }, // 2982
            { -0.55168724060058594f, 28.424869537353516f, 0.99490487575531006f, -0.10081797093153f }, // 2983
            { -0.56355583667755127f, 28.367006301879883f, 0.99490487575531006f, -0.10081797093153f }, // 2984
            { -0.57583737373352051f, 28.30854606628418f, 0.99490487575531006f, -0.10081797093153f }, // 2985
            { -0.58783721923828125f, 28.250469207763672f, 0.99490487575531006f, -0.10081797093153f }, // 2986
            { -0.59958457946777344f, 28.192220687866211f, 0.99490487575531006f, -0.10081797093153f }, // 2987
            { -0.61122608184814453f, 28.134498596191406f, 0.99490487575531006f, -0.10081797093153f }, // 2988
            { -0.623016357421875f, 28.076038360595703f, 0.99490487575531006f, -0.10081797093153f }, // 2989
            { -0.63473796844482422f, 28.017919540405273f, 0.99490487575531006f, -0.10081797093153f }, // 2990
            { -0.64642810821533203f, 27.959955215454102f, 0.99490487575531006f, -0.10081797093153f }, // 2991
            { -0.65836882591247559f, 27.901548385620117f, 0.99490487575531006f, -0.10081797093153f }, // 2992
            { -0.67056691646575928f, 27.842998504638672f, 0.99490487575531006f, -0.10081797093153f }, // 2993
            { -0.68259811401367188f, 27.784477233886719f, 0.99490487575531006f, -0.10081797093153f }, // 2994
            { -0.69430255889892578f, 27.726442337036133f, 0.99490487575531006f, -0.10081797093153f }, // 2995
            { -0.70606422424316406f, 27.668125152587891f, 0.99490487575531006f, -0.10081797093153f }, // 2996
            { -0.71780586242675781f, 27.609905242919922f, 0.99490487575531006f, -0.10081797093153f }, // 2997
            { -0.72960424423217773f, 27.552396774291992f, 0.99490487575531006f, -0.10081797093153f }, // 2998
            { -0.74192154407501221f, 27.493766784667969f, 0.99490487575531006f, -0.10081797093153f }, // 2999
            { -0.75393295288085938f, 27.435617446899414f, 0.99490487575531006f, -0.10081797093153f }, // 3000
            { -0.76561164855957031f, 27.377710342407227f, 0.99490487575531006f, -0.10081797093153f }, // 3001
            { -0.77736473083496094f, 27.319435119628906f, 0.99490487575531006f, -0.10081797093153f }, // 3002
            { -0.78904056549072266f, 27.261543273925781f, 0.99490487575531006f, -0.10081797093153f }, // 3003
            { -0.80079364776611328f, 27.20306396484375f, 0.99490487575531006f, -0.10081797093153f }, // 3004
            { -0.81250667572021484f, 27.144496917724609f, 0.99490487575531006f, -0.10081797093153f }, // 3005
            { -0.8244023323059082f, 27.086235046386719f, 0.99490487575531006f, -0.10081797093153f }, // 3006
            { -0.83662128448486328f, 27.028072357177734f, 0.99490487575531006f, -0.10081797093153f }, // 3007
            { -0.84856510162353516f, 26.970266342163086f, 0.99490487575531006f, -0.10081797093153f }, // 3008
            { -0.86034107208251953f, 26.911876678466797f, 0.99490487575531006f, -0.10081797093153f }, // 3009
            { -0.87209129333496094f, 26.853614807128906f, 0.99490487575531006f, -0.10081797093153f }, // 3010
            { -0.88372135162353516f, 26.795949935913086f, 0.99490487575531006f, -0.10081797093153f }, // 3011
            { -0.89570629596710205f, 26.737531661987305f, 0.99490487575531006f, -0.10081797093153f }, // 3012
            { -0.90786564350128174f, 26.679653167724609f, 0.99490487575531006f, -0.10081797093153f }, // 3013
            { -0.91997718811035156f, 26.620817184448242f, 0.99490487575531006f, -0.10081797093153f }, // 3014
            { -0.93158721923828125f, 26.562767028808594f, 0.99490487575531006f, -0.10081797093153f }, // 3015
            { -0.94338321685791016f, 26.503992080688477f, 0.99490487575531006f, -0.10081797093153f }, // 3016
            { -0.95505332946777344f, 26.446126937866211f, 0.99490487575531006f, -0.10081797093153f }, // 3017
            { -0.96683216094970703f, 26.387928009033203f, 0.99490487575531006f, -0.10081797093153f }, // 3018
            { -0.97854232788085938f, 26.330352783203125f, 0.99490487575531006f, -0.10081797093153f }, // 3019
            { -0.99039113521575928f, 26.272686004638672f, 0.99490487575531006f, -0.10081797093153f }, // 3020
            { -1.0026965141296387f, 26.213619232177734f, 0.99490487575531006f, -0.10081797093153f }, // 3021
            { -1.0147037506103516f, 26.155202865600586f, 0.99490487575531006f, -0.10081797093153f }, // 3022
            { -1.026402473449707f, 26.097196578979492f, 0.99490487575531006f, -0.10081797093153f }, // 3023
            { -1.0380640029907227f, 26.039375305175781f, 0.99490487575531006f, -0.10081797093153f }, // 3024
            { -1.0498256683349609f, 25.981056213378906f, 0.99490487575531006f, -0.10081797093153f }, // 3025
            { -1.0616950988769531f, 25.923206329345703f, 0.99490487575531006f, -0.10081797093153f }, // 3026
            { -1.0739736557006836f, 25.864761352539063f, 0.99490487575531006f, -0.10081797093153f }, // 3027
            { -1.0854377746582031f, 25.809322357177734f, 0.99490487575531006f, -0.10081797093153f }, // 3028
            { -1.0976486206054688f, 25.748775482177734f, 0.99490487575531006f, -0.10081797093153f }, // 3029
            { -1.1093988418579102f, 25.690311431884766f, 0.99490487575531006f, -0.10081797093153f }, // 3030
            { -1.1211490631103516f, 25.631559371948242f, 0.99490487575531006f, -0.10081797093153f }, // 3031
            { -1.1328849792480469f, 25.573291778564453f, 0.99490487575531006f, -0.10081797093153f }, // 3032
            { -1.1445980072021484f, 25.515703201293945f, 0.99490487575531006f, -0.10081797093153f }, // 3033
            { -1.1565319299697876f, 25.457630157470703f, 0.99490487575531006f, -0.10081797093153f }, // 3034
            { -1.1687628030776978f, 25.398921966552734f, 0.99490487575531006f, -0.10081797093153f }, // 3035
            { -1.1807365417480469f, 25.340663909912109f, 0.99490487575531006f, -0.10081797093153f }, // 3036
            { -1.1923866271972656f, 25.282899856567383f, 0.99490487575531006f, -0.10081797093153f }, // 3037
            { -1.2041740417480469f, 25.224452972412109f, 0.99490487575531006f, -0.10081797093153f }, // 3038
            { -1.2158241271972656f, 25.166688919067383f, 0.99490487575531006f, -0.10081797093153f }, // 3039
            { -1.2277673482894897f, 25.108484268188477f, 0.99490487575531006f, -0.10081797093153f }, // 3040
            { -1.2400369644165039f, 25.050079345703125f, 0.99490487575531006f, -0.10081797093153f }, // 3041
            { -1.2510045766830444f, 24.991752624511719f, 0.99678754806518555f, -0.080091118812561035f }, // 3042
            { -1.26027512550354f, 24.933202743530273f, 0.99951738119125366f, -0.031065326184034348f }, // 3043
            { -1.2670561075210571f, 24.874675750732422f, 0.99999946355819702f, -0.0010273775551468134f }, // 3044
        };
    }
}
