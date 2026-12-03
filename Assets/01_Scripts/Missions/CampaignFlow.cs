using System;
using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>Reglas compartidas. El conductor entrega una sola decisión al cierre del paso; aquí no hay E/S.</summary>
    public sealed class CampaignFlow
    {
        private readonly ICampaignCatalog _catalog;
        private readonly CampaignLaunchContext _context;
        private CampaignLoadRequest _load;
        private bool _pendingLoad, _closed, _hasStep;
        private ulong _lastTick, _operation;
        private ulong _worldEpochFloor;
        private double _lastTime;
        public CampaignSnapshot Snapshot { get; private set; }
        public event Action<CampaignSnapshot> SnapshotChanged;

        public CampaignFlow(ICampaignCatalog catalog, CampaignLaunchContext context)
        {
            if (catalog == null || !catalog.IsValid || !context.IsValid
                || context.CampaignId != catalog.CampaignId || catalog.IndexOf(context.Level) < 0)
                throw new ArgumentException("Catálogo o contexto de campaña inválido.");
            _catalog = catalog; _context = context; _operation = context.OperationId; _worldEpochFloor = context.Epoch;
            Publish(CampaignState.Playing, default, 0d, true);
        }

        public void Subscribe(Action<CampaignSnapshot> listener)
        { if (listener == null) return; SnapshotChanged += listener; listener(Snapshot); }
        public void Unsubscribe(Action<CampaignSnapshot> listener) => SnapshotChanged -= listener;

        public void Step(in SimulationStep step, bool victoryConfirmed, bool restartRequested,
            Func<CampaignLevel, bool> available)
        {
            if (_closed || (_hasStep && (step.Tick <= _lastTick || step.Time < _lastTime))) return;
            if (available == null) throw new ArgumentNullException(nameof(available));
            _hasStep = true; _lastTick = step.Tick; _lastTime = step.Time;
            if (Snapshot.State == CampaignState.Loading) return;

            // R válida en juego anula también una victoria del mismo paso. Durante aviso decide el dato A2.
            if (restartRequested && Snapshot.CanRestart)
            { BeginLoad(Snapshot.Current, available); return; }
            if (Snapshot.State == CampaignState.Playing && victoryConfirmed)
            {
                if (Snapshot.Current.IsFinal) { Publish(CampaignState.Final, default, 0d, true); return; }
                int next = _catalog.IndexOf(_context.Level) + 1;
                CampaignLevel target = next < _catalog.Count ? _catalog.GetLevel(next) : default;
                if (!Available(target, available)) { Unavailable(target); return; }
                Publish(CampaignState.VictoryCountdown, target, step.Time + _catalog.VictoryCountdownSeconds,
                    _catalog.RestartDuringCountdown == RestartDuringCountdown.RestartsLevel);
            }
            if (Snapshot.State == CampaignState.VictoryCountdown && step.Time >= Snapshot.CountdownUntil)
                BeginLoad(Snapshot.Target, available);
        }

        private static bool Available(CampaignLevel level, Func<CampaignLevel, bool> available)
            => level.Id != LevelId.None && level.Enabled && !string.IsNullOrWhiteSpace(level.ScenePath) && available(level);

        /// <summary>B4 puede avanzar la época de acciones sin cambiar la identidad de llegada de los avatares.</summary>
        public void ObserveWorldEpoch(ulong epoch) => _worldEpochFloor = Math.Max(_worldEpochFloor, epoch);

        private void BeginLoad(CampaignLevel target, Func<CampaignLevel, bool> available)
        {
            if (!Available(target, available)) { Unavailable(target); return; }
            ++_operation;
            var arrival = new CampaignLaunchContext(_context.RunId, _context.CampaignId, target.Id,
                checked(_worldEpochFloor + 1), _operation, _context.WritesProgress, requireRetryRelease: true);
            _load = new CampaignLoadRequest(target, arrival);
            _pendingLoad = true;
            Publish(CampaignState.Loading, target, 0d, false);
        }
        /// <summary>B4/B5 piden al mismo coordinador una carga completa; nunca despacha E/S desde Step.</summary>
        public bool RequestStationLoad(LevelId level, ulong epoch, Func<CampaignLevel, bool> available, bool newRun = false,
            Guid newRunId = default)
        {
            int index = _catalog.IndexOf(level);
            if (_closed || Snapshot.State == CampaignState.Loading || index < 0 || epoch <= _worldEpochFloor
                || (newRun && level != LevelId.N1) || !Available(_catalog.GetLevel(index), available)) return false;
            _operation = checked(_operation + 1);
            var target = _catalog.GetLevel(index);
            var arrival = new CampaignLaunchContext(newRun ? (newRunId == Guid.Empty ? Guid.NewGuid() : newRunId) : _context.RunId, _context.CampaignId, level, epoch, _operation,
                writesProgress: false, requireRetryRelease: true);
            _load = new CampaignLoadRequest(target, arrival, isStationRestore: true, beginsNewRun: newRun); _pendingLoad = true;
            Publish(CampaignState.Loading, target, 0, false); return true;
        }

        /// <summary>Se consume fuera del paso y se comprueba otra vez la disponibilidad antes de despachar.</summary>
        public bool TryTakeLoadRequest(Func<CampaignLevel, bool> available, out CampaignLoadRequest request)
        {
            request = default;
            if (_closed || !_pendingLoad) return false;
            _pendingLoad = false;
            if (!Available(_load.Target, available)) { Unavailable(_load.Target); return false; }
            request = _load;
            return true;
        }

        public bool ReportLoadFailure(CampaignLaunchContext operation)
        {
            if (_closed || Snapshot.State != CampaignState.Loading || !_load.Arrival.Equals(operation)) return false;
            _pendingLoad = false;
            Publish(CampaignState.Unavailable, _load.Target, 0d, true, "No se pudo cargar el nivel. Vuelve al menú.");
            return true;
        }

        private void Unavailable(CampaignLevel target)
        {
            _pendingLoad = false;
            string name = target.Id == LevelId.None ? "Siguiente nivel" : target.Id.ToString();
            Publish(CampaignState.Unavailable, target, 0d, true, name + " aun no disponible en esta version");
        }

        private void Publish(CampaignState state, CampaignLevel target, double until, bool canRestart, string message = "")
        {
            Snapshot = new CampaignSnapshot(state, _catalog.GetLevel(_catalog.IndexOf(_context.Level)), target,
                _context.RunId, _context.Epoch, _operation, until, canRestart, message);
            SnapshotChanged?.Invoke(Snapshot);
        }

        public void Close() { _closed = true; _pendingLoad = false; }
    }
}
