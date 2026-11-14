using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Fracture.QA
{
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
        public void Dispose() => _writer.Dispose();
    }
}
