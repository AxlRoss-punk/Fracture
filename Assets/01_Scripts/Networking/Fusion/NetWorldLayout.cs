using System;
using Fracture.AI;
using Fracture.Physics;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Diseño común de F3-08b. Las cajas offline inactivas son plantillas, nunca cuerpos de la red.
    /// El orden del catálogo es parte del contrato de la build y debe coincidir en ambos equipos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NetWorldLayout : MonoBehaviour
    {
        [SerializeField] private ManipulableBody[] _bodyTemplates = Array.Empty<ManipulableBody>();
        [SerializeField] private Transform _sentinelTemplate;
        [SerializeField] private Transform[] _patrolPoints = Array.Empty<Transform>();
        [SerializeField] private BoxCollider[] _neutralizationZones = Array.Empty<BoxCollider>();
        [SerializeField] private BoxCollider _playableVolume;
        [SerializeField] private BoxCollider[] _fallZones = Array.Empty<BoxCollider>();
        [Tooltip("Poses de pies, en orden A, B, C (C puede ser Pose_C del checkpoint inicial).")]
        [SerializeField] private Transform[] _spawnPoints = Array.Empty<Transform>();

        private BodyEntry[] _catalog;
        private Pose _sentinelPose;
        private Bounds[] _fallBounds;

        public readonly struct BodyEntry
        {
            public readonly Pose Pose;
            public readonly Vector3 Scale;
            public readonly float Mass;
            public readonly ManipulableData Data;

            public BodyEntry(ManipulableBody template)
            {
                Pose = new Pose(template.transform.position, template.transform.rotation);
                Scale = template.transform.lossyScale;
                Mass = template.GetComponent<Rigidbody>().mass;
                Data = template.Data;
            }
        }

        public int BodyCount => _bodyTemplates?.Length ?? 0;
        public BoxCollider PlayableVolume => _playableVolume;
        public Bounds PlayableBounds => _playableVolume.bounds;
        public Pose SentinelPose { get { Capture(); return _sentinelPose; } }

        // No exige activeInHierarchy en las plantillas: la composición offline debe estar apagada.
        public bool IsComplete
        {
            get
            {
                if (BodyCount == 0 || !_sentinelTemplate || !SameScene(_sentinelTemplate)
                    || !ValidReferences(_patrolPoints, 1) || !ValidReferences(_neutralizationZones, 1)
                    || !_playableVolume || !SameScene(_playableVolume)
                    || !ValidReferences(_fallZones, 1) || !ValidReferences(_spawnPoints, 3)) return false;
                if (!ValidVolume(_playableVolume)) return false;
                foreach (BoxCollider zone in _fallZones) if (!ValidVolume(zone)) return false;
                foreach (BoxCollider zone in _neutralizationZones) if (!ValidVolume(zone)) return false;
                for (int i = 0; i < BodyCount; ++i)
                {
                    ManipulableBody template = _bodyTemplates[i];
                    if (!template || !SameScene(template) || !template.Data || !template.Data.IsValid
                        || !template.TryGetComponent(out Rigidbody body) || body.mass <= 0f) return false;
                    Vector3 scale = template.transform.lossyScale;
                    if (scale.x <= 0f || scale.y <= 0f || scale.z <= 0f) return false;
                    for (int j = 0; j < i; ++j) if (_bodyTemplates[j] == template) return false;
                }
                return true;
            }
        }

        private bool SameScene(Component component) => component.gameObject.scene == gameObject.scene;
        private static bool ValidVolume(BoxCollider volume)
            => volume.enabled && volume.isTrigger && volume.gameObject.activeInHierarchy;
        private bool ValidReferences<T>(T[] references, int minimum) where T : Component
        {
            if (references == null || references.Length < minimum) return false;
            foreach (T reference in references) if (!reference || !SameScene(reference)) return false;
            return true;
        }

        private void Capture()
        {
            if (_catalog != null) return;
            if (!IsComplete) throw new InvalidOperationException("NetWorldLayout requiere catálogo, Centinela, patrulla, zonas, volumen y apariciones de su escena.");
            _catalog = new BodyEntry[BodyCount];
            for (int i = 0; i < _catalog.Length; ++i) _catalog[i] = new BodyEntry(_bodyTemplates[i]);
            _sentinelPose = new Pose(_sentinelTemplate.position, _sentinelTemplate.rotation);
        }

        public bool TryGetBody(int index, out BodyEntry entry)
        {
            entry = default;
            if (index < 0 || index >= BodyCount) return false;
            Capture(); // Captura única: reiniciar restaura el diseño, nunca la pose actual de un cuerpo vivo.
            entry = _catalog[index];
            return true;
        }

        /// <summary>Antes del registro y en ambos pares, incluida la entrada tardía. El prefab no sincroniza escala.</summary>
        public bool TryApplyBody(int index, ManipulableBody target)
        {
            if (!target || !target.TryGetComponent(out Rigidbody body) || !TryGetBody(index, out BodyEntry entry)
                || !target.ConfigureData(entry.Data)) return false;
            // Los objetos Fusion se crean sin padre; la escala capturada es mundial.
            target.transform.localScale = entry.Scale;
            body.mass = entry.Mass;
            return true;
        }

        public bool ConfigureSentinel(SentinelController controller)
            => controller && controller.ConfigureWorld(_patrolPoints, _neutralizationZones, SentinelPose);

        public Pose[] CaptureSpawnPoses()
        {
            var poses = new Pose[_spawnPoints.Length];
            for (int i = 0; i < poses.Length; ++i) poses[i] = new Pose(_spawnPoints[i].position, _spawnPoints[i].rotation);
            return poses;
        }

        public Bounds[] FallBounds
        {
            get
            {
                if (_fallBounds == null || _fallBounds.Length != _fallZones.Length) _fallBounds = new Bounds[_fallZones.Length];
                for (int i = 0; i < _fallBounds.Length; ++i) _fallBounds[i] = _fallZones[i].bounds;
                return _fallBounds;
            }
        }
    }
}
