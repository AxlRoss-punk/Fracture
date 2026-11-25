using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Fracture.QaTools
{
    // Solo transporte textual del arnés PowerShell. No referencia ni se incluye en el Player.
    public static class N2QaTrace
    {
        public sealed class Batch
        {
            public long Offset;
            public string[] Lines;
        }

        public static Batch Read(string path, string eventName, ulong fromTick, int id, long offset)
        {
            byte[] bytes;
            int read = 0;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete))
            {
                long length = stream.Length - offset;
                if (length <= 0) return new Batch { Offset = offset, Lines = new string[0] };
                if (length > int.MaxValue) throw new IOException("JSONL demasiado grande para una lectura QA.");
                stream.Position = offset;
                bytes = new byte[(int)length];
                while (read < bytes.Length)
                {
                    int count = stream.Read(bytes, read, bytes.Length - read);
                    if (count == 0) break;
                    read += count;
                }
            }
            int last = read == 0 ? -1 : Array.LastIndexOf(bytes, (byte)10, read - 1);
            if (last < 0) return new Batch { Offset = offset, Lines = new string[0] };
            // Solo decodificar hasta el ultimo LF; ni el JSON ni un caracter UTF8 parcial se consumen.
            string raw = Encoding.UTF8.GetString(bytes, 0, last);
            if (offset == 0 && raw.Length > 0 && raw[0] == '\uFEFF') raw = raw.Substring(1);
            string needle = string.IsNullOrEmpty(eventName) ? null : "\"eventName\":\"" + eventName + "\"";
            var lines = new List<string>();
            int start = 0;
            while (start < raw.Length)
            {
                int end = raw.IndexOf('\n', start);
                if (end < 0) end = raw.Length;
                int count = end - start;
                ulong value;
                // JsonUtility publica los metadatos antes de bodies/sentinels. El filtro solo
                // evita deserializar; PowerShell revalida tick/id y denuncia JSON seleccionado corrupto.
                if ((needle == null || raw.IndexOf(needle, start, count, StringComparison.Ordinal) >= 0)
                    && (fromTick == 0 || !Number(raw, start, count, "\"tick\":", out value) || value >= fromTick)
                    && (id < 0 || !Number(raw, start, count, "\"id\":", out value) || value == (ulong)id))
                {
                    string line = raw.Substring(start, count).Trim();
                    if (line.Length != 0) lines.Add(line);
                }
                start = end + 1;
            }
            return new Batch { Offset = offset + last + 1, Lines = lines.ToArray() };
        }

        private static bool Number(string raw, int start, int count, string key, out ulong value)
        {
            value = 0;
            int at = raw.IndexOf(key, start, count, StringComparison.Ordinal);
            if (at < 0) return false;
            int end = start + count;
            at += key.Length;
            while (at < end && char.IsWhiteSpace(raw[at])) ++at;
            int first = at;
            while (at < end && raw[at] >= '0' && raw[at] <= '9')
            {
                uint digit = (uint)(raw[at] - '0');
                if (value > (ulong.MaxValue - digit) / 10) return false;
                value = value * 10 + digit;
                ++at;
            }
            return at > first;
        }
    }
}
