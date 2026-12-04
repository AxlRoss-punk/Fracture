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
        [Tooltip("Lista ordenada de Centinelas offline (EntityId únicos). Vacía usa la plantilla antigua, si existe.")]
        [SerializeField] private SentinelController[] _sentinelTemplates = Array.Empty<SentinelController>();
        [Tooltip("Opcional: raíz visual hija directa por cada plantilla, en el mismo orden. Null conserva el visual del prefab de red. Sin cambiar IDs.")]
        [SerializeField] private Transform[] _sentinelVisualTemplates = Array.Empty<Transform>();
        [SerializeField] private Transform[] _patrolPoints = Array.Empty<Transform>();
        [SerializeField] private BoxCollider[] _neutralizationZones = Array.Empty<BoxCollider>();
        [SerializeField] private BoxCollider _playableVolume;
        [SerializeField] private BoxCollider[] _fallZones = Array.Empty<BoxCollider>();
        [Tooltip("Poses de pies, en orden A, B, C (C puede ser Pose_C del checkpoint inicial).")]
        [SerializeField] private Transform[] _spawnPoints = Array.Empty<Transform>();

        private BodyEntry[] _catalog;
        private SentinelEntry[] _sentinelCatalog;
        private Bounds[] _fallBounds;

        public readonly struct BodyEntry
        {
            public readonly Pose Pose;
            public readonly Vector3 Scale;
            public readonly float Mass;
            public readonly ManipulableData Data;
            /// <summary>Material físico de la plantilla (p. ej. deslizador del reto 2002); null = material por defecto.</summary>
            public readonly PhysicsMaterial Material;
            /// <summary>Elegibilidad magnética de la plantilla (tiene MagnetismBody); el prefab de red puede llevarlo siempre.</summary>
            public readonly bool Magnetic;

            public BodyEntry(ManipulableBody template)
            {
                Pose = new Pose(template.transform.position, template.transform.rotation);
                Scale = template.transform.lossyScale;
                Mass = template.GetComponent<Rigidbody>().mass;
                Data = template.Data;
                Material = template.TryGetComponent(out Collider collider) ? collider.sharedMaterial : null;
                Magnetic = template.TryGetComponent(out MagnetismBody _);
            }
        }

        public int BodyCount => _bodyTemplates?.Length ?? 0;
        public int BodyCatalogId(ManipulableBody template) => _bodyTemplates == null ? 0 : Array.IndexOf(_bodyTemplates, template) + 1;
        public int SentinelCount => _sentinelCatalog != null ? _sentinelCatalog.Length
            : (_sentinelTemplates != null && _sentinelTemplates.Length > 0 ? _sentinelTemplates.Length : _sentinelTemplate ? 1 : 0);
        public BoxCollider PlayableVolume => _playableVolume;
        public Bounds PlayableBounds => _playableVolume.bounds;
        public Pose SentinelPose => TryGetSentinel(0, out SentinelEntry entry) ? entry.Pose : new Pose(Vector3.zero, Quaternion.identity);

        public readonly struct SentinelEntry
        {
            public readonly Pose Pose;
            public readonly Fracture.Contracts.EntityId Id;
            public readonly SentinelData Data;
            public readonly float Mass;
            public readonly Vector3 Scale;
            public readonly Transform Visual;
            public SentinelKind Kind => Data ? Data.Kind : SentinelKind.Sentinel;
            private readonly Transform[] _patrol;
            private readonly BoxCollider[] _zones;

            public SentinelEntry(Transform template, Fracture.Contracts.EntityId id, SentinelData data,
                Transform[] patrol, BoxCollider[] zones, Transform visual = null)
            {
                Pose = new Pose(template.position, template.rotation);
                Id = id;
                Data = data;
                // Las plantillas Offline pueden no haber recibido Awake al capturar el catálogo.
                Mass = data && data.BodyMassOverride > 0f ? data.BodyMassOverride
                    : template.TryGetComponent(out Rigidbody body) ? body.mass : 0f;
                Scale = template.lossyScale;
                Visual = visual;
                _patrol = (Transform[])patrol.Clone();
                _zones = (BoxCollider[])zones.Clone();
            }

            // ConfigureWorld copia las referencias y crea un cerebro propio. Nunca cambia la pose replicada.
            public bool Apply(SentinelController controller)
            {
                if (!controller || !controller.ConfigureWorld(_patrol, _zones, Pose, Data, Id)) return false;
                controller.transform.localScale = Scale;
                if (Mass > 0f) controller.GetComponent<Rigidbody>().mass = Mass;
                return true;
            }
        }

        // No exige activeInHierarchy en las plantillas: la composición offline debe estar apagada.
        public bool IsComplete
        {
            get
            {
                if (BodyCount == 0 || !ValidSentinels() || !ValidSentinelVisuals()
                    || !_playableVolume || !SameScene(_playableVolume)
                    || !ValidReferences(_fallZones, 1) || !ValidReferences(_spawnPoints, 3)) return false;
                if (!ValidVolume(_playableVolume)) return false;
                foreach (BoxCollider zone in _fallZones) if (!ValidVolume(zone)) return false;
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
        private bool ValidSentinelVisuals()
        {
            if (_sentinelVisualTemplates == null || _sentinelVisualTemplates.Length == 0) return true;
            if (_sentinelVisualTemplates.Length != SentinelCount) return false;
            bool legacy = _sentinelTemplates == null || _sentinelTemplates.Length == 0;
            for (int i = 0; i < _sentinelVisualTemplates.Length; ++i)
            {
                var visual = _sentinelVisualTemplates[i];
                if (!visual) continue;
                var template = legacy ? _sentinelTemplate : _sentinelTemplates[i].transform;
                if (!SameScene(visual) || visual.parent != template || !SentinelVisualPresentation.CanCopy(visual)) return false;
            }
            return true;
        }
        private bool ValidSentinels()
        {
            if (_sentinelTemplates == null || _sentinelTemplates.Length == 0)
                return !_sentinelTemplate || (SameScene(_sentinelTemplate)
                    && ValidReferences(_patrolPoints, 1) && ValidSentinelZones(_neutralizationZones, 1));
            for (int i = 0; i < _sentinelTemplates.Length; ++i)
            {
                SentinelController template = _sentinelTemplates[i];
                if (!template || !SameScene(template) || !template.Id.IsValid || !template.Data || !template.Data.IsValid
                    || !template.TryGetComponent(out Rigidbody body) || !PositiveFinite(body.mass)
                    || !ValidScale(template.transform.lossyScale)
                    || !ValidReferences(template.CapturePatrolPoints(), 1)
                    || !ValidSentinelZones(template.CaptureNeutralizationZones(), 0)) return false;
                for (int j = 0; j < i; ++j)
                    if (_sentinelTemplates[j] == template || _sentinelTemplates[j].Id == template.Id) return false;
            }
            return true;
        }
        private static bool PositiveFinite(float value) => value > 0f && !float.IsInfinity(value);
        private static bool ValidScale(Vector3 scale)
            => PositiveFinite(scale.x) && PositiveFinite(scale.y) && PositiveFinite(scale.z);
        private bool ValidSentinelZones(BoxCollider[] zones, int minimum)
        {
            if (!ValidReferences(zones, minimum)) return false;
            foreach (BoxCollider zone in zones) if (!ValidVolume(zone)) return false;
            return true;
        }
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
            if (!IsComplete) throw new InvalidOperationException("NetWorldLayout requiere catálogos válidos, patrullas, zonas, volumen y apariciones de su escena.");
            _catalog = new BodyEntry[BodyCount];
            for (int i = 0; i < _catalog.Length; ++i) _catalog[i] = new BodyEntry(_bodyTemplates[i]);
            _sentinelCatalog = new SentinelEntry[SentinelCount];
            for (int i = 0; i < _sentinelCatalog.Length; ++i)
            {
                bool legacy = _sentinelTemplates == null || _sentinelTemplates.Length == 0;
                SentinelController template = legacy ? _sentinelTemplate.GetComponent<SentinelController>() : _sentinelTemplates[i];
                _sentinelCatalog[i] = new SentinelEntry(legacy ? _sentinelTemplate : template.transform,
                    template && template.Id.IsValid ? template.Id : new Fracture.Contracts.EntityId(1000),
                    template ? template.Data : null,
                    legacy ? _patrolPoints : template.CapturePatrolPoints(),
                    legacy ? _neutralizationZones : template.CaptureNeutralizationZones(),
                    _sentinelVisualTemplates != null && _sentinelVisualTemplates.Length > 0 ? _sentinelVisualTemplates[i] : null);
            }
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
            // Siempre: un objeto de red reutilizado no debe conservar el material de otra plantilla.
            if (target.TryGetComponent(out Collider collider)) collider.sharedMaterial = entry.Material;
            return true;
        }

        public bool ConfigureSentinel(SentinelController controller)
            => TryApplySentinel(0, controller);

        public bool TryGetSentinel(int index, out SentinelEntry entry)
        {
            entry = default;
            if (index < 0 || index >= SentinelCount) return false;
            Capture();
            entry = _sentinelCatalog[index];
            return true;
        }

        public bool TryApplySentinel(int index, SentinelController controller)
            => TryGetSentinel(index, out SentinelEntry entry) && entry.Apply(controller);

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
