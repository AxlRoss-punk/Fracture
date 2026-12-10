using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    public enum SoundCue { Click, Invalid, Push, Gravity, Activate, Down, Respawn, Victory,
        DevicePieceCollected, DeviceAssembled, DeviceAbilityInstalled,
        // D-069b: añadidos al final para no mover los índices existentes.
        Magnetism, Wind, Grenade, Beam, Damage,
        // D-069c: pasos, salto, aterrizaje, recogida y disparo del arma base (también al final).
        Shot, Footstep, Jump, Land, Pickup }

    /// <summary>
    /// Sonidos provisionales del MVP (F4-03): un clip corto por evento, sintetizado por código con
    /// AudioClip.Create y creado una sola vez (sin assets externos). Se reproducen por un único emisor 2D
    /// persistente; si el audio no está disponible (build sin salida de audio) las llamadas no hacen nada.
    /// </summary>
    public static class ProvisionalSounds
    {
        private const int SampleRate = 44100;
        private static readonly AudioClip[] Clips = new AudioClip[Enum.GetValues(typeof(SoundCue)).Length];
        private static AudioSource _source;
        private static float _lastPlayTime = -1f;
        private static SoundCue _lastCue;
        private static SoundCue _lastThrottledCue;

        /// <summary>Volumen general (0-1). Provisional: sin menú de opciones todavía.</summary>
        public static float Volume { get; set; } = 0.45f;
        /// <summary>Registro de lo reproducido (pruebas y -fracture-report).</summary>
        public static int PlayedCount { get; private set; }
        public static SoundCue LastCue => _lastCue;

        public static void Play(SoundCue cue)
        {
            // Evita duplicar el mismo sonido en el mismo instante (p. ej. host que ve su propio evento dos veces).
            if (_lastPlayTime >= 0f && cue == _lastThrottledCue && Time.unscaledTime - _lastPlayTime < 0.05f) return;
            _lastPlayTime = Time.unscaledTime;
            _lastThrottledCue = cue;
            _lastCue = cue;
            ++PlayedCount;
            if (Application.isBatchMode || !Application.isPlaying) return; // D-069c: sin emisores en EditMode.
            AudioSource source = EnsureSource();
            if (source == null) return;
            source.PlayOneShot(GetClip(cue), Volume);
        }

        /// <summary>D-069b: sonido 3D en un punto del mundo (rayo de Centinela, detonación de granada). Misma ventana
        /// anti-duplicado que <see cref="Play"/> y mismo respaldo sintetizado si falta el clip generado.</summary>
        public static void PlayAt(SoundCue cue, Vector3 position)
        {
            if (_lastPlayTime >= 0f && cue == _lastThrottledCue && Time.unscaledTime - _lastPlayTime < 0.05f) return;
            _lastPlayTime = Time.unscaledTime;
            _lastThrottledCue = cue;
            _lastCue = cue;
            ++PlayedCount;
            if (Application.isBatchMode || !Application.isPlaying) return;
            // D-069c: PlayClipAtPoint usa caída logarítmica 3D pura (a 15 m ya casi no se oye). Mezcla 2D/3D con caída
            // lineal larga: se ubica en el mundo y se oye en toda la sala.
            var go = new GameObject("Sonido_" + cue); go.transform.position = position;
            var source = go.AddComponent<AudioSource>();
            source.clip = GetClip(cue); source.volume = Mathf.Clamp01(Volume * 1.6f);
            source.spatialBlend = .55f; source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 8f; source.maxDistance = 70f; source.dopplerLevel = 0f;
            source.Play(); UnityEngine.Object.Destroy(go, source.clip.length + .1f);
        }

        /// <summary>
        /// Clips opcionales del dispositivo. Null es silencio; la unicidad la decide DeviceAudioCursor,
        /// sin la ventana temporal de Play: dos piezas aceptadas en un frame son dos eventos distintos.
        /// </summary>
        public static void PlayDevice(DeviceFeedbackKind kind, AudioClip clip)
        {
            if (clip == null) return;
            SoundCue cue;
            switch (kind)
            {
                case DeviceFeedbackKind.PieceCollected: cue = SoundCue.DevicePieceCollected; break;
                case DeviceFeedbackKind.Assembled: cue = SoundCue.DeviceAssembled; break;
                case DeviceFeedbackKind.AbilityInstalled: cue = SoundCue.DeviceAbilityInstalled; break;
                default: return;
            }
            _lastCue = cue;
            ++PlayedCount;
            if (Application.isBatchMode || !Application.isPlaying) return; // D-069c: sin emisores en EditMode.
            AudioSource source = EnsureSource();
            if (source != null) source.PlayOneShot(clip, Volume);
        }

        private static AudioSource _stepSource;

        /// <summary>D-069c: pasos/salto/aterrizaje, sin ventana anti-duplicado y con tono y volumen variables
        /// (un emisor 2D propio para no cambiar el tono de los demás sonidos).</summary>
        public static void PlayStep(SoundCue cue, float volumeScale, float pitch)
        {
            _lastCue = cue;
            ++PlayedCount;
            if (Application.isBatchMode || !Application.isPlaying) return;
            if (_stepSource == null)
            {
                var go = new GameObject("Sonidos_Pasos");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _stepSource = go.AddComponent<AudioSource>();
                _stepSource.spatialBlend = 0f; _stepSource.playOnAwake = false;
            }
            _stepSource.pitch = Mathf.Clamp(pitch, .5f, 2f);
            _stepSource.PlayOneShot(GetClip(cue), Mathf.Clamp01(Volume * volumeScale));
        }

        private static AudioSource EnsureSource()
        {
            if (_source != null) return _source;
            var go = new GameObject("Sonidos_Provisionales");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _source = go.AddComponent<AudioSource>();
            _source.spatialBlend = 0f; // 2D
            _source.playOnAwake = false;
            return _source;
        }

        private static AudioClip GetClip(SoundCue cue)
        {
            int index = (int)cue;
            if (Clips[index] != null) return Clips[index];
            // D-069: clip generado (fal.ai) en Resources/Audio/SFX/SFX_<Cue>; si falta, se sintetiza como antes.
            AudioClip generated = Resources.Load<AudioClip>("Audio/SFX/SFX_" + cue);
            if (generated != null) return Clips[index] = generated;
            // Relevo 2, pruebas F4-03: aislar las muestras permite verificarlas sin crear audio ni emisores.
            float[] data = CreateSamples(cue);
            AudioClip clip = AudioClip.Create("Provisional_" + cue, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return Clips[index] = clip;
        }

        private static float[] CreateSamples(SoundCue cue)
        {
            switch (cue)
            {
                case SoundCue.Click: return MakeSamples(0.07f, (t, d) => Tone(t, 880f) * Env(t, d, 0.005f, 0.06f));
                case SoundCue.Invalid: return MakeSamples(0.16f, (t, d) => Tone(t, 160f) * Env(t, d, 0.005f, 0.14f));
                case SoundCue.Push: return MakeSamples(0.14f, (t, d) => (Noise(t) * 0.55f + Tone(t, 220f - 120f * t / d) * 0.6f) * Env(t, d, 0.003f, 0.12f));
                case SoundCue.Gravity: return MakeSamples(0.45f, (t, d) => Tone(t, 280f + 520f * t / d) * Env(t, d, 0.05f, 0.35f) * 0.8f);
                case SoundCue.Activate: return MakeSamples(0.32f, (t, d) => Tone(t, t < 0.14f ? 523f : 784f) * Env(t, d, 0.01f, 0.26f));
                case SoundCue.Down: return MakeSamples(0.4f, (t, d) => (Tone(t, 110f - 50f * t / d) + Noise(t) * 0.25f) * Env(t, d, 0.004f, 0.36f));
                case SoundCue.Respawn: return MakeSamples(0.3f, (t, d) => Tone(t, 330f + 220f * t / d) * Env(t, d, 0.04f, 0.22f) * 0.7f);
                case SoundCue.Magnetism: return MakeSamples(0.4f, (t, d) => (Tone(t, 90f) * 0.7f + Tone(t, 180f + 40f * Mathf.Sin(40f * t)) * 0.4f) * Env(t, d, 0.03f, 0.3f));
                case SoundCue.Wind: return MakeSamples(0.5f, (t, d) => Noise(t) * 0.7f * Env(t, d, 0.12f, 0.3f));
                case SoundCue.Grenade: return MakeSamples(0.6f, (t, d) => (Noise(t) * 0.8f + Tone(t, 60f - 30f * t / d) * 0.6f) * Env(t, d, 0.002f, 0.55f));
                case SoundCue.Beam: return MakeSamples(0.25f, (t, d) => Tone(t, 1400f - 900f * t / d) * 0.6f * Env(t, d, 0.002f, 0.2f));
                case SoundCue.Damage: return MakeSamples(0.2f, (t, d) => (Tone(t, 140f - 60f * t / d) + Noise(t) * 0.4f) * Env(t, d, 0.002f, 0.18f));
                case SoundCue.Shot: return MakeSamples(0.18f, (t, d) => (Tone(t, 900f - 600f * t / d) * 0.6f + Noise(t) * 0.3f) * Env(t, d, 0.001f, 0.16f));
                case SoundCue.Footstep: return MakeSamples(0.12f, (t, d) => (Noise(t) * 0.6f + Tone(t, 90f) * 0.5f) * Env(t, d, 0.002f, 0.1f));
                case SoundCue.Jump: return MakeSamples(0.18f, (t, d) => (Noise(t) * 0.4f + Tone(t, 160f + 120f * t / d) * 0.4f) * Env(t, d, 0.004f, 0.15f));
                case SoundCue.Land: return MakeSamples(0.2f, (t, d) => (Noise(t) * 0.6f + Tone(t, 70f) * 0.7f) * Env(t, d, 0.002f, 0.18f));
                case SoundCue.Pickup: return MakeSamples(0.3f, (t, d) => Tone(t, t < 0.1f ? 880f : 1320f) * 0.6f * Env(t, d, 0.005f, 0.25f));
                default: return MakeSamples(0.9f, (t, d) =>
                    (Tone(t, 523f) + Tone(t, 659f) + Tone(t, 784f)) / 3f * Env(t, d, 0.02f, 0.8f));
            }
        }

        private static float[] MakeSamples(float seconds, Func<float, float, float> sample)
        {
            int count = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[count];
            for (int i = 0; i < count; ++i)
                data[i] = Mathf.Clamp(sample(i / (float)SampleRate, seconds), -0.95f, 0.95f);
            return data;
        }

        private static float Tone(float t, float frequency) => Mathf.Sin(2f * Mathf.PI * frequency * t);

        // Ruido determinista barato (sin estado compartido ni asignaciones).
        private static float Noise(float t) => Mathf.Sin(t * 91237.3f) * Mathf.Cos(t * 15731.7f + 1.3f);

        // Envolvente: ataque lineal y caída hasta el final (sin clics por cortes bruscos).
        private static float Env(float t, float duration, float attack, float release)
        {
            float a = Mathf.Clamp01(t / Mathf.Max(attack, 1e-4f));
            float r = Mathf.Clamp01((duration - t) / Mathf.Max(duration - release, 1e-4f));
            return a * Mathf.Min(1f, r);
        }
    }
}
