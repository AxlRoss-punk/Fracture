using System;
using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    /// <summary>Adaptadores reales, sin abrir un runner. La prueba de host/cliente conectado corresponde a QA.</summary>
    public sealed class DeviceAssemblyAdapterTests
    {
        private GameObject _root;
        private DeviceAssemblyData _data;
        private DeviceAssemblySceneConfig _config;
        private DeviceAssemblyRules _rules;
        private readonly List<Object> _assets = new List<Object>();
        private readonly object _owner = new object();
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        private static void Call(object target, string method, params object[] args)
            => target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args);
        private static Type Offline(string name) => Type.GetType("Fracture.Offline." + name + ", Fracture.Offline", true);
        private T Asset<T>() where T : ScriptableObject
        { var result = ScriptableObject.CreateInstance<T>(); _assets.Add(result); return result; }
        private GameObject Child(string name, Vector3 position = default)
        { var go = new GameObject(name); go.transform.SetParent(_root.transform, false); go.transform.localPosition = position; return go; }
        private void Publish(DeviceAssemblySnapshot state) => _config.Publish(_owner, state);
        private void Bind(LevelId level = LevelId.N1)
        {
            _config.Release(_owner);
            _rules = new DeviceAssemblyRules(_data.CreateCatalog(), level, DeviceAssemblySceneConfig.NextEpoch());
            Set(_config, "_level", level);
            _rules.ObservePlayer(new PlayerId(1), 1, true); _rules.ObservePlayer(new PlayerId(2), 1, true);
            _config.Bind(_owner, _rules.Snapshot, request => _rules.TryCollect(request));
            _rules.SnapshotChanged += Publish;
        }
        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("D-051 adaptadores"); _root.transform.position = new Vector3(10000, 0, 10000);
            _data = Asset<DeviceAssemblyData>(); _config = _root.AddComponent<DeviceAssemblySceneConfig>(); Set(_config, "_data", _data); Bind();
        }
        [TearDown]
        public void TearDown()
        {
            _rules.SnapshotChanged -= Publish; _config.Release(_owner); Object.DestroyImmediate(_root);
            foreach (var asset in _assets) Object.DestroyImmediate(asset); _assets.Clear();
        }
        private DevicePiecePickup Piece(long id = 1001)
        {
            var go = Child("Recogible", new Vector3(0, 1, 4)); go.AddComponent<BoxCollider>();
            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube); visual.transform.SetParent(go.transform, false);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            var piece = go.AddComponent<DevicePiecePickup>(); Set(piece, "_config", _config); Set(piece, "_pieceId", id); Set(piece, "_visual", visual);
            Call(piece, "OnDisable"); Call(piece, "OnEnable"); return piece;
        }
        private InteractionService Interactions()
            => new InteractionService(new PlayerId(1), _root.AddComponent<RaycastInteractionWorld>(), 5f);
        private InteractionResult Interact(InteractionService service, ulong tick, DevicePickupIntent? intent = null)
        {
            UnityEngine.Physics.SyncTransforms();
            return service.Simulate(new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0, interactHeld: true), service.Generation,
                _root.transform.position + Vector3.up, Vector3.forward, new SimulationStep(tick, .02f, tick * .02), intent);
        }
        private Behaviour Driver()
        {
            var driver = (Behaviour)_root.AddComponent(Offline("OfflineSimulationDriver"));
            Set(driver, "_deviceRules", _rules);
            Set(driver, "<Abilities>k__BackingField", new AbilityService(new PlayerId(1), new CountingWorld(), Asset<AbilityData>()));
            return driver;
        }
        [TestCase(false, false, MagneticPolarity.Positive)] [TestCase(false, false, MagneticPolarity.Negative)]
        [TestCase(true, false, MagneticPolarity.Positive)] [TestCase(false, true, MagneticPolarity.Positive)]
        public void SeparateOfflineMagnetismAdapterRejectsChargeBothSignsRemoveAndResetUntilCore(bool remove, bool reset, MagneticPolarity sign)
        {
            Bind(LevelId.N2); Driver();
            var input = Child("Entrada").AddComponent<PlayerInputReader>(); input.SetDevicePermissions(_rules.Snapshot);
            var anchor = Child("Ancla", new Vector3(5, 1, 4)).AddComponent<MagnetismAnchor>();
            var mechanism = Child("Mecanismo", Vector3.right * 10).AddComponent<MagnetismMechanism>();
            var panel = Child("Panel"); panel.transform.SetParent(mechanism.transform, false); Set(mechanism, "_panel", panel.transform);
            var config = Child("Magnetismo").AddComponent<MagnetismSceneConfig>(); Set(config, "_data", Asset<MagnetismData>());
            Set(config, "_anchor", anchor); Set(config, "_mechanism", mechanism);
            var body = Child("Metal", new Vector3(0, 1, 4)).AddComponent<MagnetismBody>(); body.gameObject.AddComponent<BoxCollider>(); body.Body.useGravity = false;
            Set(config, "_offlineBodies", new[] { body });
            using (var registry = new ManipulationRegistry())
            {
                registry.Register(body.GetComponent<ManipulableBody>()); UnityEngine.Physics.SyncTransforms();
                var adapter = (Behaviour)_root.AddComponent(Offline("OfflineMagnetismComposition"));
                adapter.GetType().GetMethod("Initialize").Invoke(adapter, new object[] { input, 1 });
                var simulation = (MagnetismSimulation)adapter.GetType().GetField("_simulation", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(adapter);
                Assert.That(simulation, Is.Not.Null);
                var frame = new PlayerInputFrame(default, 0, 0, false, false, 0, !remove && !reset, 1,
                    AbilityKind.Magnetism, magneticPolarity: sign, magnetismRemovePressed: remove, magnetismResetPressed: reset);
                var args = new object[] { frame, _root.transform.position + Vector3.up, Vector3.forward };
                adapter.GetType().GetMethod("Submit").Invoke(adapter, args);
                var pending = (System.Collections.ICollection)typeof(MagnetismSimulation).GetField("_pending", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(simulation);
                Assert.That(pending.Count, Is.Zero);
                DeviceTestData.Collect(_rules, 2001);
                adapter.GetType().GetMethod("Submit").Invoke(adapter, args);
                Assert.That(pending.Count, Is.EqualTo(1));
                adapter.GetType().GetMethod("Shutdown").Invoke(adapter, null);
            }
        }
        [Test]
        public void SeparateOfflineWindAdapterRejectsUntilCoreThenAcceptsWithoutChangingLifeActivity()
        {
            Bind(LevelId.N3); var driver = Driver();
            var input = Child("Entrada").AddComponent<PlayerInputReader>(); input.SetDevicePermissions(_rules.Snapshot);
            var config = Child("Viento").AddComponent<WindSceneConfig>(); Set(config, "_data", Asset<WindData>());
            var body = Child("Objeto", new Vector3(0, 1, 4)).AddComponent<WindBody>(); body.gameObject.AddComponent<BoxCollider>(); body.Body.useGravity = false;
            Set(config, "_offlineBodies", new[] { body });
            using (var registry = new ManipulationRegistry())
            {
                registry.Register(body.Manipulable); UnityEngine.Physics.SyncTransforms();
                var adapter = (Behaviour)_root.AddComponent(Offline("OfflineWindComposition"));
                adapter.GetType().GetMethod("Initialize").Invoke(adapter, new object[] { input, 1 });
                var simulation = (WindSimulation)adapter.GetType().GetField("_simulation", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(adapter);
                Assert.That(simulation, Is.Not.Null);
                var frame = new PlayerInputFrame(default, 0, 0, false, false, 0, true, 1, AbilityKind.Wind);
                var args = new object[] { frame, _root.transform.position + Vector3.up, Vector3.forward };
                adapter.GetType().GetMethod("Submit").Invoke(adapter, args);
                Assert.That(simulation.Rules.PlayerState(1).ReadyTick, Is.Zero);
                var pending = (System.Collections.ICollection)typeof(WindSimulation).GetField("_pending", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(simulation);
                Assert.That(pending.Count, Is.Zero);
                DeviceTestData.Collect(_rules, 3001);
                adapter.GetType().GetMethod("Submit").Invoke(adapter, args);
                Assert.That(pending.Count, Is.EqualTo(1));
                var abilities = (AbilityService)driver.GetType().GetProperty("Abilities").GetValue(driver);
                Assert.That(abilities.IsActive, Is.True); adapter.GetType().GetMethod("Shutdown").Invoke(adapter, null);
            }
        }
        [Test]
        public void OfflinePickupUsesInteractionRayHidesAndReturnsOnFullRestart()
        {
            var piece = Piece(); var service = Interactions(); ulong epoch = _rules.Snapshot.Epoch;
            Assert.That(Interact(service, 1).Reason, Is.EqualTo(InteractionReason.Activated));
            Assert.That(piece.GetState(new PlayerId(2)).IsActivated, Is.True);
            Assert.That(piece.GetComponent<Collider>().enabled, Is.False);
            Assert.That(piece.transform.GetChild(0).gameObject.activeSelf, Is.False);
            var duplicate = piece.TryInteract(new ValidatedInteraction(new PlayerId(2), 1,
                new SimulationStep(2, .02f, .04), true, new DevicePickupIntent(1001, epoch)));
            Assert.That(duplicate.Reason, Is.EqualTo(InteractionReason.AlreadyCollected)); Assert.That(duplicate.Accepted, Is.False);
            _rules.RestartLevel(epoch + 1);
            Assert.That(piece.GetComponent<Collider>().enabled, Is.True);
            Assert.That(piece.transform.GetChild(0).gameObject.activeSelf, Is.True);
        }
        [Test]
        public void OcclusionDistanceAndDowningRejectPickupBeforeItReachesTheRule()
        {
            Piece(); var service = Interactions();
            var wall = Child("Pared", new Vector3(0, 1, 2)).AddComponent<BoxCollider>();
            Assert.That(Interact(service, 1).Reason, Is.EqualTo(InteractionReason.Blocked)); wall.enabled = false;
            var pickup = _root.GetComponentInChildren<DevicePiecePickup>(); pickup.transform.localPosition = new Vector3(0, 1, 7);
            Assert.That(Interact(service, 2).Reason, Is.EqualTo(InteractionReason.OutOfRange));
            pickup.transform.localPosition = new Vector3(0, 1, 4); service.SetActive(false);
            Assert.That(Interact(service, 3).Reason, Is.EqualTo(InteractionReason.InactivePlayer));
            Assert.That(_rules.Snapshot.Count, Is.Zero);
        }
        [TestCase(1002UL, false, InteractionReason.Invalid)]
        [TestCase(1001UL, true, InteractionReason.Obsolete)]
        public void NetworkIntentMustMatchTheHostRayIdentityAndCurrentEpoch(ulong requestedId, bool oldEpoch, InteractionReason reason)
        {
            Piece(); var service = Interactions();
            var intent = new DevicePickupIntent(requestedId, _rules.Snapshot.Epoch - (oldEpoch ? 1UL : 0UL));
            Assert.That(Interact(service, 1, intent).Reason, Is.EqualTo(reason)); Assert.That(_rules.Snapshot.Count, Is.Zero);
            Assert.That(Interact(service, 2, new DevicePickupIntent(1001, _rules.Snapshot.Epoch)).Reason, Is.EqualTo(InteractionReason.Activated));
        }
        [Test]
        public void ClientHasNoCollectionCallbackAndOnlyPresentsHostSnapshots()
        {
            var piece = Piece(); var service = Interactions(); _config.Release(_owner);
            _config.Bind(_owner, _rules.Snapshot, null);
            Assert.That(Interact(service, 1, new DevicePickupIntent(1001, _rules.Snapshot.Epoch)).Accepted, Is.False);
            Assert.That(_rules.Snapshot.Count, Is.Zero);
            DeviceTestData.Collect(_rules, 1001, 2); // host de prueba; el cliente solo recibe Publish
            Assert.That(piece.GetComponent<Collider>().enabled, Is.False);
        }
        [TestCase(AbilityKind.Push)] [TestCase(AbilityKind.Gravity)]
        public void AbilityServiceRejectsLockedActionsWithoutQueryCooldownOrDownedState(AbilityKind kind)
        {
            var world = new CountingWorld(); var data = Asset<AbilityData>();
            if (kind == AbilityKind.Gravity) Set(data, "_capability", ManipulationCapabilities.Gravity);
            var service = new AbilityService(new PlayerId(1), world, data); service.SetDevicePermissions(_rules.Snapshot);
            ulong generation = service.Generation;
            var request = new AbilityRequest(new CommandId(new PlayerId(1), 1, generation), kind, Vector3.forward);
            Assert.That(service.Simulate(request, Vector3.zero, Vector3.forward, new SimulationStep(1, .02f, 0)).Reason, Is.EqualTo(ActionReason.AbilityLocked));
            Assert.That(world.Queries, Is.Zero); Assert.That(service.IsActive, Is.True); Assert.That(service.Generation, Is.EqualTo(generation));
            Assert.That(service.GetState(kind).IsGranted, Is.False); Assert.That(service.GetState(kind).ReadyAt, Is.Zero);
            DeviceTestData.Collect(_rules, 1001); DeviceTestData.Collect(_rules, 1002); service.SetDevicePermissions(_rules.Snapshot);
            Assert.That(service.Simulate(request, Vector3.zero, Vector3.forward, new SimulationStep(2, .02f, .02)).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(world.Queries, Is.Zero); Assert.That(service.GetState(kind).IsGranted, Is.True);
        }
        [Test]
        public void AllOfflineAuthorityPermissionsUseTheSameDeviceState()
        {
            var driver = (Behaviour)_root.AddComponent(Offline("OfflineSimulationDriver"));
            Set(driver, "_deviceRules", _rules);
            Set(driver, "<Abilities>k__BackingField", new AbilityService(new PlayerId(1), new CountingWorld(), Asset<AbilityData>()));
            foreach (var kind in new[] { AbilityKind.Push, AbilityKind.Gravity, AbilityKind.Magnetism, AbilityKind.Wind })
                Assert.That(driver.GetType().GetMethod("CanUseAbility").Invoke(driver, new object[] { kind }), Is.False);
            DeviceTestData.Collect(_rules, 1001);
            Assert.That(driver.GetType().GetMethod("CanUseAbility").Invoke(driver, new object[] { AbilityKind.Push }), Is.True);
            Assert.That(driver.GetType().GetMethod("CanUseAbility").Invoke(driver, new object[] { AbilityKind.Gravity }), Is.False);
            DeviceTestData.Collect(_rules, 1002);
            Assert.That(driver.GetType().GetMethod("CanUseAbility").Invoke(driver, new object[] { AbilityKind.Push }), Is.True);
            Assert.That(driver.GetType().GetMethod("CanUseAbility").Invoke(driver, new object[] { AbilityKind.Wind }), Is.False);
        }
        [Test]
        public void ConfigIsFoundWhileCompositionsAreInactiveAndMissingOrDisabledDataIsUnrestricted()
        {
            _config.Release(_owner); _root.SetActive(false);
            Assert.That(DeviceAssemblySceneConfig.FindFor(_root.scene), Is.SameAs(_config));
            Assert.That(_config.Snapshot.Allows(AbilityKind.Push), Is.False);
            Set(_data, "_blockingEnabled", false); Assert.That(_config.CreateRules().Snapshot.Allows(AbilityKind.Wind), Is.True);
            Set(_data, "_blockingEnabled", true); Set(_config, "_data", null);
            Assert.That(_config.CreateRules().Snapshot.Allows(AbilityKind.Gravity), Is.True);
        }
        [Test]
        public void AssetTableAcceptsANumericFutureAbilityAndModuleWithoutEditingEnums()
        {
            Set(_data, "_levels", new[] { new DeviceAssemblyData.LevelEntry { Level = LevelId.N4 } });
            Set(_data, "_pieces", new[] { new DeviceAssemblyData.PieceEntry { Id = 867001, DisplayName = "Extensión", Level = LevelId.N4,
                RequiredForAssembly = false, AbilityIds = new[] { 867 }, Modules = new[] { "effect:scan" }, LockedText = "BLOQUEADO — busca la extensión" } });
            var catalog = _data.CreateCatalog();
            Assert.That(catalog.Find(867001).Grants((AbilityKind)867), Is.True);
            Assert.That(catalog.Find(867001).GrantsModule("effect:scan"), Is.True);
            var rules = new DeviceAssemblyRules(catalog, LevelId.N4, 10);
            Assert.That(DevicePresentation.LockedText(rules.Snapshot, (AbilityKind)867), Is.EqualTo("BLOQUEADO — busca la extensión"));
        }
        [TestCase(AbilityKind.Push)] [TestCase(AbilityKind.Gravity)] [TestCase(AbilityKind.Magnetism)] [TestCase(AbilityKind.Wind)]
        public void ScriptedInputCannotSelectOrFireLockedAbilitiesButCanStillMoveCollectAndRetry(AbilityKind kind)
        {
            var reader = Child("Entrada").AddComponent<PlayerInputReader>(); reader.SetMagnetismAvailable(true);
            reader.SetWindAvailable(true, "<Keyboard>/5"); reader.SetDevicePermissions(_rules.Snapshot);
            reader.ScriptedInput = new InputSource { Frame = new PlayerInputFrame(Vector2.up, 10, 20, false, false, 0,
                true, 1, kind, true, true, magnetismRemovePressed: true, magnetismResetPressed: true) };
            var frame = reader.ConsumeFrame(new SimulationStep(1, .02f, 0));
            Assert.That(reader.SelectedAbility, Is.EqualTo(AbilityKind.None));
            Assert.That(frame.AbilityPressed || frame.MagnetismRemovePressed || frame.MagnetismResetPressed, Is.False);
            Assert.That(frame.InteractHeld && frame.RetryHeld, Is.True); Assert.That(frame.Move, Is.EqualTo(Vector2.up));
        }
        [Test]
        public void HudReceivesLockedSlotsAndDataMessagesAndViewMapsIdsWithoutHistoricalFlash()
        {
            var label = Child("Texto").AddComponent<TMPro.TextMeshProUGUI>(); var slot = label.gameObject.AddComponent<AbilitySlotView>(); Set(slot, "_seconds", label);
            var gravityLabel = Child("Gravedad").AddComponent<TMPro.TextMeshProUGUI>();
            var gravitySlot = gravityLabel.gameObject.AddComponent<AbilitySlotView>(); Set(gravitySlot, "_seconds", gravityLabel);
            var presenter = Child("HUD").AddComponent<HudPresenter>(); Set(presenter, "_push", slot); Set(presenter, "_gravity", gravitySlot);
            presenter.Bind(() => 0, .6f, .6f);
            var messageLabel = Child("Aviso").AddComponent<TMPro.TextMeshProUGUI>();
            var message = messageLabel.gameObject.AddComponent<ActionMessageView>(); Set(message, "_text", messageLabel); Set(presenter, "_message", message);
            presenter.SetDevice(_rules.Snapshot); slot.Render(0); Assert.That(label.text, Does.Contain("BLOQUEADO").And.Contain("Componente A"));
            var view = Child("Dispositivo").AddComponent<DeviceAssemblyView>();
            var a = Child("A"); var b = Child("B"); var flash = Child("Destello");
            Set(view, "_pieces", new[] { new DeviceAssemblyView.PieceVisual { PieceId = 1001, Visual = a }, new DeviceAssemblyView.PieceVisual { PieceId = 1002, Visual = b } });
            Set(view, "_assemblyFlash", flash); Call(view, "OnDisable"); Call(view, "OnEnable");
            Assert.That(a.activeSelf, Is.False); Assert.That(b.activeSelf, Is.False);
            DeviceTestData.Collect(_rules, 1001); Assert.That(a.activeSelf, Is.True); Assert.That(b.activeSelf, Is.False);
            presenter.SetDevice(_rules.Snapshot);
            Assert.That(slot.IsLocked, Is.False); Assert.That(gravitySlot.IsLocked, Is.True);
            Assert.That(messageLabel.text, Is.EqualTo(_rules.Snapshot.Catalog.Find(1001).GrantMessage));
            Assert.That(view.JustAssembled, Is.False);
            Assert.That(flash.activeSelf, Is.False);
            DeviceTestData.Collect(_rules, 1002); presenter.SetDevice(_rules.Snapshot); slot.Render(0);
            Assert.That(slot.IsLocked, Is.False); Assert.That(view.JustAssembled, Is.True); Assert.That(flash.activeSelf, Is.True);
            Assert.That(gravitySlot.IsLocked, Is.False);
            Assert.That(messageLabel.text, Is.EqualTo(_rules.Snapshot.Catalog.Find(1002).GrantMessage));
            Call(view, "OnDisable"); Call(view, "OnEnable"); Assert.That(view.JustAssembled, Is.False); Assert.That(b.activeSelf, Is.True);
            _rules.RestartLevel(_rules.Snapshot.Epoch + 1); Assert.That(a.activeSelf, Is.False); Assert.That(b.activeSelf, Is.False);
            presenter.SetDevice(_rules.Snapshot); Assert.That(messageLabel.text, Is.Empty);
            Assert.That(slot.IsLocked && gravitySlot.IsLocked, Is.True);
        }

        [Test]
        public void LateJoinAfterAShowsPartialWeaponAndPushOnlyWithoutPickupMessageOrAssemblyFlash()
        {
            DeviceTestData.Collect(_rules, 1001);
            var presenter = Child("HUD tardío").AddComponent<HudPresenter>();
            var push = Child("Empuje").AddComponent<AbilitySlotView>();
            var gravity = Child("Gravedad").AddComponent<AbilitySlotView>();
            var label = Child("Aviso").AddComponent<TMPro.TextMeshProUGUI>();
            var message = label.gameObject.AddComponent<ActionMessageView>(); Set(message, "_text", label);
            Set(presenter, "_push", push); Set(presenter, "_gravity", gravity); Set(presenter, "_message", message);
            presenter.Bind(() => 0, .6f, .6f); presenter.SetDevice(_rules.Snapshot);
            Assert.That(push.IsLocked, Is.False); Assert.That(gravity.IsLocked, Is.True); Assert.That(label.text, Is.Empty);
            var view = Child("Dispositivo tardío").AddComponent<DeviceAssemblyView>();
            var a = Child("A"); var b = Child("B"); var flash = Child("Destello");
            Set(view, "_pieces", new[] { new DeviceAssemblyView.PieceVisual { PieceId = 1001, Visual = a },
                new DeviceAssemblyView.PieceVisual { PieceId = 1002, Visual = b } });
            Set(view, "_assemblyFlash", flash); Call(view, "OnDisable"); Call(view, "OnEnable");
            Assert.That(a.activeSelf, Is.True); Assert.That(b.activeSelf, Is.False);
            Assert.That(view.JustAssembled || flash.activeSelf, Is.False);
        }

        [TestCase(DeviceFeedbackKind.PieceCollected, "_pieceCollectedClip")]
        [TestCase(DeviceFeedbackKind.Assembled, "_assembledClip")]
        [TestCase(DeviceFeedbackKind.AbilityInstalled, "_abilityInstalledClip")]
        public void OptionalAudioClipsResolveThroughTheConfigWithoutChangingTheCatalogSignature(DeviceFeedbackKind kind, string field)
        {
            ulong signature = _data.CreateCatalog().Signature;
            Assert.That(_config.GetFeedbackClip(kind), Is.Null);
            int played = ProvisionalSounds.PlayedCount;
            ProvisionalSounds.PlayDevice(kind, _config.GetFeedbackClip(kind));
            Assert.That(ProvisionalSounds.PlayedCount, Is.EqualTo(played), "Null debe permanecer en silencio.");
            var clip = AudioClip.Create("D051 prueba", 64, 1, 44100, false); _assets.Add(clip);
            Set(_data, field, clip);
            Assert.That(_config.GetFeedbackClip(kind), Is.SameAs(clip));
            Assert.That(_data.CreateCatalog().Signature, Is.EqualTo(signature));
            Set(_config, "_data", null); Assert.That(_config.GetFeedbackClip(kind), Is.Null);
        }

        [TestCase(false)] [TestCase(true)]
        public void ExistingAudioAdaptersConsumeConfirmedEventsAndDetachWithoutReplayingOnRebind(bool fusion)
        {
            var events = new List<DeviceFeedbackKind>();
            var audioType = fusion
                ? Type.GetType("Fracture.Networking.FusionAdapter.NetFeedbackAudio, Fracture.Networking.Fusion", true)
                : Offline("OfflineFeedbackAudio");
            var audio = (Behaviour)Child("Audio").AddComponent(audioType);
            Component driver = null; Type missionType = null; FieldInfo current = null; object previousCurrent = null;
            if (fusion)
            {
                missionType = Type.GetType("Fracture.Networking.FusionAdapter.NetMissionState, Fracture.Networking.Fusion", true);
                current = missionType.GetField("<Current>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static);
                previousCurrent = current.GetValue(null);
                // Solo prueba el enlace de presentación; no lee ninguna propiedad Networked ni simula Fusion.
                current.SetValue(null, _root.AddComponent(missionType));
            }
            else
            {
                driver = _root.AddComponent(Offline("OfflineSimulationDriver"));
                Set(driver, "_deviceRules", _rules);
                Set(driver, "<Abilities>k__BackingField", new AbilityService(new PlayerId(1), new CountingWorld(), Asset<AbilityData>()));
                Set(audio, "_driver", driver);
            }
            try
            {
                Call(audio, "Update");
                var cursor = (DeviceAudioCursor)audioType.GetField("_deviceAudio", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(audio);
                DeviceTestData.Collect(_rules, 1001);
                if (!fusion) Call(driver, "OnDeviceChanged", _rules.Snapshot);
                cursor.Observe(_rules.Snapshot, events.Add);
                Assert.That(events, Is.Empty, "El adaptador ya consumió el evento confirmado.");
                Call(audio, "OnDisable"); cursor.Observe(_rules.Snapshot, events.Add);
                DeviceTestData.Collect(_rules, 1002);
                if (!fusion) Call(driver, "OnDeviceChanged", _rules.Snapshot);
                cursor.Observe(_rules.Snapshot, events.Add);
                Assert.That(events, Does.Contain(DeviceFeedbackKind.PieceCollected), "Desactivar debe retirar la suscripción.");
                events.Clear(); Call(audio, "Update"); cursor.Observe(_rules.Snapshot, events.Add);
                Assert.That(events, Is.Empty, "Reconectar toma una base silenciosa.");
                Call(audio, "OnDisable");
            }
            finally { if (current != null) current.SetValue(null, previousCurrent); }
        }
        private sealed class CountingWorld : IManipulationWorld
        {
            public int Queries;
            public TargetQueryResult Query(in TargetQuery query) { ++Queries; return default; }
            public ManipulationResult Apply(in ValidatedManipulation manipulation) => new ManipulationResult(ActionReason.Accepted);
        }
        private sealed class InputSource : IScriptedPlayerInput
        {
            public PlayerInputFrame Frame;
            public PlayerInputFrame Sample(in SimulationStep step) => Frame;
        }
    }
}
