using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    /// <summary>Perfil real de D-048 y adaptadores físicos existentes. Claude ejecuta en EditMode.</summary>
    public sealed class GuardianTests
    {
        private GameObject _root;
        private SentinelData _guardian, _standard;
        private AbilityData _push, _gravity;
        private ManipulationRegistry _registry;
        private RaycastManipulationWorld _world;
        private ulong _sequence;
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        private GameObject Child(string name)
        { var go = new GameObject(name); go.transform.SetParent(_root.transform, false); return go; }

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("Guardián D-048"); _root.transform.position = new Vector3(10000, 0, 10000);
            _guardian = AssetDatabase.LoadAssetAtPath<SentinelData>("Assets/_SO/AI/SentinelData_Guardian.asset");
            _standard = AssetDatabase.LoadAssetAtPath<SentinelData>("Assets/_SO/AI/SentinelData_Default.asset");
            _push = AssetDatabase.LoadAssetAtPath<AbilityData>("Assets/_SO/Gameplay/AbilityData_Empuje.asset");
            _gravity = AssetDatabase.LoadAssetAtPath<AbilityData>("Assets/_SO/Gameplay/AbilityData_Gravedad.asset");
            Assert.That(_guardian && _standard && _push && _gravity, Is.True);
            _registry = new ManipulationRegistry();
            _world = _root.AddComponent<RaycastManipulationWorld>();
            Set(_world, "_targetLayers", (LayerMask)((1 << 8) | (1 << 10)));
            Set(_world, "_solidLayers", (LayerMask)~((1 << 9) | (1 << 11) | (1 << 2)));
            _world.Initialize(_registry); _sequence = 0;
        }
        [TearDown]
        public void TearDown()
        { _world.Release(); _registry.Dispose(); Object.DestroyImmediate(_root); }

        private SentinelController Actor(SentinelData data, float x = 0)
        {
            var go = Child("Actor sin identidad por nombre"); go.SetActive(false); go.layer = 10;
            go.transform.localPosition = Vector3.right * x;
            go.AddComponent<NavMeshAgent>().enabled = false;
            go.AddComponent<Rigidbody>().mass = 60; // Prefab original; el perfil aplica 80 sin tocarlo.
            var shape = go.AddComponent<CapsuleCollider>(); shape.center = Vector3.up * .95f;
            shape.height = 1.9f; shape.radius = .45f;
            go.AddComponent<ManipulableBody>();
            var controller = go.AddComponent<SentinelController>();
            Set(controller, "_data", data); Set(controller, "_entityId", (ulong)(1002 + x));
            Set(controller, "_patrolPoints", new[] { go.transform });
            go.SetActive(true);
            typeof(SentinelController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(controller, null);
            _registry.Register(go.GetComponent<ManipulableBody>());
            return controller;
        }
        private void Apply(SentinelController actor, AbilityData ability, double time = 0)
        {
            var body = actor.GetComponent<ManipulableBody>();
            UnityEngine.Physics.SyncTransforms();
            var query = new TargetQuery(actor.transform.position + new Vector3(0, .9f, -3), Vector3.forward,
                ability.Range, ability.Capability);
            var command = new ValidatedManipulation(new CommandId(new PlayerId(1), ++_sequence, 1), body.Id,
                query, actor.transform.position, ability.Impulse, ability.MaxSpeed, ability.MaxMass, 0, time: time,
                duration: ability.Duration, gravityFactor: ability.GravityFactor, maxRiseSpeed: ability.MaxRiseSpeed,
                additionalDamping: ability.AdditionalDamping, referenceMass: ability.ReferenceMass, minRiseScale: ability.MinRiseScale);
            Assert.That(_world.Apply(command).Accepted, Is.True);
        }

        [Test]
        public void RealProfileChangesOnlyTypeMassAndSpeedsAndStaysManipulable()
        {
            Assert.That(_guardian.IsValid && _standard.IsValid, Is.True);
            Assert.That(_guardian.Kind, Is.EqualTo(SentinelKind.Guardian));
            Assert.That(_standard.Kind, Is.EqualTo(SentinelKind.Sentinel));
            Assert.That(_standard.BodyMassOverride, Is.Zero, "Los Centinelas existentes conservan la masa del prefab.");
            Assert.That(_guardian.BodyMassOverride, Is.EqualTo(80).And.LessThanOrEqualTo(_push.MaxMass).And.LessThanOrEqualTo(_gravity.MaxMass));
            Assert.That(_guardian.PatrolSpeed, Is.EqualTo(1.25f).And.LessThan(_standard.PatrolSpeed));
            Assert.That(_guardian.ChaseSpeed, Is.EqualTo(2.2f).And.LessThan(_standard.ChaseSpeed));
            foreach (var field in typeof(SentinelData).GetFields(BindingFlags.NonPublic | BindingFlags.Instance))
                if (field.IsDefined(typeof(SerializeField), false) && field.Name != "_kind" && field.Name != "_bodyMassOverride"
                    && field.Name != "_patrolSpeed" && field.Name != "_chaseSpeed")
                    Assert.That(field.GetValue(_guardian), Is.EqualTo(field.GetValue(_standard)), field.Name);
        }

        [TestCase(0f), TestCase(-1f), TestCase(float.NaN), TestCase(float.PositiveInfinity)]
        public void GuardianRejectsMissingNegativeOrNonFiniteMass(float mass)
        {
            var copy = Object.Instantiate(_guardian);
            try { Set(copy, "_bodyMassOverride", mass); Assert.That(copy.IsValid, Is.False); }
            finally { Object.DestroyImmediate(copy); }
        }
        [Test]
        public void UnknownKindIsInvalid()
        {
            var copy = Object.Instantiate(_guardian);
            try { Set(copy, "_kind", (SentinelKind)42); Assert.That(copy.IsValid, Is.False); }
            finally { Object.DestroyImmediate(copy); }
        }

        [Test]
        public void SameRealImpulseProducesNonzeroSmallerGuardianVelocityWithoutMultiplier()
        {
            var standard = Actor(_standard); var guardian = Actor(_guardian, 4);
            Apply(standard, _push); Apply(guardian, _push);
            Assert.That(standard.GetComponent<Rigidbody>().linearVelocity.z, Is.EqualTo(_push.Impulse / 60).Within(.00001)); // D-063: 100 / 60
            Assert.That(guardian.GetComponent<Rigidbody>().linearVelocity.z, Is.EqualTo(_push.Impulse / 80).Within(.00001)); // D-063: masa de perfil 80
        }
        [Test]
        public void RealGravityUsesMassForBothAccelerationAndRiseLimit()
        {
            var standard = Actor(_standard); var guardian = Actor(_guardian, 4);
            Apply(standard, _gravity); Apply(guardian, _gravity);
            _registry.Simulate(new SimulationStep(1, .02f, .02));
            float standardSpeed = standard.GetComponent<Rigidbody>().linearVelocity.y;
            Assert.That(guardian.GetComponent<Rigidbody>().linearVelocity.y, Is.EqualTo(standardSpeed * .75f).Within(.000001));
            for (ulong tick = 2; tick <= 200; ++tick) _registry.Simulate(new SimulationStep(tick, .02f, tick * .02));
            Assert.That(standard.GetComponent<Rigidbody>().linearVelocity.y, Is.EqualTo(.5f * 25 / 60).Within(.000001));
            Assert.That(guardian.GetComponent<Rigidbody>().linearVelocity.y, Is.EqualTo(.15625f).Within(.000001));
        }

        [TestCase(10f, 3.99f, false), TestCase(10f, 4f, true), TestCase(10f, 8f, true)]
        [TestCase(25f, 1.6f, true), TestCase(60f, .99f, false), TestCase(60f, 1f, true)]
        [TestCase(4f, 100f, false), TestCase(5f, 8f, true), TestCase(80f, 0f, false)]
        public void EnvironmentalImpactUsesGuardianThresholds(float mass, float normalSpeed, bool expected)
            => Assert.That(SentinelImpactRules.IsNeutralizingImpact(mass, normalSpeed, _guardian), Is.EqualTo(expected));

        [Test]
        public void RepeatingPushAndGravityNeverAccumulatesNeutralization()
        {
            var guardian = Actor(_guardian); guardian.AdvanceGuardianEncounter(true);
            int neutralizations = 0; guardian.Neutralized += _ => ++neutralizations;
            for (ulong tick = 1; tick <= 20; ++tick)
            {
                Apply(guardian, tick % 2 == 0 ? _gravity : _push);
                guardian.Simulate(new SimulationStep(tick, .02f, tick * .02));
            }
            Assert.That(guardian.State, Is.EqualTo(SentinelState.Manipulated));
            Assert.That(neutralizations, Is.Zero);
            float ownCollision = SentinelImpactRules.ImpactorNormalSpeed(Vector3.forward, Vector3.forward,
                Vector3.forward, Vector3.back);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(10, ownCollision, _guardian), Is.False,
                "Lanzar el Guardián contra una caja quieta tampoco basta.");
        }
        [Test]
        public void WindStillRejectsActors()
        {
            var guardian = Actor(_guardian); guardian.PrepareForManipulation(ManipulationCapabilities.Push);
            var standard = Actor(_standard, 4); standard.PrepareForManipulation(ManipulationCapabilities.Push);
            foreach (var actor in new[] { guardian, standard })
            {
                var accidentalWind = actor.gameObject.AddComponent<WindBody>();
                Assert.That(accidentalWind.IsAvailable, Is.False, "Incluso un WindBody añadido por error no incluye actores.");
            }
        }
        [Test]
        public void RecognizedFallNeutralizesPermanentlyAndRetainsOnlyEnvironmentAndBoxCollisions()
        {
            var guardian = Actor(_guardian);
            var inactiveShape = Child("Forma inactiva"); inactiveShape.transform.SetParent(guardian.transform, false);
            inactiveShape.AddComponent<BoxCollider>(); inactiveShape.SetActive(false);
            Set(guardian, "_colliders", guardian.GetComponentsInChildren<Collider>(true));
            var zone = Child("Caída reconocida").AddComponent<BoxCollider>(); zone.isTrigger = true; zone.size = Vector3.one * 4;
            Set(guardian, "_neutralizationZones", new[] { zone }); UnityEngine.Physics.SyncTransforms();
            guardian.Simulate(new SimulationStep(1, .02f, .02));
            Assert.That(guardian.State, Is.EqualTo(SentinelState.Neutralized));
            guardian.ForgetTarget(_root.transform, new SimulationStep(2, .02f, 10));
            guardian.AdvanceGuardianEncounter(true); guardian.Simulate(new SimulationStep(3, .02f, 11));
            Assert.That(guardian.State, Is.EqualTo(SentinelState.Neutralized));
            Assert.That(guardian.PrepareForManipulation(ManipulationCapabilities.Push), Is.False);
            foreach (var shape in guardian.GetComponentsInChildren<Collider>(true))
            { Assert.That(shape.enabled, Is.True); Assert.That(shape.gameObject.layer, Is.EqualTo(_guardian.NeutralizedBodyLayer)); }
            Assert.That(UnityEngine.Physics.GetIgnoreLayerCollision(_guardian.NeutralizedBodyLayer, 9), Is.True, "Jugador N2, capa 9.");
            Assert.That(UnityEngine.Physics.GetIgnoreLayerCollision(_guardian.NeutralizedBodyLayer, 8), Is.False, "Cajas N2, capa 8.");
            Assert.That(UnityEngine.Physics.GetIgnoreLayerCollision(_guardian.NeutralizedBodyLayer, 0), Is.False, "Entorno.");
        }
        [Test]
        public void GuardianWaitsForN2R1AndRemainsReleasedWhenReceiverIsEmptied()
        {
            var guardian = Actor(_guardian); var standard = Actor(_standard, 4);
            Assert.That(guardian.EncounterActive, Is.False);
            guardian.AdvanceGuardianEncounter(false); standard.AdvanceGuardianEncounter(false);
            Assert.That(guardian.EncounterActive, Is.False); Assert.That(standard.EncounterActive, Is.True);
            Assert.That(guardian.CanCatchTarget(_root.transform, _root.transform.position), Is.False);
            guardian.AdvanceGuardianEncounter(true); guardian.AdvanceGuardianEncounter(false);
            Assert.That(guardian.EncounterActive, Is.True);
        }
        [Test]
        public void TypeMarkerDoesNotEnableProxyPhysicsNavigationOrAdhesion()
        {
            var guardian = Actor(_guardian); guardian.enabled = false;
            var marker = Child("Armadura pesada"); marker.transform.SetParent(guardian.transform, false);
            var presenter = guardian.gameObject.AddComponent<SentinelStatePresenter>();
            Set(presenter, "_guardianMarker", marker); Set(presenter, "_externalPresentation", true);
            presenter.SetKind(SentinelKind.Guardian); Assert.That(marker.activeSelf, Is.True);
            presenter.SetState(SentinelState.Neutralized); guardian.PresentAdhesion(MagneticPolarity.Negative, 201);
            Assert.That(marker.activeSelf, Is.True, "El tipo no reutiliza el visor de estado ni el signo.");
            Assert.That(guardian.GetComponent<Rigidbody>().isKinematic, Is.True);
            Assert.That(guardian.GetComponent<NavMeshAgent>().enabled, Is.False);
            Assert.That(guardian.IsAdhered, Is.False);
            presenter.SetKind(SentinelKind.Sentinel); Assert.That(marker.activeSelf, Is.False);
        }
        [Test]
        public void SentinelVisualIsHiddenOnlyForTheGuardian()
        {
            var guardian = Actor(_guardian); guardian.enabled = false;
            var marker = Child("Armadura pesada"); marker.transform.SetParent(guardian.transform, false);
            var visual = Child("Visual_Centinela"); visual.transform.SetParent(guardian.transform, false);
            var presenter = guardian.gameObject.AddComponent<SentinelStatePresenter>();
            Set(presenter, "_guardianMarker", marker); Set(presenter, "_sentinelVisual", visual); Set(presenter, "_externalPresentation", true);
            presenter.SetKind(SentinelKind.Guardian);
            Assert.That(visual.activeSelf, Is.False, "El Guardián no muestra la malla del Centinela común.");
            Assert.That(marker.activeSelf, Is.True);
            presenter.SetKind(SentinelKind.Sentinel);
            Assert.That(visual.activeSelf, Is.True); Assert.That(marker.activeSelf, Is.False);
        }

        [Test]
        public void VisorFollowsGuardianHeadAndReturnsForCommonSentinel()
        {
            var guardian = Actor(_guardian); guardian.enabled = false;
            var marker = Child("Armadura pesada"); marker.transform.SetParent(guardian.transform, false);
            var anchor = Child("Visor_Ancla"); anchor.transform.SetParent(marker.transform, false);
            anchor.transform.localPosition = new Vector3(.05f, 1.4f, .6f);
            anchor.transform.localRotation = Quaternion.Euler(80f, 10f, 0f);
            var visorObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder); visorObject.name = "Visor";
            visorObject.transform.SetParent(guardian.transform, false);
            visorObject.transform.localPosition = new Vector3(0f, 1.425f, .455f);
            visorObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var presenter = guardian.gameObject.AddComponent<SentinelStatePresenter>();
            Set(presenter, "_visor", visorObject.GetComponent<Renderer>()); Set(presenter, "_guardianMarker", marker);
            Set(presenter, "_guardianVisorAnchor", anchor.transform); Set(presenter, "_externalPresentation", true);
            var lateUpdate = typeof(SentinelStatePresenter).GetMethod("LateUpdate",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            // EditMode no ejecuta el ciclo de vida: OnEnable prepara el bloque de propiedades y captura la pose.
            typeof(SentinelStatePresenter).GetMethod("OnEnable",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(presenter, null);

            presenter.SetKind(SentinelKind.Guardian);
            lateUpdate.Invoke(presenter, null);
            Assert.That(Vector3.Distance(visorObject.transform.position, anchor.transform.position), Is.LessThan(1e-4f),
                "El visor acompaña la cabeza animada del Guardián.");
            Assert.That(Quaternion.Angle(visorObject.transform.rotation, anchor.transform.rotation), Is.LessThan(.01f));

            presenter.SetKind(SentinelKind.Sentinel);
            lateUpdate.Invoke(presenter, null);
            Assert.That(Vector3.Distance(visorObject.transform.localPosition, new Vector3(0f, 1.425f, .455f)), Is.LessThan(1e-4f),
                "El Centinela común recupera el visor del prefab.");
            Assert.That(Quaternion.Angle(visorObject.transform.localRotation, Quaternion.Euler(90f, 0f, 0f)), Is.LessThan(.01f));
        }
    }
}
