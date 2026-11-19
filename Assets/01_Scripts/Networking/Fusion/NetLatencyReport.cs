using System.Collections.Generic;
using Fracture.Contracts;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Mide y registra la latencia (RTT) y el tipo de conexión de cada jugador (F3-07). Cada 5 s escribe una línea
    /// «[Latencia]» con el RTT actual, mínimo, máximo y medio; el host registra a todos y el cliente su enlace con el
    /// host. También se muestra en el menú de prueba. Solo mide: no toca la simulación.
    /// </summary>
    [RequireComponent(typeof(FusionSessionGateway))]
    public sealed class NetLatencyReport : MonoBehaviour
    {
        private sealed class Sample
        {
            public int Count;
            public double Sum, Min = double.MaxValue, Max;
            public double Last;
            public void Add(double ms) { ++Count; Sum += ms; Last = ms; if (ms < Min) Min = ms; if (ms > Max) Max = ms; }
            public double Mean => Count == 0 ? 0 : Sum / Count;
        }

        [SerializeField, Min(1f)] private float _interval = 5f;
        private FusionSessionGateway _gateway;
        private readonly Dictionary<PlayerRef, Sample> _samples = new Dictionary<PlayerRef, Sample>();
        private float _next;
        private float _nextSample;

        /// <summary>Último RTT propio en ms (cliente: hacia el host; host: 0).</summary>
        public double LocalRttMilliseconds { get; private set; }
        public string Summary { get; private set; } = "sin datos";

        private void Awake() => _gateway = GetComponent<FusionSessionGateway>();

        private void Update()
        {
            NetworkRunner runner = _gateway.Runner;
            if (runner == null || !runner.IsRunning || _gateway.Current.State != SessionState.Playing)
            {
                if (_samples.Count > 0) _samples.Clear();
                Summary = "sin datos";
                return;
            }
            if (Time.unscaledTime >= _nextSample)
            {
                _nextSample = Time.unscaledTime + 1f;
                foreach (PlayerRef player in runner.ActivePlayers)
                {
                    if (runner.IsServer ? player == runner.LocalPlayer : player != runner.LocalPlayer) continue; // host: los demás; cliente: solo su enlace con el host
                    double ms = runner.GetPlayerRtt(player) * 1000.0;
                    if (double.IsNaN(ms) || ms < 0) continue;
                    if (!_samples.TryGetValue(player, out Sample sample)) _samples[player] = sample = new Sample();
                    sample.Add(ms);
                    if (player == runner.LocalPlayer) LocalRttMilliseconds = ms;
                }
            }
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + _interval;
            var text = new System.Text.StringBuilder();
            foreach (KeyValuePair<PlayerRef, Sample> pair in _samples)
            {
                Sample s = pair.Value;
                string line = (runner.IsServer ? "host" : "cliente") + " jugador " + pair.Key.PlayerId + " RTT " + s.Last.ToString("F0")
                    + " ms (mín " + s.Min.ToString("F0") + " · medio " + s.Mean.ToString("F0") + " · máx " + s.Max.ToString("F0")
                    + " · " + s.Count + " muestras) · conexión " + (runner.IsServer ? runner.GetPlayerConnectionType(pair.Key) : runner.CurrentConnectionType);
                Debug.Log("[Latencia] " + line);
                text.Append(line).Append('\n');
            }
            if (text.Length > 0) Summary = text.ToString().TrimEnd();
        }
    }
}
