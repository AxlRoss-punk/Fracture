using System;
using System.Collections.Generic;
using System.Linq;
using Fracture.AI;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class NetParitySceneTests
    {
        private static Object Ref(Object component, string field)
        {
            using var serialized = new SerializedObject(component);
            return serialized.FindProperty(field).objectReferenceValue;
        }
        private static Object[] Refs(Object component, string field)
        {
            using var serialized = new SerializedObject(component);
            var array = serialized.FindProperty(field);
            return Enumerable.Range(0, array.arraySize).Select(i => array.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }
        private static bool External(Object component)
        {
            using var serialized = new SerializedObject(component);
            return serialized.FindProperty("_externalPresentation").boolValue;
        }
        private static MonoBehaviour Single(IEnumerable<MonoBehaviour> components, string name)
            => components.Single(c => c && c.GetType().Name == name);

        [Test, Category("Escena")]
        public void LaboratoryHasSharedActionsMovementGuidanceAndReplicatedPresentationOnPrefabs()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/00_Scenes/Mision_Laboratorio.unity");
            try
            {
                var components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                var selector = Single(components, "ModeCompositionSelector");
                var offline = (GameObject)Ref(selector, "_offlineRoot");
                var network = (GameObject)Ref(selector, "_networkRoot");
                var offlineInput = offline.GetComponentInChildren<PlayerInputReader>(true);
                var gateway = Single(components, "FusionSessionGateway");
                Assert.That(network.GetComponentsInChildren<MonoBehaviour>(true).Count(c => c && c.GetType().Name == "SessionDebugMenu"), Is.EqualTo(1),
                    "F10/Escape y la salida esperan Shutdown desde SessionDebugMenu.");
                Assert.That(network.GetComponentsInChildren<ReturnToMenuHotkey>(true), Is.Empty,
                    "El atajo que recarga directamente solo pertenece a Offline.");
                Assert.That(offline.GetComponentsInChildren<ReturnToMenuHotkey>(true).Length, Is.EqualTo(1));
                var input = (PlayerInputReader)Ref(gateway, "_input");
                Assert.That(input, Is.Not.Null, "Asignar un PlayerInputReader propio en Composicion_Red.");
                Assert.That(input.transform.IsChildOf(network.transform), Is.True);
                Assert.That(input, Is.Not.EqualTo(offlineInput));
                string[] actions = { "move", "look", "jump", "sprint", "attack", "interact", "retry", "previous", "next" };
                foreach (string action in actions)
                {
                    var expected = (InputActionReference)Ref(offlineInput, "_" + action);
                    var actual = (InputActionReference)Ref(input, "_" + action);
                    Assert.That(actual && expected, Is.True, action);
                    Assert.That(actual.action, Is.SameAs(expected.action), action + " debe compartir el asset Player.");
                }
                var movement = offlineInput.MovementData;
                Assert.That(input.MovementData, Is.EqualTo(movement));
                Assert.That(Ref(offline.GetComponentInChildren<FpsMotor>(true), "_movementData"), Is.EqualTo(movement));
                var avatar = (Component)Ref(gateway, "_playerPrefab");
                var netPlayer = Single(avatar.GetComponents<MonoBehaviour>(), "NetPlayer");
                Assert.That(Ref(netPlayer, "_movementData"), Is.EqualTo(movement));
                var presentation = offline.GetComponentInChildren<FpsCameraPresentation>(true);
                var pivot = (Transform)Ref(presentation, "_cameraPivot");
                float offlineEyeHeight = offlineInput.transform.InverseTransformPoint(pivot.position).y;
                var spawnType = Type.GetType("Fracture.Networking.FusionAdapter.NetSpawnSelection, Fracture.Networking.Fusion", true);
                float centerHeight = (float)spawnType.GetField("AvatarCenterHeight").GetRawConstantValue();
                foreach (var component in new[] { netPlayer, Single(avatar.GetComponents<MonoBehaviour>(), "NetAbilities") })
                {
                    using var serialized = new SerializedObject(component);
                    Assert.That(serialized.FindProperty("_eyeHeight").floatValue + centerHeight,
                        Is.EqualTo(offlineEyeHeight).Within(0.0001f), "Cámara y origen de rayos a la misma altura que offline.");
                }

                var offlineHud = Single(components, "OfflineHudComposition");
                var netHud = Single(components, "NetHud");
                Assert.That(Ref(netHud, "_presenter"), Is.EqualTo(Ref(offlineHud, "_hud")));
                Assert.That(Ref(netHud, "_briefing"), Is.EqualTo(Ref(offlineHud, "_briefing")));
                Assert.That(Ref(netHud, "_controls"), Is.EqualTo(Ref(offlineHud, "_controls")));
                Assert.That(Refs(netHud, "_markers"), Is.EqualTo(Refs(offlineHud, "_markers")));
                Assert.That(Refs(netHud, "_markers").Length, Is.EqualTo(3));
                var highlighter = (TargetHighlighter)Ref(netHud, "_highlighter");
                Assert.That(highlighter, Is.Not.Null);
                Assert.That(highlighter.transform.IsChildOf(network.transform), Is.True);
                Assert.That(External(highlighter), Is.True);

                var box = (Component)Ref(gateway, "_boxPrefab");
                var sentinel = (Component)Ref(gateway, "_sentinelPrefab");
                foreach (var prefab in new[] { box, sentinel })
                {
                    var source = Single(prefab.GetComponents<MonoBehaviour>(), "NetGravityState");
                    var glow = prefab.GetComponent<GravityGlowPresenter>();
                    Assert.That(glow, Is.Not.Null, prefab.name);
                    Assert.That(Ref(glow, "_clockSource"), Is.EqualTo(source));
                    var renderers = Refs(glow, "_renderers").Cast<Renderer>().ToArray();
                    Assert.That(renderers.Length, Is.GreaterThan(0), prefab.name + ": renderers explícitos.");
                    foreach (var renderer in renderers)
                    foreach (var material in renderer.sharedMaterials)
                        Assert.That(material && material.HasProperty("_EmissionColor") && material.IsKeywordEnabled("_EMISSION"),
                            Is.True, prefab.name + ": material con emisión habilitada.");
                }
                var statePresenter = sentinel.GetComponent<SentinelStatePresenter>();
                Assert.That(statePresenter, Is.Not.Null);
                Assert.That(External(statePresenter), Is.True);
                var visor = (Renderer)Ref(statePresenter, "_visor");
                Assert.That(visor, Is.Not.Null);
                Assert.That(Refs(sentinel.GetComponent<GravityGlowPresenter>(), "_renderers").Contains(visor), Is.False,
                    "El visor conserva su señal de estado; el brillo gravitacional usa el cuerpo.");
                Assert.That(network.GetComponentsInChildren<MonoBehaviour>(true).Count(c => c && c.GetType().Name == "NetFeedbackAudio"), Is.EqualTo(1));

                var camera = network.GetComponentsInChildren<Camera>(true).Single(c => c.CompareTag("MainCamera"));
                Assert.That(camera.fieldOfView, Is.EqualTo(75f));
                Assert.That(camera.nearClipPlane, Is.EqualTo(0.05f).Within(0.0001f));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
