using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>
    /// Captura del usuario (06-dic): en Offline, Rival_M3 (N2) y Rival_M4 (N3) mostraban a la vez la esfera
    /// de Centinela y su malla Tripo propia («cuerpo incrustado»). Como NetSentinel._variantHiddenRenderers en
    /// Fusion, un Centinela con visual propio (Visual_M*) no pinta el modelo base; visor e indicadores se conservan.
    /// </summary>
    public sealed class RivalVisualSceneTests
    {
        [TestCase("Assets/00_Scenes/Campana/D058/N2_CampoMagnetico_D058.unity", "Rival_M3", "Visual_M3")]
        [TestCase("Assets/00_Scenes/Campana/D058/N3_AccesoNucleo_D058.unity", "Rival_M4", "Visual_M4")]
        public void RivalOfflineNoPintaLaEsferaBajoSuModelo(string scenePath, string rival, string variant)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Transform root = null;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == rival) root = t;
            Assert.That(root, Is.Not.Null, rival);
            Assert.That(root.Find(variant), Is.Not.Null, "el rival conserva su malla propia");
            Assert.That(root.Find(variant).GetComponentInChildren<Renderer>().enabled, Is.True);
            Assert.That(root.Find("Visual_Centinela").GetComponent<Renderer>().enabled, Is.False,
                "la esfera base no se pinta bajo la malla del rival");
            Assert.That(root.Find("Visor").GetComponent<Renderer>().enabled, Is.True, "el visor de estado se conserva");
        }

        [TestCase("Assets/00_Scenes/Campana/D058/N1_Experimento_D058.unity")]
        [TestCase("Assets/00_Scenes/Campana/D058/N2_CampoMagnetico_D058.unity")]
        [TestCase("Assets/00_Scenes/Campana/D058/N3_AccesoNucleo_D058.unity")]
        public void NingunCentinelaConVisualPropioPintaDosModelos(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!t.GetComponent("SentinelController")) continue;
                var sphere = t.Find("Visual_Centinela");
                for (int i = 0; i < t.childCount; ++i)
                {
                    var child = t.GetChild(i);
                    if (!child.name.StartsWith("Visual_M") || !child.gameObject.activeSelf) continue;
                    Assert.That(sphere && sphere.GetComponent<Renderer>().enabled, Is.False,
                        t.name + " pinta la esfera y " + child.name + " a la vez");
                }
            }
        }
    }
}
