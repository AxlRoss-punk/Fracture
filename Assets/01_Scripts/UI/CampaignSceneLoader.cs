using System;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.UI
{
    /// <summary>Carga local del menú y del adaptador offline; no se utiliza en una sesión Fusion viva.</summary>
    public sealed class CampaignSceneLoader : ICampaignSceneLoader
    {
        public bool CanLoad(string scenePath) => !string.IsNullOrWhiteSpace(scenePath)
            && Application.CanStreamedLevelBeLoaded(scenePath);
        public void Load(string scenePath, Action<bool> completed)
        {
            if (!CanLoad(scenePath)) { completed(false); return; }
            AsyncOperation operation;
            try { operation = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Single); }
            catch (Exception) { completed(false); return; }
            if (operation == null) { completed(false); return; }
            operation.completed += _ => completed(true);
        }
    }
}
