using System;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Gameplay
{
    /// <summary>Marca explícita fuera de las dos composiciones. Ausencia = contenido anterior; D058 sin SO falla cerrado.</summary>
    [DisallowMultipleComponent]
    public sealed class CampaignFeatureSceneConfig : MonoBehaviour, ICampaignFeatureDiagnostics
    {
        [SerializeField] private CampaignRuleset _ruleset = CampaignRuleset.D058;
        [SerializeField] private CampaignFeatureData _data;
        private CampaignFeatureProfile _profile;
        private object _owner;
        private static ulong _lastWorldEpoch;
        public CampaignFeatureProfile Profile => isActiveAndEnabled ? _profile ?? (_profile = ReadProfile())
            : throw new ArgumentException("La configuración explícita de campaña está desactivada.");
        public CampaignRuntimePorts Runtime { get; private set; }
        public string Diagnostic { get; private set; } = "";
        public event Action<string> CompatibilityRejected;
        private CampaignFeatureProfile ReadProfile()
        {
            if (!isActiveAndEnabled) throw new ArgumentException("La configuración explícita de campaña está desactivada.");
            if (_ruleset == CampaignRuleset.Legacy) return CampaignFeatureProfile.Legacy;
            if (_ruleset != CampaignRuleset.D058 || !_data)
                throw new ArgumentException("La escena D-058 necesita CampaignFeatureData.");
            var result = _data.CreateProfile();
            if (result.Ruleset != _ruleset) throw new ArgumentException("La escena D-058 tiene un perfil antiguo.");
            return result;
        }
        public CampaignRuntimePorts BindAuthority(object owner, ulong runId = 0, ulong epoch = 0)
        {
            CheckOwner(owner);
            if (Runtime == null)
            {
                if (runId == 0) { do { runId = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0); } while (runId == 0); }
                _lastWorldEpoch = checked(Math.Max(_lastWorldEpoch, epoch) + 1);
                Runtime = new CampaignRuntimePorts(Profile, runId, _lastWorldEpoch);
            }
            _owner = owner; return Runtime;
        }
        public void ObserveReplica(object owner, CampaignRuleset ruleset, ulong signature, ulong runId, ulong epoch)
        {
            CheckOwner(owner);
            if (!Profile.Matches(ruleset, signature) || runId == 0 || epoch == 0)
                throw new ArgumentException("Contenido de campaña incompatible. Usa la misma versión que el anfitrión.");
            _owner = owner;
            if (Runtime == null || Runtime.RunId != runId)
            { Runtime?.Close(); Runtime = new CampaignRuntimePorts(Profile, runId, epoch); }
            else if (epoch > Runtime.WorldEpoch)
            { Runtime.InvalidateWorld(epoch); Runtime.ResumeAfterRestore(); }
            else if (epoch < Runtime.WorldEpoch) throw new ArgumentException("Foto de campaña obsoleta.");
        }
        private void CheckOwner(object owner)
        {
            if (owner == null || (_owner != null && !ReferenceEquals(owner, _owner)))
                throw new InvalidOperationException("El perfil de campaña ya tiene otro escritor.");
        }
        public void Reject(string diagnostic)
        { Diagnostic = diagnostic; Runtime?.Close(); CompatibilityRejected?.Invoke(diagnostic); }
        public void Release(object owner)
        {
            if (!ReferenceEquals(owner, _owner)) return;
            if (Runtime != null) _lastWorldEpoch = Math.Max(_lastWorldEpoch, Runtime.WorldEpoch);
            Runtime?.Close(); Runtime = null; _owner = null;
        }
        private void OnDestroy() => Release(_owner);
        public static bool TryResolve(Scene scene, out CampaignFeatureSceneConfig config,
            out CampaignFeatureProfile profile, out string diagnostic)
        {
            config = null; profile = CampaignFeatureProfile.Legacy; diagnostic = "";
            try
            {
                // Incluir desactivados para que ocultar una marca D058 no convierta la escena en Legacy.
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var item in root.GetComponentsInChildren<CampaignFeatureSceneConfig>(true))
                    {
                        if (config) throw new ArgumentException("Debe existir un solo perfil de campaña por escena.");
                        config = item;
                    }
                if (config) profile = config.Profile;
                return true;
            }
            catch (Exception error) when (error is ArgumentException || error is InvalidOperationException)
            { diagnostic = error.Message; config?.Reject(diagnostic); return false; }
        }
    }
}
