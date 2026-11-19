using System;
using System.IO;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Formato QA versionado e independiente del weaving de Fusion. Nunca contiene comandos.</summary>
    public readonly struct QaObservationMessage
    {
        public const int Magic = 0x46514131, Version = 1, MaxBytes = 16384;
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        public readonly string Name, Actor, Target, Value, Detail;
        public readonly Vector3 Position;
        public readonly int SourceTick, Sequence;
        public static bool IsAuthorityEvent(string name) => name == "ability_result" || name == "ability_used"
            || name == "neutralized" || name == "neutralized_cause" || name == "downed_cause"
            || name == "checkpoint" || name == "recovered" || name == "respawn_checkpoint" || name == "retry"
            || name == "qa_teleport" || name == "qa_body_place" || name == "sentinel_transition" || name == "stage_wait"
            || name == "objective_confirmed" || name == "victory_confirmed" || name == "stage"
            || name == "route_wait" || name == "route_window" || name == "route_departure"
            || name == "gravity_confirmed" || name == "downed_confirmed" || name == "restart_confirmed" || name == "qa_clock";
        public static int EventTick(string detail, int fallback)
        {
            foreach (string field in (detail ?? "").Split(';'))
                if (field.StartsWith("source_tick=", StringComparison.Ordinal)
                    && int.TryParse(field.Substring(12), NumberStyles.None, CultureInfo.InvariantCulture, out int tick)) return tick;
            return fallback;
        }
        public QaObservationMessage(string name, string actor, string target, string value, Vector3 position,
            string detail, int sourceTick, int sequence)
        { Name = name; Actor = actor; Target = target; Value = value; Position = position;
            Detail = detail; SourceTick = sourceTick; Sequence = sequence; }

        public byte[] Encode()
        {
            if (SourceTick < 0 || Sequence <= 0 || string.IsNullOrEmpty(Name)
                || !float.IsFinite(Position.x) || !float.IsFinite(Position.y) || !float.IsFinite(Position.z))
                throw new ArgumentException("Observación QA inválida.");
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Utf8))
            {
                writer.Write(Magic); writer.Write(Version); writer.Write(SourceTick); writer.Write(Sequence);
                writer.Write(Position.x); writer.Write(Position.y); writer.Write(Position.z);
                foreach (string field in new[] { Name, Actor, Target, Value, Detail })
                {
                    byte[] bytes = Utf8.GetBytes(field ?? "");
                    if (bytes.Length > MaxBytes) throw new ArgumentException("Campo QA demasiado largo.");
                    writer.Write(bytes.Length); writer.Write(bytes);
                }
                if (stream.Length > MaxBytes) throw new ArgumentException("Observación QA demasiado larga.");
                return stream.ToArray();
            }
        }

        public static bool TryDecode(ReadOnlySpan<byte> data, out QaObservationMessage message)
        {
            message = default;
            if (data.Length < 48 || data.Length > MaxBytes) return false;
            try
            {
                using (var stream = new MemoryStream(data.ToArray(), false))
                using (var reader = new BinaryReader(stream, Utf8))
                {
                    if (reader.ReadInt32() != Magic || reader.ReadInt32() != Version) return false;
                    int tick = reader.ReadInt32(), seq = reader.ReadInt32();
                    var pos = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    var fields = new string[5];
                    for (int i = 0; i < fields.Length; ++i)
                    {
                        int length = reader.ReadInt32();
                        if (length < 0 || length > stream.Length - stream.Position) return false;
                        fields[i] = Utf8.GetString(reader.ReadBytes(length));
                    }
                    if (stream.Position != stream.Length || tick < 0 || seq <= 0 || fields[0].Length == 0
                        || !float.IsFinite(pos.x) || !float.IsFinite(pos.y) || !float.IsFinite(pos.z)) return false;
                    message = new QaObservationMessage(fields[0], fields[1], fields[2], fields[3], pos, fields[4], tick, seq);
                    return true;
                }
            }
            catch (Exception error) when (error is IOException || error is DecoderFallbackException) { return false; }
        }
    }
}
