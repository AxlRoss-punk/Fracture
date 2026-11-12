using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class ModeCompositionSceneTests
    {
        [Test, Category("Escena")]
        public void LaboratoryHasOneSelectorAndTwoInactiveCompositionsWithoutCommonSimulationDrivers()
        {
            // La previsualización aísla la lectura de disco; nunca guardar ni sustituir las escenas abiertas.
            var scene = EditorSceneManager.OpenPreviewScene("Assets/00_Scenes/Mision_Laboratorio.unity");
            try
            {
                var selectors = new List<MonoBehaviour>();
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                        if (component && component.GetType().FullName == "Fracture.Offline.ModeCompositionSelector")
                            selectors.Add(component);

                Assert.That(selectors.Count, Is.EqualTo(1), "El laboratorio debe guardar exactamente un ModeCompositionSelector.");
                MonoBehaviour selector = selectors[0];
                using var serialized = new SerializedObject(selector);
                var offline = (GameObject)serialized.FindProperty("_offlineRoot").objectReferenceValue;
                var network = (GameObject)serialized.FindProperty("_networkRoot").objectReferenceValue;
                Assert.That(offline, Is.Not.Null, "Falta asignar Composicion_Offline.");
                Assert.That(network, Is.Not.Null, "Falta asignar Composicion_Red.");
                Assert.That(offline, Is.Not.EqualTo(network), "Las composiciones deben tener raíces distintas.");
                Assert.That(offline.scene, Is.EqualTo(scene));
                Assert.That(network.scene, Is.EqualTo(scene));
                Assert.That(offline.transform.parent, Is.Null, "Composicion_Offline debe ser raíz de escena.");
                Assert.That(network.transform.parent, Is.Null, "Composicion_Red debe ser raíz de escena.");
                Assert.That(offline.activeSelf, Is.False, "Guardar Composicion_Offline inactiva.");
                Assert.That(network.activeSelf, Is.False, "Guardar Composicion_Red inactiva.");
                Assert.That(selector.isActiveAndEnabled, Is.True, "Selector_Modo debe permanecer activo.");

                // Sin dependencia de Fusion: comprobar los tipos por nombre en todos los objetos comunes activos.
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (!component || !component.gameObject.activeInHierarchy) continue;
                        if (component.transform.IsChildOf(offline.transform) || component.transform.IsChildOf(network.transform)) continue;
                        string type = component.GetType().FullName;
                        Assert.That(type, Is.Not.EqualTo("Fracture.Networking.FusionAdapter.FusionSessionGateway"),
                            $"{component.name}: FusionSessionGateway debe quedar bajo Composicion_Red.");
                        Assert.That(type, Is.Not.EqualTo("Fracture.Offline.OfflineSimulationDriver"),
                            $"{component.name}: OfflineSimulationDriver debe quedar bajo Composicion_Offline.");
                    }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
