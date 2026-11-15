using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Entrada QA del banco, sin física ni reglas. Los guiones de ciclo arrancan sin compañero.</summary>
    public sealed class MagnetismQaSequence : IScriptedPlayerInput
    {
        public readonly bool Host;
        public string Script { get; }
        public bool RequiresPeer => Script == "banco-host" || Script == "banco-cliente";
        public bool CanArm(int players) => Armed || !RequiresPeer || players >= 2;
        public bool PendingFixture => Script == "banco-host-pendientes";
        public bool PeerPresent { get; set; }
        public double PeerJoinedAt { get; private set; } = double.NaN;
        public double PeerLeftAt { get; private set; } = double.NaN;
        public double SincePeerJoined => double.IsNaN(PeerJoinedAt) ? -1 : Time - PeerJoinedAt;
        public double SincePeerLeft => double.IsNaN(PeerLeftAt) ? -1 : Time - PeerLeftAt;
        public bool Armed;
        public Vector2 Approach;
        public double Time { get; private set; }
        private double _start = double.NaN, _previous = -1;
        private ulong _tick, _shots;
        private bool _sampled, _sessionActionTaken;
        private PlayerInputFrame _last;
        private double _previousJoined = -1, _previousLeft = -1;
        private bool _hadPeer;
        public static bool IsScript(string script) => script == "banco-host" || script == "banco-cliente"
            || script == "banco-host-solo" || script == "banco-cliente-tardio"
            || script == "banco-host-desconexion" || script == "banco-cliente-observador"
            || script == "banco-host-pendientes";
        public MagnetismQaSequence(string script)
        {
            if (!IsScript(script)) throw new ArgumentException("Guion automag desconocido.");
            Script = script;
            Host = script.StartsWith("banco-host", StringComparison.Ordinal);
        }
        public PlayerInputFrame Sample(in SimulationStep step)
        {
            if (!Armed) return new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0);
            if (_sampled && _tick == step.Tick) return _last;
            if (double.IsNaN(_start)) _start = step.Time;
            Time = Math.Max(0, step.Time - _start);
            if (PeerPresent && double.IsNaN(PeerJoinedAt)) PeerJoinedAt = Time;
            if (_hadPeer && !PeerPresent && double.IsNaN(PeerLeftAt)) PeerLeftAt = Time;
            _hadPeer |= PeerPresent;
            if (!RequiresPeer) return SampleSession(step);
            bool fire = Host ? Cross(10) || Cross(12) : Cross(4);
            bool remove = Host && Cross(14), reset = Host && Cross(17);
            if (fire) ++_shots;
            float yaw = Host ? 23.629f : -33.690f, pitch = Host ? 5.56f : 6.96f; // cliente (5;1,6;-14) → caja preparada (0;0,5;-6,5)
            if (Host && Time >= 11) { yaw = 10.244f; pitch = 7.43f; }
            if (Host && Time >= 13) { yaw = -71.565f; pitch = 10.743f; }
            if (Host && Time < 3) { yaw = 0; pitch = 0; }
            _last = new PlayerInputFrame(Host && Time < 3 ? Approach : Vector2.zero, yaw, pitch,
                false, false, 0, fire, _shots, AbilityKind.Magnetism,
                magneticPolarity: Time < 3 ? MagneticPolarity.Positive : MagneticPolarity.Negative,
                magnetismRemovePressed: remove, magnetismResetPressed: reset);
            _previous = Time; _tick = step.Tick; _sampled = true;
            return _last;
        }
        private PlayerInputFrame SampleSession(in SimulationStep step)
        {
            bool fire = Host && (Cross(4) || (!PendingFixture && Cross(10)));
            bool remove = Script == "banco-cliente-tardio" && Cross(8);
            bool reset = PendingFixture && Cross(16);
            double cleanup = Script == "banco-host-desconexion" ? SincePeerLeft : SincePeerJoined;
            double previous = Script == "banco-host-desconexion" ? _previousLeft : _previousJoined;
            if (Host && !PendingFixture)
            {
                // Nunca limpiar antes de que el cliente haya observado/actuado o abandonado la sesión.
                remove |= EquivalenceSequence.Crossed(previous, cleanup, Script == "banco-host-desconexion" ? 6 : 18);
                reset |= EquivalenceSequence.Crossed(previous, cleanup, Script == "banco-host-desconexion" ? 10 : 22);
            }
            if (fire) ++_shots;
            float yaw = Host ? -40.601f : 10.620f, pitch = Host ? 13.420f : 5.962f;
            if (Host && Time >= 9) { yaw = 23.629f; pitch = 5.56f; }
            if (Host && cleanup >= 0) { yaw = -71.565f; pitch = 10.743f; }
            // Con llegada temprana, los tiros de preparación mantienen su objetivo original.
            if (Host && Time < 11 && fire)
            { yaw = Time < 9 ? -40.601f : 23.629f; pitch = Time < 9 ? 13.420f : 5.56f; }
            bool moving = Time < 3;
            if (moving) { yaw = 0; pitch = 0; }
            _last = new PlayerInputFrame(moving ? Approach : Vector2.zero, yaw, pitch, false, false, 0,
                fire, _shots, AbilityKind.Magnetism,
                magneticPolarity: Host && Time < 9 ? MagneticPolarity.Negative : MagneticPolarity.Positive,
                magnetismRemovePressed: remove, magnetismResetPressed: reset);
            _previous = Time; _previousJoined = SincePeerJoined; _previousLeft = SincePeerLeft;
            _tick = step.Tick; _sampled = true;
            return _last;
        }
        private bool Cross(double at) => EquivalenceSequence.Crossed(_previous, Time, at);
        public bool TakeSessionAction(MagnetismQaOptions options, out bool newSession)
        {
            newSession = false;
            double? at = options?.QuitAfter ?? options?.NewSessionAfter;
            if (!Armed || !_sampled || _sessionActionTaken || !at.HasValue || Time < at.Value) return false;
            _sessionActionTaken = true;
            newSession = options.NewSessionAfter.HasValue;
            return true;
        }
    }
}
