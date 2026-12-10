using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.UI
{
    /// <summary>
    /// D-069: música de fondo y ambiente por nivel (clips generados con fal.ai en Resources/Audio).
    /// Presentación local pura: no toca reglas ni estado replicado, así que sirve igual en 1P y en
    /// cooperativo Fusion (ambos cargan escenas con LoadSceneMode.Single). Si falta un clip, ese canal calla.
    /// </summary>
    public static class SceneAmbience
    {
        public const string MusicClip = "Audio/Music/MUS_Fondo";
        public static float MusicVolume { get; set; } = 0.22f;
        public static float AmbientVolume { get; set; } = 0.35f;

        private static AudioSource _music;
        private static AudioSource _ambient;

        /// <summary>Ruta en Resources del ambiente de una escena; null fuera de N1–N3 (menú, salas de prueba).</summary>
        public static string AmbientFor(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return null;
            if (sceneName.StartsWith("N1_")) return "Audio/Ambient/AMB_N1";
            if (sceneName.StartsWith("N2_")) return "Audio/Ambient/AMB_N2";
            if (sceneName.StartsWith("N3_")) return "Audio/Ambient/AMB_N3";
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Application.isBatchMode) return;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Apply(SceneManager.GetActiveScene().name);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Apply(scene.name);
        }

        private static void Apply(string sceneName)
        {
            EnsureSources();
            // La música continúa entre escenas sin reiniciarse; el ambiente cambia con el nivel.
            SetLoop(_music, Resources.Load<AudioClip>(MusicClip), MusicVolume);
            string ambient = AmbientFor(sceneName);
            SetLoop(_ambient, ambient == null ? null : Resources.Load<AudioClip>(ambient), AmbientVolume);
        }

        private static void SetLoop(AudioSource source, AudioClip clip, float volume)
        {
            source.volume = volume;
            if (clip == null) { source.Stop(); source.clip = null; return; }
            if (source.clip == clip && source.isPlaying) return;
            source.clip = clip;
            source.Play();
        }

        private static void EnsureSources()
        {
            if (_music != null && _ambient != null) return;
            var go = new GameObject("Musica_y_Ambiente");
            Object.DontDestroyOnLoad(go);
            _music = CreateSource(go);
            _ambient = CreateSource(go);
        }

        private static AudioSource CreateSource(GameObject go)
        {
            var source = go.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.loop = true;
            source.playOnAwake = false;
            source.priority = 32;
            return source;
        }
    }
}
