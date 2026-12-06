using System;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// D-062 Fusion: solo el host, derivado del inventario común autoritativo (EquipmentRules). Sin estado de red ni RPC:
    /// el estado dormido/despierto se reaplica cada tick a los actores de red, como S2 de NEXUS, y la plantilla de escena
    /// identifica al actor por su EntityId (igual que la alerta D-059).
    /// </summary>
    internal sealed class NetAmbushAdapter
    {
        private readonly SentinelController[] _templates;
        private readonly Transform[] _parts;
        private readonly AmbushRules _rules;
        private readonly bool[] _pulses;
        private EquipmentRules _source;

        private NetAmbushAdapter(SentinelController[] templates, Transform[] parts, ulong[] ids)
        { _templates = templates; _parts = parts; _rules = new AmbushRules(ids); _pulses = new bool[ids.Length]; }

        /// <summary>Null sin configuración. Lanza ArgumentException si está incompleta.</summary>
        public static NetAmbushAdapter Create(Scene scene)
        {
            if (!TryCapture(scene, out var templates, out var parts, out var ids)) return null;
            return new NetAmbushAdapter(templates, parts, ids);
        }

        /// <summary>Lectura compartida por el host y el aviso del HUD de cada máquina.</summary>
        internal static bool TryCapture(Scene scene, out SentinelController[] templates, out Transform[] parts, out ulong[] ids)
        {
            templates = null; parts = null; ids = null;
            var config = AmbushSceneConfig.FindFor(scene);
            if (!config) return false;
            var slots = config.CaptureSlots();
            if (slots.Length == 0) return false;
            templates = new SentinelController[slots.Length]; parts = new Transform[slots.Length]; ids = new ulong[slots.Length];
            for (int i = 0; i < slots.Length; ++i)
            {
                templates[i] = slots[i].Sentinel; parts[i] = slots[i].WakeOrigin; // D-063: mirador navegable
                var pickup = slots[i].Part.GetComponent<WeaponPartPickup>();
                if (!pickup || !pickup.ActionTargetId.IsValid || !slots[i].Sentinel.Id.IsValid)
                    throw new ArgumentException("Ranura de emboscada sin WeaponPartPickup o sin EntityId de Centinela.");
                ids[i] = pickup.ActionTargetId.Value;
            }
            return true;
        }

        /// <summary>Actor de red de esta instancia con el EntityId de la plantilla (nunca la plantilla de escena).</summary>
        internal static SentinelController Resolve(NetworkRunner runner, SentinelController template)
        {
            if (!template) return null;
            foreach (var sentinel in NetSentinel.All)
            {
                if (!sentinel || sentinel == template || sentinel.Id != template.Id) continue;
                var net = sentinel.GetComponent<NetSentinel>();
                if (net && net.Runner == runner) return sentinel;
            }
            return null;
        }

        /// <summary>Antes de ResolveAfterTick de los Centinelas. R completo olvida la foto y duerme (partes a Available).</summary>
        public int Step(NetworkRunner runner, EquipmentRules equipment, in SimulationStep step, bool restarting)
        {
            if (restarting) { _rules.Reset(); _source = null; equipment = null; }
            else if (!ReferenceEquals(equipment, _source)) { _rules.Reset(); _source = equipment; }
            if (equipment != null) _rules.Observe(equipment.Snapshot, equipment.WorldEpoch, _pulses);
            int woke = 0;
            for (int i = 0; i < _templates.Length; ++i)
            {
                var actor = Resolve(runner, _templates[i]);
                if (!actor || !actor.isActiveAndEnabled) continue;
                actor.ConfigureAmbushSlot();
                if (equipment == null) { actor.SetEncounterActive(false); continue; }
                if (_pulses[i] && actor.WakeForAmbush(_parts[i] ? _parts[i].position : actor.transform.position, step)) ++woke;
                else actor.SetEncounterActive(_rules.IsAwake(i));
            }
            return woke;
        }
    }
}
