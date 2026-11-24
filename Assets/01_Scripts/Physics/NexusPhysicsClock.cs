using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Physics
{
    /// <summary>Propiedad optativa de la integración de N3. No existe en N1/N2. Sin otro FixedUpdate.</summary>
    public sealed class NexusPhysicsClock : IDisposable
    {
        private static NexusPhysicsClock _owner;
        private readonly PhysicsScene _scene;
        private readonly SimulationMode _previous;
        private bool _disposed;
        public NexusPhysicsClock(Scene scene)
        {
            if (_owner != null) throw new InvalidOperationException("NEXUS ya tiene conductor físico.");
            _scene = scene.GetPhysicsScene();
            if (!_scene.IsValid()) throw new InvalidOperationException("Escena física N3 inválida.");
            _previous = UnityEngine.Physics.simulationMode;
            // El mundo existente usa PhysX automático. N3 integra exactamente una vez tras publicar k.
            // Se restaura al descargar N3 o al terminar la sesión, también si se cancela una carga.
            UnityEngine.Physics.simulationMode = SimulationMode.Script; _owner = this;
        }
        public void Integrate(float delta)
        {
            if (_disposed || _owner != this) throw new ObjectDisposedException(nameof(NexusPhysicsClock));
            UnityEngine.Physics.SyncTransforms(); _scene.Simulate(delta);
        }
        public void Dispose()
        {
            if (_disposed) return; _disposed = true;
            if (_owner != this) return;
            UnityEngine.Physics.simulationMode = _previous; _owner = null;
        }
    }
}
