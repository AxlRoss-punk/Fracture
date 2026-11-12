using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Networking
{
    public enum InputEnqueueResult
    {
        Invalid, Enqueued, DuplicatePending, DuplicateResolved, Obsolete, Full,
        SessionClosed, WrongContext, UnknownPlayer, WrongPlayer, WrongGeneration, Late, InvalidOrder
    }

    /// <summary>
    /// Cola y ventana de resultados acotadas por jugador, conducidas solo por el host en un hilo.
    /// Una instancia por flujo de secuencias/generaciones: entrada, habilidades e interacción
    /// pueden tener contadores distintos. No aplica reglas, física ni replay de comandos.
    /// </summary>
    public sealed class NetworkInputBuffer<TCommand, TResult>
        where TCommand : struct where TResult : struct
    {
        private sealed class PlayerQueue
        {
            public readonly PlayerId Player;
            public ulong Generation;
            public ulong LastDispatched;
            public readonly List<NetworkCommand<TCommand>> Pending;
            public readonly Dictionary<ulong, TResult> Results = new Dictionary<ulong, TResult>();
            public readonly Queue<ulong> ResultOrder = new Queue<ulong>();

            public PlayerQueue(PlayerId player, ulong generation, int capacity)
            {
                Player = player;
                Generation = generation;
                Pending = new List<NetworkCommand<TCommand>>(capacity);
            }
        }

        private readonly List<PlayerQueue> _players = new List<PlayerQueue>(SessionSnapshot.MaximumPlayers);
        private SessionSnapshot _session;
        private ulong _sessionId, _missionEpoch, _drainTick;
        private bool _open, _hasDrainTick, _hasInFlight;
        private NetworkCommand<TCommand> _inFlight;

        public int CapacityPerPlayer { get; }
        public int ResultCapacityPerPlayer { get; }
        public bool IsOpen => _open;
        /// <summary>Incluye el comando en ejecución hasta que el host registra su resultado.</summary>
        public int Count
        {
            get
            {
                int count = _hasInFlight ? 1 : 0;
                foreach (PlayerQueue queue in _players) count += queue.Pending.Count;
                return count;
            }
        }

        public NetworkInputBuffer(int capacityPerPlayer, int resultCapacityPerPlayer)
        {
            if (capacityPerPlayer <= 0) throw new ArgumentOutOfRangeException(nameof(capacityPerPlayer));
            if (resultCapacityPerPlayer <= 0) throw new ArgumentOutOfRangeException(nameof(resultCapacityPerPlayer));
            CapacityPerPlayer = capacityPerPlayer;
            ResultCapacityPerPlayer = resultCapacityPerPlayer;
        }

        /// <summary>
        /// Empieza una misión vacía. Identidad de sesión y época no nulas, asignadas por el host;
        /// no reutilizarlas al recrear sala/reiniciar. No decidir aquí cuándo termina Loading.
        /// </summary>
        public void BeginSession(in SessionSnapshot session, ulong sessionId, ulong missionEpoch)
        {
            if (session.State != SessionState.Playing || session.Role != SessionRole.Host)
                throw new ArgumentException("Solo el host en Playing admite comandos.", nameof(session));
            if (sessionId == 0) throw new ArgumentOutOfRangeException(nameof(sessionId));
            if (missionEpoch == 0) throw new ArgumentOutOfRangeException(nameof(missionEpoch));
            CloseSession();
            _session = session;
            _sessionId = sessionId;
            _missionEpoch = missionEpoch;
            _open = true;
        }

        /// <summary>
        /// El adaptador llama desde SessionStateChanged. Salir de Playing/Host o cambiar
        /// de sala cierra y limpia; volver a Playing requiere BeginSession explícito.
        /// Las bajas se notifican además con RemovePlayer, antes de admitir otra identidad.
        /// </summary>
        public void UpdateSession(in SessionSnapshot session)
        {
            if (!_open) return;
            if (session.State != SessionState.Playing || session.Role != SessionRole.Host
                || session.SessionName != _session.SessionName)
                CloseSession();
            else _session = session;
        }

        public void CloseSession()
        {
            _open = false;
            _players.Clear();
            _session = default;
            _sessionId = _missionEpoch = _drainTick = 0;
            _hasDrainTick = _hasInFlight = false;
            _inFlight = default;
        }

        /// <summary>Registro del host tras autenticar/spawn. No reutilizar IDs tras despawn.</summary>
        public bool RegisterPlayer(PlayerId player, ulong generation)
        {
            if (!_open || !player.IsValid || generation == 0 || FindPlayer(player) != null
                || _players.Count >= _session.PlayerCount) return false;
            _players.Add(new PlayerQueue(player, generation, CapacityPerPlayer));
            return true;
        }

        /// <summary>
        /// Invalida pendientes/resultados de la vida anterior sin tocar al compañero.
        /// Conservar la generación real del servicio; nunca corregirla desde el payload.
        /// </summary>
        public bool ResetPlayer(PlayerId player, ulong generation)
        {
            PlayerQueue queue = FindPlayer(player);
            if (queue == null || generation <= queue.Generation) return false;
            CancelInFlight(player);
            queue.Pending.Clear();
            queue.Results.Clear();
            queue.ResultOrder.Clear();
            queue.Generation = generation;
            queue.LastDispatched = 0;
            return true;
        }

        public bool RemovePlayer(PlayerId player)
        {
            PlayerQueue queue = FindPlayer(player);
            if (queue == null) return false;
            CancelInFlight(player);
            return _players.Remove(queue);
        }

        /// <summary>
        /// authenticatedPlayer viene del registro de conexión, también para el jugador host.
        /// cachedResult solo es utilizable con DuplicateResolved; nunca se sustituye el payload
        /// de una identidad ya conocida. Full no consume secuencia y permite reintentar.
        /// </summary>
        public InputEnqueueResult Enqueue(PlayerId authenticatedPlayer, in NetworkCommand<TCommand> command,
            out TResult cachedResult)
        {
            cachedResult = default;
            if (!_open) return InputEnqueueResult.SessionClosed;
            if (!command.IsValid) return InputEnqueueResult.Invalid;
            if (command.SessionId != _sessionId || command.MissionEpoch != _missionEpoch)
                return InputEnqueueResult.WrongContext;
            if (!authenticatedPlayer.IsValid || authenticatedPlayer != command.Id.Player)
                return InputEnqueueResult.WrongPlayer;
            PlayerQueue queue = FindPlayer(authenticatedPlayer);
            if (queue == null) return InputEnqueueResult.UnknownPlayer;
            if (command.Id.Generation != queue.Generation) return InputEnqueueResult.WrongGeneration;
            ulong sequence = command.Id.Sequence;
            if (queue.Results.TryGetValue(sequence, out cachedResult)) return InputEnqueueResult.DuplicateResolved;
            if (_hasInFlight && _inFlight.Id == command.Id) return InputEnqueueResult.DuplicatePending;
            foreach (NetworkCommand<TCommand> pending in queue.Pending)
                if (pending.Id.Sequence == sequence) return InputEnqueueResult.DuplicatePending;
            if (sequence <= queue.LastDispatched) return InputEnqueueResult.Obsolete;
            if (_hasDrainTick && command.ExecutionTick <= _drainTick) return InputEnqueueResult.Late;

            // El tick del host debe respetar la secuencia del lector. Evita entregar después
            // una secuencia menor que AbilityService ya no podría ejecutar legítimamente.
            foreach (NetworkCommand<TCommand> pending in queue.Pending)
                if ((sequence < pending.Id.Sequence && command.ExecutionTick > pending.ExecutionTick)
                    || (sequence > pending.Id.Sequence && command.ExecutionTick < pending.ExecutionTick))
                    return InputEnqueueResult.InvalidOrder;
            int inFlightCount = _hasInFlight && _inFlight.Id.Player == authenticatedPlayer ? 1 : 0;
            if (queue.Pending.Count + inFlightCount >= CapacityPerPlayer) return InputEnqueueResult.Full;
            queue.Pending.Add(command);
            return InputEnqueueResult.Enqueued;
        }

        /// <summary>
        /// Tras reunir la entrada, sella throughTick y entrega por tick/jugador/secuencia.
        /// Un solo comando en ejecución: completar antes de extraer otro, incluso de otro jugador.
        /// Repetir hasta false; ausencia devuelve default y nunca repite flancos ni E/R.
        /// El adaptador cancela las retenciones sin convertir la cancelación en checkpoint.
        /// </summary>
        public bool TryDequeue(ulong throughTick, out NetworkCommand<TCommand> command)
        {
            command = default;
            if (!_open || _hasInFlight || (_hasDrainTick && throughTick < _drainTick)) return false;
            _hasDrainTick = true;
            _drainTick = throughTick;
            PlayerQueue selected = null;
            int selectedIndex = -1;
            foreach (PlayerQueue queue in _players)
                for (int i = 0; i < queue.Pending.Count; ++i)
                {
                    NetworkCommand<TCommand> candidate = queue.Pending[i];
                    if (candidate.ExecutionTick > throughTick) continue;
                    if (selected == null || Compare(candidate, command) < 0)
                    {
                        selected = queue;
                        selectedIndex = i;
                        command = candidate;
                    }
                }
            if (selected == null) return false;
            selected.Pending.RemoveAt(selectedIndex);
            selected.LastDispatched = command.Id.Sequence;
            _inFlight = command;
            _hasInFlight = true;
            return true;
        }

        /// <summary>
        /// Guarda exactamente la confirmación del dominio, aceptada o rechazada, por valor.
        /// No hay reejecución automática si el dominio falla: el comando sigue en ejecución
        /// hasta registrar un resultado o invalidar jugador/sesión. TResult debe ser inmutable.
        /// </summary>
        public bool Complete(in NetworkCommand<TCommand> command, TResult result)
        {
            if (!_hasInFlight || command.SessionId != _inFlight.SessionId
                || command.MissionEpoch != _inFlight.MissionEpoch || command.Id != _inFlight.Id
                || command.ExecutionTick != _inFlight.ExecutionTick) return false;
            PlayerQueue queue = FindPlayer(command.Id.Player);
            if (queue.ResultOrder.Count == ResultCapacityPerPlayer)
                queue.Results.Remove(queue.ResultOrder.Dequeue());
            queue.Results.Add(command.Id.Sequence, result);
            queue.ResultOrder.Enqueue(command.Id.Sequence);
            _hasInFlight = false;
            _inFlight = default;
            return true;
        }

        private PlayerQueue FindPlayer(PlayerId player)
        {
            foreach (PlayerQueue queue in _players) if (queue.Player == player) return queue;
            return null;
        }

        private void CancelInFlight(PlayerId player)
        {
            if (!_hasInFlight || _inFlight.Id.Player != player) return;
            _hasInFlight = false;
            _inFlight = default;
        }

        private static int Compare(in NetworkCommand<TCommand> left, in NetworkCommand<TCommand> right)
        {
            int comparison = left.ExecutionTick.CompareTo(right.ExecutionTick);
            if (comparison != 0) return comparison;
            comparison = left.Id.Player.Value.CompareTo(right.Id.Player.Value);
            return comparison != 0 ? comparison : left.Id.Sequence.CompareTo(right.Id.Sequence);
        }
    }
}
