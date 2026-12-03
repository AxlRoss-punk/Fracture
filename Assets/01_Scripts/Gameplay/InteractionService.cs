using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Un servicio por jugador en la autoridad. El conductor aporta pose y tick.</summary>
    public sealed class InteractionService
    {
        private readonly IInteractionWorld _world;
        private readonly float _range;
        private bool _hasStep;
        private ulong _lastTick;
        private double _lastTime;
        private CampaignRuntimePorts _campaign;
        private bool _pressHeld;
        public void BindCampaign(CampaignRuntimePorts campaign)
        {
            if (!ReferenceEquals(_campaign, campaign)) _pressHeld = true;
            _campaign = campaign;
        }
        public PlayerId Player { get; }
        public ulong Generation { get; private set; } = 1;
        public bool IsActive { get; private set; } = true;
        public IInteractable CurrentFocus { get; private set; }
        public event Action<IInteractable> FocusChanged;
        public event Action<InteractionResult> InteractionResolved;

        public InteractionService(PlayerId player, IInteractionWorld world, InteractionData data)
            : this(player, world, ReadRange(data)) { }

        /// <summary>Entrada de datos copiados; permite probar el dominio sin crear un asset Unity.</summary>
        public InteractionService(PlayerId player, IInteractionWorld world, float range)
        {
            if (!player.IsValid || world == null || float.IsNaN(range) || float.IsInfinity(range) || range <= 0f)
                throw new ArgumentException("La interacción requiere jugador, puerto y datos válidos.");
            Player = player;
            _world = world;
            _range = range;
        }

        private static float ReadRange(InteractionData data)
        {
            if (!data || !data.IsValid) throw new ArgumentException("InteractionData inválido.", nameof(data));
            return data.Range;
        }

        public void SetActive(bool active)
        {
            if (IsActive == active) return;
            SetFocus(null);
            Generation = checked(Generation + 1);
            IsActive = active;
            if (_campaign != null && !active) _pressHeld = true;
        }

        /// <summary>El parámetro de generación procede del conductor, nunca concede permiso remoto.</summary>
        public InteractionResult Simulate(in PlayerInputFrame input, ulong generation,
            Vector3 origin, Vector3 forward, in SimulationStep step, DevicePickupIntent? devicePickup = null)
            => SimulateCore(input, generation, origin, forward, step, devicePickup, default);
        public InteractionResult SimulateCampaign(in PlayerInputFrame input, ulong generation,
            Vector3 origin, Vector3 forward, in SimulationStep step, CampaignActionContext context,
            DevicePickupIntent? devicePickup = null)
            => SimulateCore(input, generation, origin, forward, step, devicePickup, context);
        private InteractionResult SimulateCore(in PlayerInputFrame input, ulong generation,
            Vector3 origin, Vector3 forward, in SimulationStep step, DevicePickupIntent? devicePickup,
            CampaignActionContext context)
        {
            if (_campaign != null && !_campaign.Accepts(context, Player, Generation, context.Target, context.TargetGeneration))
            { SetFocus(null); return new InteractionResult(default, InteractionReason.Obsolete); }
            if (generation != Generation) return new InteractionResult(default, InteractionReason.Obsolete);
            if (!IsActive) return new InteractionResult(default, InteractionReason.InactivePlayer);
            if (step.DeltaTime <= 0f || (_hasStep && (step.Tick <= _lastTick || step.Time < _lastTime)))
                return new InteractionResult(default, InteractionReason.Obsolete);
            _hasStep = true;
            _lastTick = step.Tick;
            _lastTime = step.Time;
            bool press = input.InteractHeld && !_pressHeld;
            _pressHeld = input.InteractHeld;
            InteractionQuery query;
            try { query = new InteractionQuery(origin, forward, _range); }
            catch (ArgumentException)
            {
                SetFocus(null);
                return Publish(new InteractionResult(default, InteractionReason.Invalid));
            }
            InteractionQueryResult hit = _world.Query(query);
            // Comprobar también la distancia aportada por el adaptador; el límite es inclusivo.
            bool inRange = hit.IsValid && !float.IsNaN(hit.Distance)
                && hit.Distance >= 0f && hit.Distance <= _range;
            SetFocus(inRange ? hit.Target : null);
            if (CurrentFocus == null)
                return Publish(new InteractionResult(default, hit.IsValid ? InteractionReason.OutOfRange
                    : hit.Reason == InteractionQueryReason.Blocked ? InteractionReason.Blocked
                    : hit.Reason == InteractionQueryReason.OutOfRange ? InteractionReason.OutOfRange
                    : InteractionReason.NoTarget));
            if (!input.InteractHeld)
            {
                CurrentFocus.CancelInteraction(Player, Generation);
                return Publish(new InteractionResult(CurrentFocus.Id, InteractionReason.Interrupted,
                    CurrentFocus.GetState(Player).Progress));
            }
            if (_campaign != null)
            {
                if (CurrentFocus is IPressInteractable && !press)
                    return Publish(new InteractionResult(CurrentFocus.Id, InteractionReason.Interrupted));
                var target = CurrentFocus as ICampaignActionTarget;
                if (context.Target != (target?.ActionTargetId ?? default)
                    || context.TargetGeneration != (target?.ActionTargetGeneration ?? 0))
                    return Publish(new InteractionResult(CurrentFocus.Id, InteractionReason.Obsolete));
            }
            // Offline resuelve la identidad desde el mismo rayo validado. Fusion siempre aporta la intención
            // observada por el cliente; ni una identidad ni una época se corrigen a favor de una solicitud vieja.
            DevicePickupIntent intent = devicePickup ?? (CurrentFocus is IDevicePieceInteractable piece
                ? new DevicePickupIntent(piece.PieceId, piece.DeviceEpoch) : default);
            var interaction = new ValidatedInteraction(Player, Generation, step, true, intent, context, hit.Distance);
            return Publish(CurrentFocus.TryInteract(interaction));
        }

        private InteractionResult Publish(InteractionResult result)
        {
            InteractionResolved?.Invoke(result);
            return result;
        }

        private void SetFocus(IInteractable focus)
        {
            if (ReferenceEquals(CurrentFocus, focus)) return;
            CurrentFocus?.CancelInteraction(Player, Generation);
            CurrentFocus = focus;
            FocusChanged?.Invoke(focus);
        }
    }
}
