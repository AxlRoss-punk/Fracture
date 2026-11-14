using System;
using System.Collections.Generic;
using Fracture.Physics;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>QA optativo: una línea JSON por muestra, identidad estable por CatalogId/NetworkId y época de misión.</summary>
    public sealed class NetWorldReport : MonoBehaviour
    {
        [Serializable] public sealed class Body
        {
            public int catalog;
            public uint networkId;
            public Vector3 position, scale, initialPosition, initialScale;
            public Quaternion rotation, initialRotation;
            public float mass, initialMass;
            public bool gravity;
            public double expires;
            public float duration;
        }

        [Serializable] public sealed class Player
        {
            public int id, generation;
            public Vector3 position;
            public bool downed, blocked;
            public float graceUntil, retry;
        }

        [Serializable] public sealed class Sentinel
        {
            public int catalog, state;
            public ulong entityId;
            public uint networkId;
            public Vector3 position, initialPosition;
            public Quaternion rotation, initialRotation;
            public bool neutralized, gravity;
            public double expires;
            public float duration;
        }

        [Serializable] public sealed class Snapshot
        {
            public string role, room, reason;
            public int tick, expectedBodies;
            public double time;
            public uint restart;
            public bool first, second, completed;
            public float missionTime, firstProgress, secondProgress;
            public Body[] bodies;
            public Player[] players;
            public int expectedSentinels;
            public Sentinel[] sentinelEntries;
            public int sentinels, sentinelState;
            public Vector3 sentinelPosition, initialSentinelPosition;
            public Quaternion sentinelRotation, initialSentinelRotation;
            public bool sentinelGravity;
            public double sentinelExpires;
            public float sentinelDuration;
            public Vector3[] initialSpawns;
        }

        private NetworkRunner _runner;
        private float _nextReport;

        public void Initialize(NetworkRunner runner) => _runner = runner;

        private void LateUpdate()
        {
            if (Time.unscaledTime < _nextReport) return;
            _nextReport = Time.unscaledTime + 0.25f;
            Capture("periodico");
        }

        public void Capture(string reason)
        {
            NetMissionState mission = NetMissionState.Current;
            if (_runner == null || !_runner.IsRunning || mission == null || mission.Object == null || !mission.Object.IsValid) return;
            NetWorldLayout layout = NetPhysicsWorld.Instance != null ? NetPhysicsWorld.Instance.Layout : null;
            var bodies = new List<Body>();
            foreach (NetManipulableBody box in FindObjectsByType<NetManipulableBody>(FindObjectsSortMode.None))
            {
                if (box.Object == null || !box.Object.IsValid || box.Runner != _runner) continue;
                Rigidbody rigidbody = box.GetComponent<Rigidbody>();
                NetGravityState gravity = box.GetComponent<NetGravityState>();
                var body = new Body
                {
                    catalog = box.CatalogId, networkId = box.Object.Id.Raw,
                    position = box.transform.position, rotation = box.transform.rotation,
                    scale = box.transform.lossyScale, mass = rigidbody.mass,
                    gravity = gravity != null && gravity.GravityState.IsActive,
                    expires = gravity != null ? gravity.GravityExpiresAt : 0d,
                    duration = gravity != null ? gravity.GravityDuration : 0f
                };
                if (layout != null && layout.TryGetBody(body.catalog - 1, out NetWorldLayout.BodyEntry entry))
                {
                    body.initialPosition = entry.Pose.position; body.initialRotation = entry.Pose.rotation;
                    body.initialScale = entry.Scale; body.initialMass = entry.Mass;
                }
                bodies.Add(body);
            }
            bodies.Sort((a, b) => a.catalog != b.catalog ? a.catalog.CompareTo(b.catalog) : a.networkId.CompareTo(b.networkId));
            var players = new List<Player>();
            foreach (NetLife life in NetLife.All)
                if (life != null && life.Object != null && life.Object.IsValid && life.Runner == _runner)
                    players.Add(new Player { id = life.Object.InputAuthority.PlayerId, generation = life.LifeGeneration,
                        position = life.transform.position, downed = life.IsDowned, blocked = life.RespawnBlocked,
                        graceUntil = life.GraceUntil, retry = life.RetryHeldSeconds });
            var snapshot = new Snapshot
            {
                role = _runner.IsServer ? "host" : "cliente", room = _runner.SessionInfo.Name, reason = reason,
                tick = _runner.Tick.Raw, time = (double)_runner.Tick.Raw * _runner.DeltaTime,
                expectedBodies = layout != null ? layout.BodyCount : bodies.Count,
                restart = mission.RestartCount, first = mission.FirstActivated, second = mission.SecondActivated,
                completed = mission.Completed, missionTime = mission.MissionTime,
                firstProgress = mission.FirstProgress, secondProgress = mission.SecondProgress,
                bodies = bodies.ToArray(), players = players.ToArray(), sentinelState = -1,
                expectedSentinels = layout != null ? layout.SentinelCount : 1
            };
            if (layout != null)
            {
                snapshot.initialSentinelPosition = layout.SentinelPose.position;
                snapshot.initialSentinelRotation = layout.SentinelPose.rotation;
                Pose[] poses = layout.CaptureSpawnPoses();
                snapshot.initialSpawns = new Vector3[poses.Length];
                for (int i = 0; i < poses.Length; ++i) snapshot.initialSpawns[i] = NetSpawnSelection.AvatarPosition(poses[i]);
            }
            var sentinels = new List<Sentinel>();
            foreach (var sentinel in NetSentinel.All)
            {
                if (sentinel == null) continue;
                NetSentinel net = sentinel.GetComponent<NetSentinel>();
                if (net.Object == null || !net.Object.IsValid || net.Runner != _runner) continue;
                NetGravityState gravity = sentinel.GetComponent<NetGravityState>();
                var entry = new Sentinel
                {
                    catalog = net.CatalogId, entityId = sentinel.Id.Value, networkId = net.Object.Id.Raw,
                    state = net.State, neutralized = net.Neutralized,
                    position = sentinel.transform.position, rotation = sentinel.transform.rotation,
                    gravity = gravity != null && gravity.GravityState.IsActive,
                    expires = gravity != null ? gravity.GravityExpiresAt : 0d,
                    duration = gravity != null ? gravity.GravityDuration : 0f
                };
                if (layout != null && layout.TryGetSentinel(entry.catalog - 1, out NetWorldLayout.SentinelEntry initial))
                {
                    entry.initialPosition = initial.Pose.position;
                    entry.initialRotation = initial.Pose.rotation;
                }
                sentinels.Add(entry);
            }
            sentinels.Sort((a, b) => a.catalog != b.catalog ? a.catalog.CompareTo(b.catalog) : a.networkId.CompareTo(b.networkId));
            snapshot.sentinelEntries = sentinels.ToArray();
            snapshot.sentinels = sentinels.Count;
            // Campos del laboratorio conservados para las herramientas F3-08: siempre la primera plantilla.
            if (sentinels.Count > 0)
            {
                Sentinel first = sentinels[0];
                snapshot.sentinelState = first.state;
                snapshot.sentinelPosition = first.position;
                snapshot.sentinelRotation = first.rotation;
                snapshot.sentinelGravity = first.gravity;
                snapshot.sentinelExpires = first.expires;
                snapshot.sentinelDuration = first.duration;
            }
            Debug.Log("[Mundo] " + JsonUtility.ToJson(snapshot));
        }

        public static void ReportCleanup()
        {
            int handlers = 0;
            foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (behaviour.GetType().Name == "ConnectionHandler") ++handlers;
            Debug.Log("[SesionQA] menu runners=" + FindObjectsByType<NetworkRunner>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length
                + " handlers=" + handlers);
        }
    }
}
