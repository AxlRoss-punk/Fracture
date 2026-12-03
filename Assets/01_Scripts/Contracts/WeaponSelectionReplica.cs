using System;

namespace Fracture.Contracts
{
    /// <summary>El sobre viene autenticado por Fusion; filtra épocas, generaciones y revisiones personales.</summary>
    public sealed class WeaponSelectionReplica : IWeaponSelectionSource
    {
        private readonly ulong _run;
        private readonly PlayerId _player;
        private ulong _epoch;
        public WeaponSelectionSnapshot Selection { get; private set; }
        public event Action<WeaponSelectionSnapshot> SelectionChanged;
        public WeaponSelectionReplica(ulong run, PlayerId player)
        { if (run == 0 || !player.IsValid) throw new ArgumentException("Ámbito personal inválido."); _run = run; _player = player; }
        public bool TryApply(ulong run, ulong epoch, ulong currentEpoch, WeaponSelectionSnapshot selection)
        {
            if (run != _run || epoch == 0 || epoch != currentEpoch || epoch < _epoch || selection.Player != _player
                || selection.Generation == 0) return false;
            if (_epoch == epoch && Selection.Generation != 0
                && (selection.Generation < Selection.Generation || (selection.Generation == Selection.Generation
                    && selection.Revision <= Selection.Revision))) return false;
            _epoch = epoch; Selection = selection; SelectionChanged?.Invoke(selection); return true;
        }
    }
}
