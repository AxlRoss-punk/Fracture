using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    public sealed class TargetSelectionTests
    {
        private readonly List<Object> _created = new List<Object>();
        private static readonly Vector3 Origin = new Vector3(1234f, 2345f, 3456f);
        private ManipulationRegistry _registry;
        private RaycastManipulationWorld _world;

        [SetUp]
        public void SetUp()
        {
            _registry = new ManipulationRegistry();
            _world = CreateObject("World").AddComponent<RaycastManipulationWorld>();
            SetField(_world, "_targetLayers", (LayerMask)(1 << 0));
            SetField(_world, "_solidLayers", (LayerMask)~0);
            _world.Initialize(_registry);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; --i)
                if (_created[i])
                    Object.DestroyImmediate(_created[i]);
            _created.Clear();
            _registry.Dispose();
            UnityEngine.Physics.SyncTransforms();
        }

        private GameObject CreateObject(string name)
        {
            var go = new GameObject(name);
            _created.Add(go);
            go.transform.position = Origin;
            return go;
        }

        private GameObject Box(float distance, bool rigidbody = false, bool manipulable = false)
        {
            GameObject go = CreateObject("Box");
            go.transform.position += Vector3.forward * distance;
            go.AddComponent<BoxCollider>();
            if (rigidbody || manipulable)
                go.AddComponent<Rigidbody>().isKinematic = true;
            if (manipulable)
                go.AddComponent<ManipulableBody>();
            return go;
        }

        private TargetQueryResult Query(float range = 10f,
            ManipulationCapabilities capabilities = ManipulationCapabilities.Push)
        {
            UnityEngine.Physics.SyncTransforms();
            return _world.Query(new TargetQuery(Origin, Vector3.forward, range, capabilities));
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }

        // En EditMode Unity no ejecuta OnEnable/OnDisable de scripts sin [ExecuteAlways],
        // y SendMessage dispara la aserción interna 'ShouldRunBehaviour()'; se invoca directo.
        private static void CallLifecycle(Behaviour target, string method)
        {
            MethodInfo info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(info, Is.Not.Null, method);
            info.Invoke(target, null);
        }

        private LocalTargetSelector Selector()
        {
            AbilityData data = ScriptableObject.CreateInstance<AbilityData>();
            _created.Add(data);
            var selector = CreateObject("Selector").AddComponent<LocalTargetSelector>();
            selector.Initialize(_world, selector.transform, data);
            return selector;
        }

        private static void Refresh(LocalTargetSelector selector)
        {
            UnityEngine.Physics.SyncTransforms();
            selector.RefreshSelection();
        }

        [Test]
        public void ValidTarget_ReportsBodyIdentityAndSurfaceDistance()
        {
            ManipulableBody body = Box(4f, manipulable: true).GetComponent<ManipulableBody>();
            TargetQueryResult result = Query();
            Assert.That(result.Reason, Is.EqualTo(TargetQueryReason.Valid));
            Assert.That(result.Target, Is.SameAs(body));
            Assert.That(result.TargetId.IsValid, Is.True);
            Assert.That(result.Distance, Is.EqualTo(3.5f).Within(0.001f));
        }

        [Test]
        public void EmptyRay_ReportsNoTarget()
            => Assert.That(Query().Reason, Is.EqualTo(TargetQueryReason.NoTarget));

        [Test]
        public void WallInFront_BlocksBodyEvenOnDifferentLayer()
        {
            Box(5f, manipulable: true);
            Box(2f).layer = 2;
            TargetQueryResult result = Query();
            Assert.That(result.Reason, Is.EqualTo(TargetQueryReason.BlockedByGeometry));
            Assert.That(result.Target, Is.Null);
        }

        [Test]
        public void TargetBeyondRange_IsNotSelected()
        {
            Box(8f, manipulable: true);
            TargetQueryResult result = Query(5f);
            Assert.That(result.Reason, Is.EqualTo(TargetQueryReason.OutOfRange));
            Assert.That(result.Target, Is.Null);
        }

        [Test]
        public void RangeIncludesSurfaceAtExactBoundary()
        {
            Box(5.5f, manipulable: true);
            Assert.That(Query(5f).IsValid, Is.True);
        }

        [Test]
        public void RigidbodyWithoutManipulableBody_BlocksTargetsBehindIt()
        {
            Box(2f, rigidbody: true);
            Box(4f, manipulable: true);
            Assert.That(Query().Reason, Is.EqualTo(TargetQueryReason.BlockedByGeometry));
        }

        [Test]
        public void TriggersAreIgnored_IndependentlyOfGlobalSetting()
        {
            bool original = UnityEngine.Physics.queriesHitTriggers;
            try
            {
                UnityEngine.Physics.queriesHitTriggers = true;
                Box(2f).GetComponent<BoxCollider>().isTrigger = true;
                ManipulableBody body = Box(4f, manipulable: true).GetComponent<ManipulableBody>();
                Assert.That(Query().Target, Is.SameAs(body));
            }
            finally
            {
                UnityEngine.Physics.queriesHitTriggers = original;
            }
        }

        [Test]
        public void ColliderOnChild_ResolvesAttachedRigidbody()
        {
            GameObject parent = CreateObject("Body");
            parent.AddComponent<Rigidbody>().isKinematic = true;
            ManipulableBody body = parent.AddComponent<ManipulableBody>();
            GameObject child = Box(4f);
            child.transform.SetParent(parent.transform, true);
            Assert.That(Query().Target, Is.SameAs(body));
        }

        [Test]
        public void ManipulableOnUnpermittedLayer_BlocksRatherThanSelects()
        {
            Box(4f, manipulable: true).layer = 2;
            Assert.That(Query().Reason, Is.EqualTo(TargetQueryReason.BlockedByGeometry));
        }

        [Test]
        public void DisabledManipulableBody_IsNotSelected()
        {
            Box(4f, manipulable: true).GetComponent<ManipulableBody>().enabled = false;
            Assert.That(Query().Reason, Is.EqualTo(TargetQueryReason.BlockedByGeometry));
        }

        [TestCase(ManipulationCapabilities.Push, ManipulationCapabilities.Push, TargetQueryReason.Valid)]
        [TestCase(ManipulationCapabilities.Push, ManipulationCapabilities.Gravity, TargetQueryReason.MissingCapability)]
        [TestCase(ManipulationCapabilities.Gravity, ManipulationCapabilities.Push, TargetQueryReason.MissingCapability)]
        [TestCase(ManipulationCapabilities.Gravity, ManipulationCapabilities.Gravity, TargetQueryReason.Valid)]
        [TestCase(ManipulationCapabilities.None, ManipulationCapabilities.Push, TargetQueryReason.MissingCapability)]
        [TestCase(ManipulationCapabilities.Push | ManipulationCapabilities.Gravity,
            ManipulationCapabilities.Push | ManipulationCapabilities.Gravity, TargetQueryReason.Valid)]
        [TestCase(ManipulationCapabilities.Push,
            ManipulationCapabilities.Push | ManipulationCapabilities.Gravity, TargetQueryReason.MissingCapability)]
        public void RequiredCapabilities_AreCheckedAsFlags(ManipulationCapabilities available,
            ManipulationCapabilities required, TargetQueryReason expected)
        {
            ManipulableBody body = Box(4f, manipulable: true).GetComponent<ManipulableBody>();
            SetField(body, "_capabilities", available);
            Assert.That(Query(capabilities: required).Reason, Is.EqualTo(expected));
        }

        [Test]
        public void Registry_AssignsUniqueStableIdsAndNeverReusesRemovedId()
        {
            ManipulableBody first = Box(2f, manipulable: true).GetComponent<ManipulableBody>();
            ManipulableBody second = Box(4f, manipulable: true).GetComponent<ManipulableBody>();
            EntityId firstId = _registry.Register(first);
            EntityId secondId = _registry.Register(second);
            Assert.That(firstId.IsValid && secondId.IsValid, Is.True);
            Assert.That(firstId, Is.Not.EqualTo(secondId));
            Assert.That(_registry.Register(first), Is.EqualTo(firstId));
            _registry.Unregister(first);
            Assert.That(first.Id.IsValid, Is.False);
            EntityId replacementId = _registry.Register(first);
            Assert.That(replacementId, Is.Not.EqualTo(firstId));
            Assert.That(replacementId, Is.Not.EqualTo(secondId));
        }

        [Test]
        public void Registry_DisposeInvalidatesBodies()
        {
            ManipulableBody body = Box(2f, manipulable: true).GetComponent<ManipulableBody>();
            _registry.Register(body);
            _registry.Dispose();
            Assert.That(body.Id.IsValid, Is.False);
        }

        [Test]
        public void SelectionEvent_OnlyChangesForIdentityOrReason_NotHitPoint()
        {
            GameObject first = Box(4f, manipulable: true);
            LocalTargetSelector selector = Selector();
            var changes = new List<TargetSelectionChanged>();
            selector.TargetSelectionChanged += changes.Add;
            Refresh(selector);
            Refresh(selector);
            first.transform.position += Vector3.right * 0.1f;
            Refresh(selector);
            Assert.That(changes.Count, Is.EqualTo(1));
            Assert.That(selector.CurrentTarget, Is.SameAs(first.GetComponent<ManipulableBody>()));

            first.transform.position += Vector3.right * 2f;
            GameObject second = Box(6f, manipulable: true);
            Refresh(selector);
            Assert.That(changes.Count, Is.EqualTo(2));
            Assert.That(changes[1].PreviousId, Is.EqualTo(changes[0].Current.TargetId));
            Assert.That(selector.CurrentTarget, Is.SameAs(second.GetComponent<ManipulableBody>()));
            Object.DestroyImmediate(second);
            Refresh(selector);
            Refresh(selector);
            Assert.That(changes.Count, Is.EqualTo(3));
            Assert.That(selector.Current.Reason, Is.EqualTo(TargetQueryReason.NoTarget));
            Assert.That(selector.CurrentTarget, Is.Null);
        }

        [Test]
        public void SelectionEvent_ReportsReasonChangesWithoutFrameSpam()
        {
            Box(4f, manipulable: true);
            LocalTargetSelector selector = Selector();
            int count = 0;
            selector.TargetSelectionChanged += _ => ++count;
            Refresh(selector);
            Box(2f);
            Refresh(selector);
            Refresh(selector);
            Assert.That(count, Is.EqualTo(2));
            Assert.That(selector.Current.Reason, Is.EqualTo(TargetQueryReason.BlockedByGeometry));
        }

        [Test]
        public void DisableSelector_ClearsSelectionOnce()
        {
            Box(4f, manipulable: true);
            LocalTargetSelector selector = Selector();
            Refresh(selector);
            int count = 0;
            selector.TargetSelectionChanged += _ => ++count;
            selector.enabled = false;
            Refresh(selector);
            Assert.That(count, Is.EqualTo(1));
            Assert.That(selector.CurrentTarget, Is.Null);
        }

        [Test]
        public void AbilityAssetRange_IsUsedBySelector()
        {
            Box(4f, manipulable: true);
            LocalTargetSelector selector = Selector();
            AbilityData data = ScriptableObject.CreateInstance<AbilityData>();
            _created.Add(data);
            SetField(data, "_range", 2f);
            selector.SetAbility(data);
            Refresh(selector);
            Assert.That(selector.Current.Reason, Is.EqualTo(TargetQueryReason.OutOfRange));
        }

        [Test]
        public void Highlight_DeselectionPreservesCurrentGravityEmissionAndOriginalBaseColor()
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            _created.Add(material);
            GameObject box = Box(4f, manipulable: true);
            var renderer = box.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            int baseColor = Shader.PropertyToID("_BaseColor");
            int emission = Shader.PropertyToID("_EmissionColor");
            var block = new MaterialPropertyBlock();
            block.SetColor(baseColor, Color.magenta);
            renderer.SetPropertyBlock(block);
            LocalTargetSelector selector = Selector();
            var highlighter = CreateObject("Highlight").AddComponent<TargetHighlighter>();
            SetField(highlighter, "_selector", selector);
            CallLifecycle(highlighter, "OnEnable");
            Refresh(selector);
            // El escritor de gravedad modifica emisión mientras el resaltado está activo.
            renderer.GetPropertyBlock(block, 0);
            block.SetColor(emission, Color.blue * 2f);
            renderer.SetPropertyBlock(block, 0);
            selector.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Refresh(selector);
            renderer.GetPropertyBlock(block, 0);
            Assert.That(block.GetColor(baseColor), Is.EqualTo(Color.magenta));
            Assert.That(block.GetColor(emission), Is.EqualTo(Color.blue * 2f));
            // Al terminar el efecto no debe reaparecer la emisión guardada al seleccionar.
            renderer.GetPropertyBlock(block, 0);
            block.SetColor(emission, Color.black);
            renderer.SetPropertyBlock(block, 0);
            selector.transform.rotation = Quaternion.identity;
            Refresh(selector);
            CallLifecycle(highlighter, "OnDisable");
            renderer.GetPropertyBlock(block, 0);
            Assert.That(block.GetColor(emission), Is.EqualTo(Color.black));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Highlight_RestoresExistingMaterialBlockOnDeselectionDestructionAndDisable(bool perMaterial)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(shader, Is.Not.Null, "El proyecto requiere URP Lit para esta prueba visual.");
            var material = new Material(shader);
            _created.Add(material);
            GameObject box = Box(4f, manipulable: true);
            MeshRenderer renderer = box.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            int colorId = Shader.PropertyToID("_BaseColor");
            var original = new MaterialPropertyBlock();
            original.SetColor(colorId, Color.magenta);
            if (perMaterial)
                renderer.SetPropertyBlock(original, 0);
            else
                renderer.SetPropertyBlock(original);

            LocalTargetSelector selector = Selector();
            GameObject presentation = CreateObject("Highlight");
            presentation.SetActive(false);
            TargetHighlighter highlighter = presentation.AddComponent<TargetHighlighter>();
            SetField(highlighter, "_selector", selector);
            presentation.SetActive(true);
            // Conducir explícitamente el ciclo visual en EditMode, sin entrar en Play.
            CallLifecycle(highlighter, "OnEnable");
            Refresh(selector);
            var observed = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(observed, 0);
            Assert.That(observed.GetColor(colorId), Is.EqualTo(Color.cyan));
            Assert.That(renderer.sharedMaterial, Is.SameAs(material));

            selector.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Refresh(selector);
            if (perMaterial)
                renderer.GetPropertyBlock(observed, 0);
            else
            {
                renderer.GetPropertyBlock(observed, 0);
                Assert.That(observed.isEmpty, Is.True);
                renderer.GetPropertyBlock(observed);
            }
            Assert.That(observed.GetColor(colorId), Is.EqualTo(Color.magenta));

            selector.transform.rotation = Quaternion.identity;
            Refresh(selector);
            // Destruir el componente no destruye el renderer: también debe restaurarlo.
            Object.DestroyImmediate(box.GetComponent<ManipulableBody>());
            Refresh(selector);
            if (perMaterial)
                renderer.GetPropertyBlock(observed, 0);
            else
                renderer.GetPropertyBlock(observed);
            Assert.That(observed.GetColor(colorId), Is.EqualTo(Color.magenta));

            box.AddComponent<ManipulableBody>();
            Refresh(selector);
            highlighter.enabled = false;
            CallLifecycle(highlighter, "OnDisable");
            if (perMaterial)
                renderer.GetPropertyBlock(observed, 0);
            else
                renderer.GetPropertyBlock(observed);
            Assert.That(observed.GetColor(colorId), Is.EqualTo(Color.magenta));
        }
    }
}
