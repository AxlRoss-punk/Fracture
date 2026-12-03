using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Plan N1 acotado. Las ventanas de preparación no confirman ningún hito de juego.</summary>
    public static class EquivalenceSequence
    {
        public static readonly string[] Cases = { "T1", "T2", "T3", "T4", "T5", "T6", "T10", "T12a", "T12b", "T12c", "Quieto" };
        public static bool IsScenario(string id) => Array.IndexOf(Cases, id) >= 0;

        public readonly struct Leg
        {
            public readonly string Name, Target;
            public readonly double Seconds;
            public readonly Vector3 Feet;
            public readonly AbilityKind Ability;
            public readonly bool Fire, Interact, Retry, Jump;
            public readonly int Pulses;
            // Dejar tiempo de aproximación al punto; la ráfaga conserva espacio entre pulsos.
            public double FireAt => Name == "C2_impacto" || Name == "S_gravedad" || Name == "C1_gravedad" || Name == "C3_gravedad"
                || Name.StartsWith("expulsar_seguro_", StringComparison.Ordinal)
                ? .3 : Name.StartsWith("gravedad_", StringComparison.Ordinal) || Pulses > 1 || Seconds < 2 ? .8 : Seconds - .8;
            public Leg(string name, double seconds, Vector3 feet, string target = "", AbilityKind ability = AbilityKind.Push,
                bool fire = false, bool interact = false, bool retry = false, bool jump = false, int pulses = 1)
            { Name = name; Seconds = seconds; Feet = feet; Target = target; Ability = ability;
                Fire = fire; Interact = interact; Retry = retry; Jump = jump; Pulses = pulses; }
        }

        public static Leg[] Plan(string id)
        {
            if (!IsScenario(id)) throw new ArgumentException("Guion N1 desconocido", nameof(id));
            var legs = new List<Leg>();
            var start = new Vector3(-2, 0, 3);
            var a = new Vector3(-6, 0, 34);
            // Interacción desde el norte; el sur (z=47.4) está en la patrulla de S2.
            var b = new Vector3(0, 0, 50.8f);
            var cp = new Vector3(-10.5f, 1, 40.5f);
            var exit = new Vector3(0, 0, 54.8f);
            var pit = new Vector3(8, 0, 30);
            if (id == "Quieto") return new[] { new Leg("observador", 120, new Vector3(2, 0, 3)) };
            if (id == "T12b")
            {
                for (int i = 0; i < 10; ++i)
                {
                    legs.Add(new Leg("gravedad_" + i, 3, FirstBoxFeet, "C1", AbilityKind.Gravity, fire: true));
                    legs.Add(new Leg("empuje_" + i, 3, FirstBoxFeet, "C1", fire: true));
                }
            }
            else if (id == "T12c")
            {
                for (int i = 0; i < 4; ++i)
                {
                    legs.Add(new Leg("expulsar_seguro_ciclo_" + i, 4, new Vector3(11.4f, 0, 30), "C2", fire: true));
                    legs.Add(new Leg("refugio_ciclo_" + i, 5, start));
                    legs.Add(new Leg("caida_" + i, 3, pit));
                    legs.Add(new Leg("reaparicion_" + i, 3, start));
                }
            }
            else if (id == "T6")
            {
                legs.Add(new Leg("inicio", 2, start));
                legs.Add(new Leg("R_corta", 1, start, retry: true));
                legs.Add(new Leg("soltar_corta", 1, start));
                legs.Add(new Leg("R_intermedia", 2, start, retry: true));
                legs.Add(new Leg("soltar_intermedia", 3, start));
                legs.Add(new Leg("R_larga", 4.3, start, retry: true));
                legs.Add(new Leg("soltar_larga", 6, start));
            }
            else if (id == "T4")
            {
                // Orilla este: el foso separa al operador de S1. Preparación QA, no ruta continua.
                var bank = new Vector3(11.4f, 0, 30);
                foreach (string box in new[] { "C1", "C2", "C3", "C4", "C5" })
                {
                    if (box == "C4" || box == "C5")
                        legs.Add(new Leg("expulsar_seguro_" + box + "_gravedad", 1.5, new Vector3(11, 0, 30), box, AbilityKind.Gravity, fire: true));
                    legs.Add(new Leg("expulsar_seguro_" + box, 3, bank, box, fire: true));
                    // 'esperar' conserva la pose anterior por diseño; refugio sí recoloca al entrar.
                    legs.Add(new Leg("refugio_" + box, 5, start));
                }
            }
            else if (id == "T5")
            {
                legs.Add(new Leg("caida_antes_A", 4, pit));
                legs.Add(new Leg("recuperar_antes_A", 3, start));
                legs.Add(new Leg("A", 1.25, a, "A", interact: true));
                legs.Add(new Leg("refugio_A", 6.75, start));
                legs.Add(new Leg("CP1", 5, cp, jump: true));
                legs.Add(new Leg("caida_CP1", 4, pit));
                legs.Add(new Leg("recuperar_CP1", 4, cp));
                legs.Add(new Leg("captura", 4, CaptureFeet, "S1"));
                legs.Add(new Leg("recuperar_captura", 4, cp));
            }
            else
            {
                bool gravity = id == "T3";
                if (id == "T10")
                {
                    legs.Add(new Leg("salida_0", 1, exit));
                    legs.Add(new Leg("refugio_salida_0", 3, cp));
                    legs.Add(new Leg("A", 2, a, "A", interact: true));
                    legs.Add(new Leg("salida_1", 1, exit));
                    legs.Add(new Leg("refugio_salida_1", 3, cp));
                    legs.Add(new Leg("salida_abre_sin_jugador", 2, cp));
                }
                else
                {
                    // C1/C3 comparan el empuje ya apoyadas tras la restauración natural.
                    // El empuje flotante rozaba paredes y amplificaba diferencias de integración.
                    // La combinación simultánea se conserva en S1 y las dos cajas pesadas.
                    if (gravity) legs.Add(new Leg("C1_gravedad", 6, FirstBoxFeet, "C1", AbilityKind.Gravity, fire: true));
                    legs.Add(new Leg("C1", 3, FirstBoxFeet, "C1", fire: id != "T2"));
                    legs.Add(new Leg("rodeo_Z1", gravity ? 2 : 5, new Vector3(-8.5f, 0, 16)));
                    legs.Add(new Leg("Z2", 4, new Vector3(-8.5f, 0, 22)));
                    // La pared Muro_Cobertura ocupa z=21.7..22.3: disparar desde su lado norte.
                    if (id != "T2") legs.Add(new Leg("C2_impacto", 2, gravity ? ImpactRefuge : ImpactFiringFeet, "C2", fire: !gravity));
                    if (gravity)
                    {
                        // Ventana al sur de z=30 y línea al centro del foso. Dos impulsos evitan
                        // cruzar flotando también la orilla este antes de restaurarse la gravedad.
                        legs.Add(new Leg("S_gravedad", 1.5, new Vector3(-4.5f, 0, 29.25f), "S1", AbilityKind.Gravity, fire: true));
                        legs.Add(new Leg("S_empuje_vacio", 3, new Vector3(-4.5f, 0, 29.25f), "S1", fire: true, pulses: 2));
                        legs.Add(new Leg("C4_gravedad", 3, new Vector3(-5, 0, 22), "C4", AbilityKind.Gravity, fire: true));
                        legs.Add(new Leg("C4_empuje", 3, new Vector3(-5, 0, 22), "C4", fire: true));
                        legs.Add(new Leg("C5_gravedad", 3, new Vector3(7, 0, 5), "C5", AbilityKind.Gravity, fire: true));
                        legs.Add(new Leg("C5_empuje", 3, new Vector3(7, 0, 5), "C5", fire: true));
                    }
                    legs.Add(new Leg("rodeo_Z2", gravity ? 1 : 4, new Vector3(-9, 0, 33)));
                    if (id != "T2") legs.Add(new Leg("A", 2, a, "A", interact: true));
                    legs.Add(new Leg("CP1", 2, cp, jump: true));
                    // CP1 tiene suelo a y=1. Desde su borde este el rayo a C3 entra por
                    // el hueco x=-0.8..0.8; la pared sigue ocultando al jugador de S2.
                    var c3 = new Vector3(-8.5f, 1, 40.5f);
                    if (gravity) legs.Add(new Leg("C3_gravedad", 6, c3, "C3", AbilityKind.Gravity, fire: true));
                    legs.Add(new Leg("C3", 2, c3, "C3", fire: id != "T2"));
                    legs.Add(new Leg("rodeo_Z3", 1, cp));
                }
                // >= un ciclo completo de patrulla de S2 (33 m / 2.5 m/s + cuatro esperas).
                legs.Add(new Leg("B", 21, b, "B", interact: true));
                if (id == "T2")
                {
                    // El regreso anterior a (-9,0,38) atraía a S1 antes de poder pulsar E.
                    legs.Add(new Leg("refugio_antes_A", 4, cp));
                    // A desde el norte, protegido de S2 por Z2Z3_B (z=38); visita breve y retirada.
                    legs.Add(new Leg("A_despues_B", 4, new Vector3(-6, 0, 37.2f), "A", interact: true));
                    legs.Add(new Leg("volver_salida_este", 2, new Vector3(8.5f, 0, 42)));
                    legs.Add(new Leg("rodeo_este_norte", 2, new Vector3(8.5f, 0, 54)));
                }
                legs.Add(new Leg(id == "T2" ? "salida_evasion" : "salida", 5, exit));
                if (id == "T10")
                {
                    legs.Add(new Leg("acciones_tras_victoria", 2, exit, "C3", fire: true, interact: true, jump: true));
                    legs.Add(new Leg("R_tras_victoria", .2, exit, retry: true));
                    legs.Add(new Leg("soltar_victoria", 5, start));
                }
                if (id == "T12a") legs.Add(new Leg("ventana_completa", 60 - Sum(legs), exit));
            }
            return legs.ToArray();
        }

        private static double Sum(List<Leg> legs) { double sum = 0; foreach (var leg in legs) sum += leg.Seconds; return sum; }
        public static double Duration(string id) { double sum = 0; foreach (var leg in Plan(id)) sum += leg.Seconds; return sum; }
        // Presupuesto QA, no balance de IA: cubre el ciclo nominal de S1 (20 m / 2.5 + 4 esperas).
        public const double SentinelWaitLimit = 16;
        // Preparación de T1/T12a con teletransporte: hasta dos vueltas de S3 por ventana
        // (C1 y rodeo_Z1), en el refugio, sin modificar su patrulla.
        public const double Z1WaitLimit = 32;
        public static bool NeedsZ1Window(string scenario, string stage)
            => (scenario == "T1" || scenario == "T12a") && (stage == "C1" || stage == "rodeo_Z1");

        /// <summary>Sincroniza C1 para que S3 haya cruzado el centro hacia el este al
        /// disparar 2,2 s después de abrirse esta ventana.
        /// Evita que su cápsula golpee Caja_02 durante el vuelco natural (c12 Offline).
        /// La ventana posterior de rodeo_Z1 sigue protegiendo al operador.</summary>
        public static bool FirstBoxWindow(Vector3 position, Vector3 forward, Vector3 velocity, SentinelState state)
            => state == SentinelState.Patrol && SouthEastWindow(position, forward, velocity, state, -2.8f, -2.5f);

        /// <summary>S3 acaba de salir hacia el este por el tramo sur. El operador puede
        /// permanecer cinco segundos en (-8.5,0,16) antes de que vuelva el cono oeste.
        /// No basta la separación actual: la fila norte ya permite el derribo de c11.</summary>
        public static bool Z1Window(Vector3 position, Vector3 forward, Vector3 velocity, SentinelState state)
            => SouthEastWindow(position, forward, velocity, state, -4.8f, -4.5f);

        private static bool SouthEastWindow(Vector3 position, Vector3 forward, Vector3 velocity,
            SentinelState state, float minX, float maxX)
        {
            if (!float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z)
                || !float.IsFinite(forward.x) || !float.IsFinite(forward.y) || !float.IsFinite(forward.z)
                || !float.IsFinite(velocity.x) || !float.IsFinite(velocity.y) || !float.IsFinite(velocity.z)) return false;
            if (state == SentinelState.Neutralized) return true;
            forward.y = velocity.y = 0;
            return state == SentinelState.Patrol && Mathf.Abs(position.y) <= .2f
                && Mathf.Abs(position.z - 13.6f) <= .05f && position.x >= minX && position.x <= maxX
                && forward.normalized.x > .99f && velocity.x > .1f && velocity.normalized.x > .99f;
        }

        public static double WaitBudget(string id) => (id == "T4" ? 7 * SentinelWaitLimit : id == "T12c" ? 4 * SentinelWaitLimit : id == "T3" ? 2 * SentinelWaitLimit
            : id == "T1" || id == "T5" || id == "T12a" ? SentinelWaitLimit : 0)
            + (id == "T2" ? 3 * 21 : id == "T1" || id == "T3" || id == "T10" || id == "T12a" ? 21 : 0)
            + (id == "T1" || id == "T12a" ? 2 * Z1WaitLimit : 0);

        public static bool NeedsEvasionWindow(string stage) => stage == "A_despues_B" || stage == "salida_evasion";

        public static Vector3 ImpactRefuge => new Vector3(-10.5f, 0, 22);
        // Entre Pantalla_Centro (termina en z=9) y Umbral_Centro (empieza en z=10,5).
        public static Vector3 FirstBoxFeet => new Vector3(0, 0, 9.8f);
        public static Vector3 ImpactFiringFeet => new Vector3(-6, 0, 26.75f);
        // Montaje lateral QA: C3 del catálogo cruza hacia el este, sin atraer a S1 hacia el operador.
        public static Vector3 ImpactBoxCenter => new Vector3(-1.8f, .5f, 26.75f);

        public static Vector3 SafeExpulsionCenter(AbilityKind ability, float halfHeight)
            => new Vector3(ability == AbilityKind.Gravity ? 11 : 9.7f,
                halfHeight + .05f, ability == AbilityKind.Gravity ? 32 : 30);

        /// <summary>Geometría del montaje QA, sin raycasts ni dependencia de datos/IA de Unity.</summary>
        public static bool OutsideDetection(Vector3 sentinel, Vector3 forward, Vector3 feet,
            float range, float fieldOfView, float proximity)
        {
            Vector3 delta = feet - sentinel; delta.y = 0; forward.y = 0;
            if (delta.magnitude > range) return true;
            return delta.magnitude > proximity && forward.sqrMagnitude > .0001f
                && Vector3.Dot(forward.normalized, delta.normalized) < Mathf.Cos(fieldOfView * .5f * Mathf.Deg2Rad);
        }

        public static bool ImpactGeometry(Vector3 position, Vector3 forward, SentinelState state,
            Vector3 box, Vector3 firingFeet, Vector3 refuge, float range, float fieldOfView,
            float proximity, float patrolSpeed, float leadSeconds, float corridorRadius, float launchSpeed)
        {
            if (!float.IsFinite(position.x + position.y + position.z + forward.x + forward.y + forward.z
                + box.x + box.y + box.z + firingFeet.x + firingFeet.y + firingFeet.z + refuge.x + refuge.y + refuge.z
                + range + fieldOfView + proximity + patrolSpeed + leadSeconds + corridorRadius + launchSpeed)
                || range <= 0 || fieldOfView <= 0 || fieldOfView > 360 || proximity < 0) return false;
            if (state != SentinelState.Patrol || Math.Abs(position.x) > .15f || forward.z >= -.9f
                || patrolSpeed <= 0 || leadSeconds < 0 || corridorRadius <= 0 || launchSpeed <= 0) return false;
            forward.y = 0; forward.Normalize();
            Vector3 ray = box - firingFeet; ray.y = 0;
            // Tiro corto lateral. La pose antigua estaba dentro del cono y dependía de Chase.
            if (ray.magnitude < 3 || ray.magnitude > 6 || Math.Abs(box.x - ImpactBoxCenter.x) > .05f
                || Math.Abs(box.z - ImpactBoxCenter.z) > .05f) return false;
            ray.Normalize();
            if (ray.x < .98f || Math.Abs(ray.z) > .1f) return false;
            Vector3 predicted = position + forward * (patrolSpeed * leadSeconds);
            Vector3 toTarget = predicted - box; toTarget.y = 0;
            float along = Vector3.Dot(toTarget, ray);
            if (along < 1 || along > 3) return false;
            // Intercepción, no solo distancia al rayo en el instante de disparo. Exigir el
            // corredor durante todo el cruce entre velocidad inicial y la mitad de ella.
            // Es una guarda de montaje, no una simulación ni una tolerancia de impacto.
            float crossing = along / launchSpeed;
            Vector3 early = toTarget + forward * (patrolSpeed * crossing);
            Vector3 late = toTarget + forward * (patrolSpeed * crossing * 2);
            if (Math.Abs(early.x * ray.z - early.z * ray.x) > corridorRadius
                || Math.Abs(late.x * ray.z - late.z * ray.x) > corridorRadius) return false;
            // Operador y refugio fuera de alcance/cono/proximidad durante la preparación y el cruce.
            Vector3 end = predicted + forward * (patrolSpeed * crossing * 2);
            if (!OutsideDetection(position, forward, refuge, range, fieldOfView, proximity)
                || !OutsideDetection(end, forward, refuge, range, fieldOfView, proximity)
                || !OutsideDetection(position, forward, firingFeet, range, fieldOfView, proximity)
                || !OutsideDetection(end, forward, firingFeet, range, fieldOfView, proximity)) return false;
            foreach (Vector3 feet in new[] { refuge, firingFeet })
            {
                Vector3 offset = feet - position; offset.y = 0;
                float closest = Mathf.Clamp(Vector3.Dot(offset, forward), 0, patrolSpeed * (leadSeconds + crossing * 2));
                if ((offset - forward * closest).magnitude <= proximity) return false;
            }
            return true;
        }

        public static Vector3 PitFiringFeet(Vector3 sentinelPosition)
        {
            Vector3 towardPit = new Vector3(8, 0, 30) - sentinelPosition; towardPit.y = 0;
            Vector3 feet = sentinelPosition - towardPit.normalized * 4.5f; feet.y = 0;
            return feet;
        }

        /// <summary>F5-fix8: delante de S1 (ventana z 28..28,15), fuera de su cápsula (0,45 m) y de la del
        /// jugador de red (0,5 m + piel), a 1,05–1,21 m de S1: dentro del alcance de captura (1,2 m) o a menos de un
        /// tick de persecución de él en los extremos de la ventana. Antes (0, 0, 28) lo metía dentro
        /// de S1 y la despenetración, distinta por cápsula (D-041 p. 5), decidía el tiempo de la captura.</summary>
        public static readonly Vector3 CaptureFeet = new Vector3(0, 0, 26.95f);

        public static bool NeedsSentinelWindow(string stage) => stage == "C2_impacto"
            || stage == "S_gravedad" || stage == "S_empuje_vacio" || stage == "captura"
            || stage.StartsWith("expulsar_seguro_", StringComparison.Ordinal);

        /// <summary>Ventana del tramo de vuelta de S1, leída del mundo; nunca escribe su estado.</summary>
        public static bool SentinelWindow(string stage, Vector3 position, Vector3 forward, SentinelState state)
        {
            if (stage.StartsWith("expulsar_seguro_", StringComparison.Ordinal))
            {
                Vector3 feet = stage.EndsWith("_gravedad", StringComparison.Ordinal) ? new Vector3(11, 0, 30) : new Vector3(11.4f, 0, 30);
                Vector3 distance = position - feet; distance.y = 0;
                return state == SentinelState.Patrol && distance.magnitude >= 6.9f;
            }
            if (stage == "S_empuje_vacio")
                return state == SentinelState.Manipulated && position.x >= -.5f && position.x <= 4.5f
                    && position.z >= 28.5f && position.z <= 31;
            if (stage == "S_gravedad")
                return state == SentinelState.Patrol && Math.Abs(position.x) <= .15f
                    && position.z >= 29.9f && position.z <= 30.05f && forward.z < -.9f;
            return state == SentinelState.Patrol && Math.Abs(position.x) <= .15f
                && position.z >= 28 && position.z <= 28.15f && forward.z < -.9f;
        }
        // Corrección 3986d85: mismo épsilon a ambos lados para no duplicar flancos en 0,39999…
        public static bool Crossed(double before, double now, double at) => before + 1e-7 < at && now + 1e-7 >= at;
    }

    public sealed class EquivalenceInputSequence : IScriptedPlayerInput
    {
        public readonly string Scenario;
        public readonly EquivalenceSequence.Leg[] Legs;
        public EquivalenceDevicePrologue DevicePrologue { get; private set; }
        public bool PreparingDevice => DevicePrologue != null && !DevicePrologue.Ready;
        public void RequireDevicePrologue(bool? collector = null, LevelId level = LevelId.N1)
            => DevicePrologue = new EquivalenceDevicePrologue(collector ?? Scenario != "Quieto", level);
        public float Yaw, Pitch;
        public Vector2 Move;
        public bool RouteJump;
        public double Time { get; private set; }
        public double ElapsedTime => Time + _delay;
        public double WaitElapsed { get; private set; }
        public bool StageBlocked => (_gateIndex == Index && _gateState != "ready")
            || (_projecting && _gateIndex != Index && NeedsGate(Legs[Index]));
        public bool Navigating => StageBlocked && _gatePhase == "arrival" && _gateState == "waiting";
        public bool C3Approaching { get; private set; }
        public void AllowC3Approach(bool moving) => C3Approaching = moving;
        public bool Continuous { get; }
        public double ShotDelay => Continuous && Legs[Index].Name == "C3" ? .3 : Legs[Index].FireAt;
        // Duración de una pulsación QA; no cuenta como un segundo uso.
        public bool AbilityHeld => !PreparingDevice && Continuous && Failure == null && !Finished
            && _heldIndex == Index && _sampleTime < _heldUntil;
        public string Failure { get; private set; }
        public EquivalenceContinuousOutcome Outcome { get; } = new EquivalenceContinuousOutcome();
        public int Index { get; private set; }
        public bool Finished => Time >= _duration;
        private readonly double _duration;
        private double _epoch = double.NaN, _offset, _previous = -1;
        private int _heldIndex = -1;
        private double _sampleTime, _heldUntil;
        private ulong _tick, _jumps, _shots;
        private bool _sampled;
        private bool _routeJumpHeld;
        private int _gateIndex = -1;
        private string _gateState;
        private string _gatePhase;
        private int _arrivedIndex = -1;
        private int _departedIndex = -1;
        private double _waitingAt = double.NaN, _delay, _completedDelay, _epochDelay;
        private PlayerInputFrame _last;
        private bool _projecting;
        private int _aimIndex = -1;
        private double _aimStarted;

        private bool NeedsGate(EquivalenceSequence.Leg leg) => leg.Target == "B"
            || (!Continuous && EquivalenceSequence.NeedsZ1Window(Scenario, leg.Name))
            || EquivalenceSequence.NeedsEvasionWindow(leg.Name)
            || (EquivalenceSequence.NeedsSentinelWindow(leg.Name) && (leg.Name != "C2_impacto" || leg.Fire));

        /// <summary>Proyecta el reloj de emisión sin adelantar el estado observado del mundo.
        /// La época se fija con la primera entrada; las esperas solo las resuelve BeforeStep.</summary>
        public ClockProjection ProjectClock(in SimulationStep step) => new ClockProjection(this, step);

        public readonly struct ClockProjection : IDisposable
        {
            private readonly EquivalenceInputSequence _source;
            private readonly double _time, _wait, _delay;
            private readonly int _index;
            private readonly bool _projecting;
            public ClockProjection(EquivalenceInputSequence source, in SimulationStep step)
            {
                _source = source; _time = source.Time; _wait = source.WaitElapsed;
                _delay = source._delay; _index = source.Index; _projecting = source._projecting;
                source._projecting = true;
                source.Clock(step);
            }
            public void Dispose()
            {
                _source.Time = _time; _source.WaitElapsed = _wait; _source._delay = _delay;
                _source.Index = _index; _source._projecting = _projecting;
            }
        }

        public PlayerInputFrame SampleProjected(in SimulationStep step)
        {
            using (ProjectClock(step)) return Sample(step);
        }
        public EquivalenceInputSequence(string scenario, double quietSeconds = 120, bool continuous = false)
        {
            Continuous = continuous && scenario == "T1";
            Scenario = scenario; Legs = scenario == "Quieto"
                ? new[] { new EquivalenceSequence.Leg("observador", quietSeconds, new Vector3(2, 0, 3)) }
                : EquivalenceSequence.Plan(scenario);
            if (Continuous)
                for (int i = 0; i < Legs.Length; ++i)
                {
                    var leg = Legs[i];
                    // La espera a S2 se resuelve ANTES del recorrido. Tras llegar, E y retirada;
                    // permanecer 21 s ante B con S2 vivo no es parte de T1.
                    if (leg.Name == "B")
                        Legs[i] = new EquivalenceSequence.Leg(leg.Name, 2, leg.Feet, leg.Target,
                            leg.Ability, leg.Fire, leg.Interact, leg.Retry, leg.Jump, leg.Pulses);
                }
            foreach (var leg in Legs) _duration += leg.Seconds;
        }

        public void ResumeAt(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            _offset = seconds; _epoch = double.NaN; _sampled = false; _previous = seconds;
            _waitingAt = double.NaN; _completedDelay = _epochDelay = _delay;
            _gateIndex = _arrivedIndex = _departedIndex = -1; _gateState = _gatePhase = Failure = null;
            _heldIndex = -1; C3Approaching = false;
            _aimIndex = -1;
        }

        public void ResumeAfterRestart()
        {
            double end = 0;
            for (int i = 0; i <= Index; ++i) end += Legs[i].Seconds;
            ResumeAt(Legs[Index].Retry ? end + 1e-5 : Time + .02);
            if (DevicePrologue != null) RequireDevicePrologue(DevicePrologue.Collector, DevicePrologue.Level);
        }

        public double Clock(in SimulationStep step)
        {
            if (PreparingDevice) return _offset;
            if (double.IsNaN(_epoch)) _epoch = step.Time;
            if (!double.IsNaN(_waitingAt))
            {
                WaitElapsed = Math.Max(0, step.Time - _waitingAt);
                _delay = _completedDelay + WaitElapsed;
            }
            Time = _offset + Math.Max(0, step.Time - _epoch) - (_delay - _epochDelay);
            double end = Legs[0].Seconds; Index = 0;
            while (Index < Legs.Length - 1 && Time + 1e-7 >= end) end += Legs[++Index].Seconds;
            return end - Legs[Index].Seconds;
        }

        /// <summary>Pausa solo el reloj del guion. Devuelve una transición para CSV; un timeout bloquea la acción.</summary>
        public string ObserveSentinelWindow(in SimulationStep step, bool ready, double limit = EquivalenceSequence.SentinelWaitLimit)
            => ObserveGate(step, ready, limit, "sentinel");

        public string ObserveArrival(in SimulationStep step, bool ready)
        {
            Clock(step);
            if (_arrivedIndex == Index) return null;
            string transition = ObserveGate(step, ready, EquivalenceContinuousRoute.TravelLimit, "arrival");
            if (transition == "ready") _arrivedIndex = Index;
            if (transition == "timeout") Fail("timeout_recorrido:" + Legs[Index].Name);
            return transition;
        }

        public string ObserveRouteWindow(in SimulationStep step, bool ready, double limit)
            => ObserveGate(step, ready, limit, "route_window");

        /// <summary>Revalidar C3 hasta emitir su único flanco. Una oclusión nueva cierra la
        /// ventana sin consumir el disparo ni reiniciar el plazo total de preparación.</summary>
        public string ObserveC3Aim(in SimulationStep step, bool ready, double limit = 21)
        {
            Clock(step);
            if (_aimIndex != Index) { _aimIndex = Index; _aimStarted = step.Time; }
            if (step.Time - _aimStarted + 1e-7 >= limit)
            { Fail("timeout_tiro_continuo:C3"); return "timeout"; }
            if (!ready && _gateIndex == Index && _gatePhase == "route_window" && _gateState == "ready")
            {
                _gateState = "waiting"; _waitingAt = step.Time; _completedDelay = _delay;
                _sampled = false;
                return "waiting";
            }
            // El plazo es absoluto desde la primera observación, incluso tras varias reaperturas.
            return ObserveRouteWindow(step, ready, double.PositiveInfinity);
        }

        public bool Departed => _departedIndex == Index;
        public string ObserveDeparture(in SimulationStep step, bool ready, double limit = EquivalenceSequence.SentinelWaitLimit)
        {
            Clock(step);
            if (Departed) return null;
            string transition = ObserveGate(step, ready, limit, "departure");
            if (transition == "ready") _departedIndex = Index;
            if (transition == "timeout") Fail("timeout_aproximacion:" + Legs[Index].Name);
            return transition;
        }

        public void Fail(string reason) { if (Failure == null) Failure = reason; Move = Vector2.zero; _sampled = false; }

        private string ObserveGate(in SimulationStep step, bool ready, double limit, string phase)
        {
            Clock(step);
            if (_gateIndex != Index || _gatePhase != phase)
            {
                _gatePhase = phase;
                _gateIndex = Index; _gateState = "waiting"; WaitElapsed = 0;
                _waitingAt = step.Time; _completedDelay = _delay;
                // Registrar primero waiting, incluso si la primera muestra ya cumple la condición.
                return "waiting";
            }
            if (_gateState != "waiting") return null;
            string result = WaitElapsed + 1e-7 >= limit ? "timeout" : ready ? "ready" : null;
            if (result == null) return null;
            _gateState = result; _waitingAt = double.NaN; _completedDelay = _delay;
            return result;
        }

        public PlayerInputFrame Sample(in SimulationStep step)
        {
            if (PreparingDevice)
                return new PlayerInputFrame(Failure == null ? Move : Vector2.zero, Yaw, Pitch, false,
                    false, _jumps, abilitySequence: _shots,
                    interactHeld: Failure == null && DevicePrologue.Interact);
            if (_sampled && _tick == step.Tick) return _last;
            double begin = Clock(step);
            var leg = Legs[Index];
            bool fire = false;
            if (Failure == null && !Finished && !StageBlocked && leg.Fire)
                for (int pulse = 0; pulse < leg.Pulses; ++pulse)
                    if (EquivalenceSequence.Crossed(_previous, Time, begin + ShotDelay + pulse * .8))
                        fire = true;
            bool jump = !Continuous && Failure == null && !Finished && !StageBlocked && leg.Jump && EquivalenceSequence.Crossed(_previous, Time, begin + .4);
            bool routeJump = Continuous && Navigating && RouteJump && Failure == null && !Finished;
            jump |= routeJump && !_routeJumpHeld;
            _routeJumpHeld = routeJump;
            if (fire) ++_shots;
            _sampleTime = step.Time;
            if (fire && Continuous && (leg.Name == "C2_impacto" || leg.Name == "C3"))
            { _heldIndex = Index; _heldUntil = step.Time + .25; }
            if (jump) ++_jumps;
            bool active = Failure == null && !Finished;
            _last = new PlayerInputFrame(!active || (StageBlocked && !Navigating && !C3Approaching) ? Vector2.zero : Move, Yaw, Pitch, false, jump, _jumps,
                fire, _shots, leg.Ability, active && !StageBlocked && leg.Interact, active && !StageBlocked && leg.Retry);
            // Un lote puede cruzar la entrada de una etapa aún no preparada. No consumir su
            // umbral de disparo mientras espera: al abrirse la ventana sigue pendiente un flanco.
            _previous = Continuous && leg.Name == "C3" && StageBlocked ? Math.Min(Time, begin + ShotDelay - 1e-6)
                : _projecting && StageBlocked ? begin : Time;
            _tick = step.Tick; _sampled = true;
            return _last;
        }
    }
}
