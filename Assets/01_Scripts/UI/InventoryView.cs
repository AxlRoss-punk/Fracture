using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Vista por eventos. Tab se conecta desde entrada en B3 parte 2; nunca pausa ni captura controles.</summary>
    [DisallowMultipleComponent]
    public sealed class InventoryView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text _selectedText;
        [SerializeField] private TMPro.TMP_Text _inventoryText;
        [SerializeField, Tooltip("Panel de detalles; mantener activa su jerarquía.")] private CanvasGroup _details;
        private WeaponRecipeCatalog _catalog;
        private IWeaponInventorySource _inventorySource;
        private IWeaponSelectionSource _selectionSource;
        private WeaponInventorySnapshot _inventory;
        private WeaponSelectionSnapshot _selection;
        private bool _subscribed;
        public bool IsOpen { get; private set; }
        public void Bind(WeaponRecipeCatalog catalog, IWeaponInventorySource inventory, IWeaponSelectionSource selection)
        {
            if (catalog == null || inventory == null || selection == null) throw new ArgumentException("Faltan fuentes de inventario.");
            Unbind(); _catalog = catalog; _inventorySource = inventory; _selectionSource = selection;
            if (isActiveAndEnabled) Subscribe();
        }
        public void Unbind()
        {
            Unsubscribe(); _catalog = null; _inventorySource = null; _selectionSource = null;
            _inventory = null; _selection = default; SetOpen(false); Render();
        }
        public void SetOpen(bool open)
        {
            IsOpen = open;
            if (!_details) return;
            _details.alpha = open ? 1 : 0;
            _details.interactable = false; _details.blocksRaycasts = false;
        }
        public void Toggle() => SetOpen(!IsOpen);
        private void OnEnable() { Subscribe(); SetOpen(IsOpen); Render(); }
        private void OnDisable() => Unsubscribe();
        private void Subscribe()
        {
            if (_subscribed || _inventorySource == null || _selectionSource == null) return;
            _subscribed = true;
            _inventorySource.SnapshotChanged += SetInventory;
            _selectionSource.SelectionChanged += SetSelection;
            SetInventory(_inventorySource.Snapshot); SetSelection(_selectionSource.Selection);
        }
        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _inventorySource.SnapshotChanged -= SetInventory;
            _selectionSource.SelectionChanged -= SetSelection;
            _subscribed = false;
        }
        private void SetInventory(WeaponInventorySnapshot inventory)
        {
            if (CollectedPart(_inventory, inventory)) ProvisionalSounds.Play(SoundCue.Pickup); // D-069c
            _inventory = inventory; Render();
        }
        /// <summary>D-069c: una parte de arma pasa de Disponible a Recogida (la primera foto es la base, sin sonido).</summary>
        public static bool CollectedPart(WeaponInventorySnapshot previous, WeaponInventorySnapshot next)
        {
            if (previous == null || next == null) return false;
            var before = previous.Parts;
            foreach (var part in next.Parts)
                if (part.State == WeaponPartState.Collected && !Held(before, part)) return true;
            return false;
        }
        private static bool Held(WeaponPartSnapshot[] parts, WeaponPartSnapshot part)
        {
            foreach (var old in parts)
                if (old.Id == part.Id && old.State != WeaponPartState.Available) return true;
            return false;
        }
        private void SetSelection(WeaponSelectionSnapshot selection) { _selection = selection; Render(); }
        private void Render()
        {
            if (_selectedText) _selectedText.text = InventoryPresentation.Selected(_selection);
            if (_inventoryText) _inventoryText.text = InventoryPresentation.Format(_catalog, _inventory);
        }
    }
}
