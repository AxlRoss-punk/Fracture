using System;
using System.IO;
using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>Backend PC: temporal en el mismo directorio, Flush(true), lectura verificada y publicación
    /// mediante rename/replace. Nunca hace delete+move del destino. Un fallo conserva el otro slot.
    /// La composición proporciona un directorio dedicado dentro de persistentDataPath; no usa PlayerPrefs.</summary>
    public sealed class CampaignFileSlotStorage : ICampaignSaveSlotStorage, ICampaignSaveSlotArchive
    {
        private readonly string _directory;
        public CampaignFileSlotStorage(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException("Directorio de guardado ausente.");
            _directory = Path.GetFullPath(directory);
        }
        public byte[] Read(string key)
        {
            string path = SlotPath(key);
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    // No cargar un archivo arbitrariamente grande en memoria, pero conservar la cabecera futura.
                    int size = (int)Math.Min(stream.Length, CampaignSaveCodec.MaxRecordBytes + 1L);
                    var bytes = new byte[size]; int offset = 0;
                    while (offset < size)
                    {
                        int read = stream.Read(bytes, offset, size - offset);
                        if (read == 0) throw new EndOfStreamException();
                        offset += read;
                    }
                    return bytes;
                }
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }
        public void WriteAtomic(string key, byte[] bytes)
        {
            if (CampaignSaveCodec.Decode(bytes, out _) != CampaignSaveReadStatus.Valid)
                throw new ArgumentException("No publicar un registro inválido.");
            string target = SlotPath(key);
            Directory.CreateDirectory(_directory);
            string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length); stream.Flush(true);
                }
                byte[] staged = File.ReadAllBytes(temporary);
                if (staged.Length != bytes.Length) throw new IOException("Escritura temporal incompleta.");
                for (int i = 0; i < bytes.Length; ++i)
                    if (staged[i] != bytes[i]) throw new IOException("Verificación temporal fallida.");
                if (File.Exists(target)) File.Replace(temporary, target, null);
                else File.Move(temporary, target);
            }
            finally
            {
                // Limpiar solo el temporal propio. Nunca ocultar un fallo de persistencia por un fallo de limpieza.
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
        /// <summary>Nunca borra: renombra el registro a un respaldo .bak con fecha junto al original.</summary>
        public void Archive(string key)
        {
            string path = SlotPath(key);
            if (!File.Exists(path)) return;
            string backup = path + ".descartado-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".bak";
            File.Move(path, backup);
        }
        private string SlotPath(string key)
        {
            if (string.IsNullOrWhiteSpace(key) || !key.StartsWith(CampaignSaveStore.DefaultPrefix, StringComparison.Ordinal))
                throw new ArgumentException("Clave fuera del almacén v2.");
            foreach (char c in key)
                if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9')
                    && c != '.' && c != '_' && c != '-') throw new ArgumentException("Clave de archivo inválida.");
            return Path.Combine(_directory, key + ".bin");
        }
    }
}
