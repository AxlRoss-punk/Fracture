using System;
using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Missions;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    internal static class CampaignTestObjects
    {
        public const string N1Path = "Assets/00_Scenes/Campana/N1_Experimento.unity";
        public const string N2Path = "Assets/00_Scenes/Campana/N2_CampoMagnetico.unity";
        public const string N3Path = "Assets/00_Scenes/Campana/N3_AccesoNucleo.unity";

        public static CampaignData Catalog()
        {
            var data = ScriptableObject.CreateInstance<CampaignData>();
            Set(data, "_levels", new List<CampaignLevelConfig>
            {
                new CampaignLevelConfig(LevelId.N1, "El Experimento", N1Path),
                new CampaignLevelConfig(LevelId.N2, "Campo Magnético", N2Path),
                new CampaignLevelConfig(LevelId.N3, "Acceso al Núcleo", N3Path, final: true)
            });
            return data;
        }

        public static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        public static CampaignLaunchContext Context(LevelId level = LevelId.N1, bool writes = true,
            ulong epoch = 1, ulong operation = 0)
            => new CampaignLaunchContext(Guid.NewGuid(), "fracture", level, epoch, operation, writes);
        public static SimulationStep Step(ulong tick, double time) => new SimulationStep(tick, 0.02f, time);
    }

    internal sealed class CampaignMemoryStore : ICampaignProgressStore
    {
        public string Value = string.Empty;
        public int Writes, Saves;
        public bool FailRead, FailWrite, FailSave;
        public string Read() { if (FailRead) throw new InvalidOperationException(); return Value; }
        public void Write(string value)
        { ++Writes; if (FailWrite) throw new InvalidOperationException(); Value = value; }
        public void Save() { ++Saves; if (FailSave) throw new InvalidOperationException(); }
    }

    internal sealed class CampaignLoaderDouble : ICampaignSceneLoader
    {
        public readonly HashSet<string> Missing = new HashSet<string>();
        public readonly List<Action<bool>> Completions = new List<Action<bool>>();
        public int Loads;
        public string LastPath;
        public bool CanLoad(string path) => !string.IsNullOrEmpty(path) && !Missing.Contains(path);
        public void Load(string path, Action<bool> completed)
        { ++Loads; LastPath = path; Completions.Add(completed); }
    }
}
