using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Fracture.QA
{
    /// <summary>Tiempo de observación: solo avanza al simular, nunca al recoger inputs futuros.
    /// Las filas de entrada conservan su propio tick; t indica cuándo se observaron.
    /// La recarga abre otra época sin contar el tiempo de carga como simulación.</summary>
    public sealed class EquivalenceObservationClock
    {
        public double Time { get; private set; }
        private double _previous;
        private int _epoch = -1;

        public void Observe(int epoch, in Fracture.Contracts.SimulationStep step, bool measuring = true)
        {
            if (_epoch != epoch) { _epoch = epoch; _previous = step.Time; return; }
            if (step.Time <= _previous) return;
            if (measuring) Time += step.Time - _previous;
            _previous = step.Time;
        }
    }

    /// <summary>CSV de campaña v1. Buffer de disco; sin Debug.Log por frame. No sobrescribe evidencia.</summary>
    public sealed class EquivalenceCsv : IDisposable
    {
        public const string Header = "schema,run,scenario,peer,role,scene,seq,epoch,t,tick,dt,type,event,actor,target,value,x,y,z,detail";
        private readonly TextWriter _writer;
        private readonly string _run, _scenario, _peer, _role, _scene;
        private long _sequence;
        public static string N(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
            return value.ToString("G17", CultureInfo.InvariantCulture);
        }
        public static string Escape(string value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";

        public EquivalenceCsv(string path, string run, string scenario, string peer, string role, string scene)
            : this(new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read),
                new UTF8Encoding(false), 65536), run, scenario, peer, role, scene) { }

        public EquivalenceCsv(TextWriter writer, string run, string scenario, string peer, string role, string scene)
        {
            if (role != "Offline" && role != "Host" && role != "Cliente") throw new ArgumentException("Rol QA inválido", nameof(role));
            _writer = writer ?? throw new ArgumentNullException(nameof(writer));
            _run = run; _scenario = scenario; _peer = peer; _role = role; _scene = scene;
            _writer.WriteLine(Header);
        }

        public void Row(int epoch, double time, ulong tick, double dt, string type, string name,
            string actor = "", string target = "", string value = "", double x = 0, double y = 0, double z = 0, string detail = "")
        {
            string[] fields = { "1", _run, _scenario, _peer, _role, _scene, (++_sequence).ToString(CultureInfo.InvariantCulture),
                epoch.ToString(CultureInfo.InvariantCulture), N(time), tick.ToString(CultureInfo.InvariantCulture), N(dt),
                type, name, actor, target, value, N(x), N(y), N(z), detail };
            for (int i = 0; i < fields.Length; ++i) { if (i != 0) _writer.Write(','); _writer.Write(Escape(fields[i])); }
            _writer.WriteLine();
        }
        public void Flush() => _writer.Flush();

        /// <summary>Confirmación del host separada del snapshot local gravity. Tanto t como tick
        /// conservan la observación; el tick autoritativo pertenece únicamente a detail.</summary>
        public void RelayedGravity(int epoch, double observedTime, in Fracture.Contracts.SimulationStep observed,
            in QaObservationMessage message, ulong arrival)
        {
            if (message.Name != "gravity_confirmed" || message.SourceTick < 0)
                throw new ArgumentException("Se requiere confirmación autoritativa de gravedad.", nameof(message));
            Row(epoch, observedTime, observed.Tick, observed.DeltaTime, "event", "gravity_confirmed",
                target: message.Target, value: message.Value, x: message.Position.x, y: message.Position.y, z: message.Position.z,
                detail: message.Detail + ";relay=host;source_tick=" + message.SourceTick
                    + ";source_seq=" + message.Sequence + ";observation_tick=" + observed.Tick + ";arrival_tick=" + arrival);
        }
        public void Dispose() => _writer.Dispose();
    }
}
