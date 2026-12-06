using System;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Offline
{
    /// <summary>
    /// D-062 Offline: deriva cada paso, antes de simular los Centinelas, el estado dormido/despierto del inventario común.
    /// Sin componente de escena propio: lo crea el conductor si la escena tiene un AmbushSceneConfig activo.
    /// </summary>
    public sealed class OfflineAmbushAdapter
    {
        private readonly SentinelController[] _sentinels;
        private readonly Transform[] _parts;
        private readonly AmbushRules _rules;
        private readonly bool[] _pulses;
        private EquipmentRules _source;
        public AmbushRules Rules => _rules;

        private OfflineAmbushAdapter(SentinelController[] sentinels, Transform[] parts, ulong[] ids)
        {
            _sentinels = sentinels; _parts = parts;
            _rules = new AmbushRules(ids); _pulses = new bool[ids.Length];
            foreach (var sentinel in _sentinels)
            { sentinel.ConfigureAmbushSlot(); sentinel.SetEncounterActive(false); PresentDormant(sentinel, true); }
        }

        /// <summary>Null sin configuración. Lanza ArgumentException si la configuración está incompleta.</summary>
        public static OfflineAmbushAdapter Create(Scene scene)
        {
            var config = AmbushSceneConfig.FindFor(scene);
            if (!config) return null;
            var slots = config.CaptureSlots();
            if (slots.Length == 0) return null;
            var sentinels = new SentinelController[slots.Length];
            var parts = new Transform[slots.Length];
            var ids = new ulong[slots.Length];
            for (int i = 0; i < slots.Length; ++i)
            {
                sentinels[i] = slots[i].Sentinel; parts[i] = slots[i].WakeOrigin; // D-063: mirador navegable
                ids[i] = PartId(slots[i].Part);
            }
            return new OfflineAmbushAdapter(sentinels, parts, ids);
        }

        internal static ulong PartId(Transform part)
        {
            var pickup = part ? part.GetComponent<WeaponPartPickup>() : null;
            if (!pickup || !pickup.ActionTargetId.IsValid)
                throw new ArgumentException("La ranura de emboscada no apunta a un WeaponPartPickup con parte.");
            return pickup.ActionTargetId.Value;
        }

        /// <summary>
        /// Devuelve cuántas ranuras despertaron en este paso (para el aviso del HUD). R completo devuelve las partes a
        /// Available: olvida la foto y duerme; la época nueva deriva el estado sin pulso.
        /// </summary>
        public int Step(EquipmentRules equipment, in SimulationStep step, bool restarting)
        {
            if (restarting) { _rules.Reset(); _source = null; }
            else if (!ReferenceEquals(equipment, _source)) { _rules.Reset(); _source = equipment; }
            if (restarting || equipment == null)
            {
                // Sin inventario no hay parte recogida: dormidos.
                foreach (var sentinel in _sentinels)
                    if (sentinel) { sentinel.SetEncounterActive(false); PresentDormant(sentinel, true); }
                return 0;
            }
            _rules.Observe(equipment.Snapshot, equipment.WorldEpoch, _pulses);
            int woke = 0;
            for (int i = 0; i < _sentinels.Length; ++i)
            {
                var sentinel = _sentinels[i];
                if (!sentinel || !sentinel.isActiveAndEnabled) continue;
                // Un neutralizado sigue neutralizado y no cuenta para el aviso.
                if (_pulses[i] && sentinel.WakeForAmbush(_parts[i] ? _parts[i].position : sentinel.transform.position, step)) ++woke;
                else sentinel.SetEncounterActive(_rules.IsAwake(i));
                PresentDormant(sentinel, !_rules.IsAwake(i));
            }
            return woke;
        }

        /// <summary>Solo presentación: el visor tenue del robot dormido; neutralizado prevalece en el presentador.</summary>
        internal static void PresentDormant(SentinelController sentinel, bool dormant)
        {
            var presenter = sentinel ? sentinel.GetComponent<SentinelStatePresenter>() : null;
            if (presenter) presenter.SetDormant(dormant);
        }
    }
}
