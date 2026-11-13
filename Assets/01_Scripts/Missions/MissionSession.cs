using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    /// <summary>Poses copiadas de configuración; nunca se escribe progreso en assets.</summary>
    public sealed class CheckpointSpawnSet
    {
        public CheckpointId Id { get; }
        private readonly Pose[] _poses;
        public int Count => _poses.Length;
        public Pose this[int index] => _poses[index];
        public CheckpointSpawnSet(CheckpointId id, params Pose[] poses)
        {
            if (!id.IsValid || poses == null || poses.Length == 0) throw new ArgumentException("Checkpoint sin poses.");
            foreach (Pose pose in poses)
                if (!Finite(pose.position.x) || !Finite(pose.position.y) || !Finite(pose.position.z)
                    || !Finite(pose.rotation.x) || !Finite(pose.rotation.y) || !Finite(pose.rotation.z)
                    || !Finite(pose.rotation.w) || Quaternion.Dot(pose.rotation, pose.rotation) < 0.000001f)
                    throw new ArgumentException("Pose de checkpoint inválida.");
            Id = id;
            _poses = (Pose[])poses.Clone();
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    /// <summary>Checkpoints individuales y victoria terminal de sesión, sin escena ni Physics.</summary>
    public sealed class MissionSession
    {
        private readonly CheckpointId _initial;
        private readonly Dictionary<CheckpointId, CheckpointSpawnSet> _spawns = new Dictionary<CheckpointId, CheckpointSpawnSet>();
        private readonly Dictionary<PlayerId, CheckpointId> _players = new Dictionary<PlayerId, CheckpointId>();
        private readonly Dictionary<PlayerId, HashSet<CheckpointId>> _inside = new Dictionary<PlayerId, HashSet<CheckpointId>>();
        private readonly double _startedAt;
        public bool IsCompleted { get; private set; }
        public double MissionTime { get; private set; }
        public event Action<CheckpointReached> CheckpointReached;
        public event Action<MissionCompleted> MissionCompleted;

        public MissionSession(CheckpointId initial, IEnumerable<CheckpointSpawnSet> checkpoints, double startedAt = 0d)
        {
            if (!initial.IsValid || checkpoints == null || double.IsNaN(startedAt) || double.IsInfinity(startedAt) || startedAt < 0d)
                throw new ArgumentException("Configuración de sesión inválida.");
            foreach (CheckpointSpawnSet checkpoint in checkpoints)
            {
                if (checkpoint == null || _spawns.ContainsKey(checkpoint.Id)) throw new ArgumentException("Checkpoints repetidos o ausentes.");
                _spawns.Add(checkpoint.Id, checkpoint);
            }
            if (!_spawns.ContainsKey(initial)) throw new ArgumentException("Falta el checkpoint inicial.");
            _initial = initial;
            _startedAt = startedAt;
        }

        public void RegisterPlayer(PlayerId player)
        {
            if (!player.IsValid) throw new ArgumentException("PlayerId inválido.");
            if (IsCompleted || _players.ContainsKey(player)) return;
            _players.Add(player, _initial);
            _inside.Add(player, new HashSet<CheckpointId>());
        }
        public CheckpointId GetCheckpoint(PlayerId player) => _players.TryGetValue(player, out CheckpointId id) ? id : default;

        /// <summary>D-029: al salir se pierde el checkpoint, incluso si Fusion reutiliza el PlayerRef.</summary>
        public void UnregisterPlayer(PlayerId player)
        {
            _players.Remove(player);
            _inside.Remove(player);
        }

        public void Advance(in SimulationStep step)
        {
            if (!IsCompleted) MissionTime = Math.Max(MissionTime, Math.Max(0d, step.Time - _startedAt));
        }

        /// <summary>Observa también al inactivo: solo una entrada activa registra un checkpoint.</summary>
        public bool ObserveCheckpoint(PlayerId player, CheckpointId checkpoint, bool inside, bool active, in SimulationStep step)
        {
            // Inicio es la semilla, no un avance: el fallback inicial no pierde el checkpoint ganado.
            if (IsCompleted || checkpoint == _initial || !_players.ContainsKey(player) || !_spawns.ContainsKey(checkpoint)) return false;
            HashSet<CheckpointId> occupied = _inside[player];
            if (!inside) { occupied.Remove(checkpoint); return false; }
            if (!occupied.Add(checkpoint) || !active || _players[player] == checkpoint) return false;
            _players[player] = checkpoint;
            CheckpointReached?.Invoke(new CheckpointReached(player, checkpoint, step));
            return true;
        }

        public bool TryGetRespawnPose(PlayerId player, IPlayerPoseWorld world, out Pose pose, out CheckpointId checkpoint)
        {
            pose = default;
            checkpoint = default;
            if (IsCompleted || world == null || !_players.TryGetValue(player, out CheckpointId preferred)) return false;
            if (TryPoses(player, world, _spawns[preferred], out pose)) { checkpoint = preferred; return true; }
            if (preferred != _initial && TryPoses(player, world, _spawns[_initial], out pose))
            { checkpoint = _initial; return true; }
            return false;
        }

        private static bool TryPoses(PlayerId player, IPlayerPoseWorld world, CheckpointSpawnSet set, out Pose pose)
        {
            for (int i = 0; i < set.Count; ++i)
            {
                pose = set[i];
                if (world.IsPoseFree(player, pose)) return true;
            }
            pose = default;
            return false;
        }

        /// <summary>El conductor resuelve antes los derribos; se evalúa incluso si ya estaba dentro de la salida.</summary>
        public bool TryComplete(PlayerId player, bool active, bool insideExit, bool exitOpen, in SimulationStep step)
        {
            Advance(step);
            if (IsCompleted || !_players.ContainsKey(player) || !active || !insideExit || !exitOpen) return false;
            IsCompleted = true;
            MissionCompleted?.Invoke(new MissionCompleted(player, MissionTime, step));
            return true;
        }
    }
}
