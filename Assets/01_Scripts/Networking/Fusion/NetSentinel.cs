using System.Collections.Generic;
using Fracture.AI;
using Fracture.Contracts;
using Fusion;
using UnityEngine;
using UnityEngine.AI;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Centinela de red (F3-06a). El host ejecuta el SentinelController del MVP (patrulla, percepción, persecución,
    /// neutralización) con los avatares como objetivos; los clientes solo reciben pose (NetworkTransform) y estado.
    /// -fracture-report registra los cambios de estado.
    /// </summary>
    [RequireComponent(typeof(SentinelController))]
    public sealed class NetSentinel : NetworkBehaviour
    {
        private SentinelController _controller;
        private readonly List<Transform> _targets = new List<Transform>();
        private int _lastTargetCount = -1;
        private bool _report;

        /// <summary>Estado replicado (SentinelState) para presentación en los clientes.</summary>
        [Networked] public byte State { get; set; }
        [Networked] public NetworkBool Neutralized { get; set; }

        public override void Spawned()
        {
            _controller = GetComponent<SentinelController>();
            foreach (string argument in System.Environment.GetCommandLineArgs())
                if (argument == "-fracture-report") _report = true;
            if (HasStateAuthority) return;
            // Los clientes no simulan: sin navegación, sin cerebro, cuerpo cinemático.
            _controller.enabled = false;
            NavMeshAgent agent = GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null) { body.isKinematic = true; body.detectCollisions = false; }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _controller == null || !_controller.enabled) return;
            RefreshTargets();
            _controller.Simulate(new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, Runner.SimulationTime));
            byte state = (byte)_controller.State;
            if (_report && state != State) Debug.Log("[Centinela] estado " + (SentinelState)State + " → " + (SentinelState)state);
            State = state;
            Neutralized = _controller.State == SentinelState.Neutralized;
        }

        private float _nextReport;

        private void Update()
        {
            if (!_report || Object == null || !Object.IsValid || Time.unscaledTime < _nextReport) return;
            _nextReport = Time.unscaledTime + 1f;
            Debug.Log("[Centinela] " + (HasStateAuthority ? "host" : "cliente") + " pos " + transform.position.ToString("F2")
                + " estado " + (SentinelState)State);
        }

        private void RefreshTargets()
        {
            List<NetPlayer> players = NetPlayer.All;
            bool changed = players.Count != _lastTargetCount;
            if (!changed)
                for (int i = 0; i < players.Count && !changed; ++i)
                    changed = i >= _targets.Count || _targets[i] != players[i].transform;
            if (!changed) return;
            _targets.Clear();
            foreach (NetPlayer player in players) if (player != null) _targets.Add(player.transform);
            _lastTargetCount = players.Count;
            _controller.SetTargets(_targets.ToArray());
        }
    }
}
