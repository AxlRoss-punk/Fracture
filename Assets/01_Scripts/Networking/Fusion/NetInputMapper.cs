using Fracture.Contracts;
using System.Collections.Generic;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Adapta flancos consumidos a botones Fusion, dejando una muestra de liberación entre usos.</summary>
    public sealed class NetInputMapper
    {
        private int _jumps, _shots;
        private bool _jump, _shot;
        private int _removals, _resets;
        private bool _removal, _reset;
        private int _prepares, _throws;
        private bool _prepare, _throw;
        private bool _scriptedCached, _scriptedCapturing;
        private ulong _scriptedTick;
        private NetPlayerInput _scriptedLast;
        private AbilityKind _selection;
        private ulong _shieldSample;
        private readonly HashSet<AbilityKind> _additionalAbilities = new HashSet<AbilityKind>();
        public void RegisterAbility(AbilityKind kind) { if (kind != AbilityKind.None) _additionalAbilities.Add(kind); }
        private static bool BuiltIn(AbilityKind kind) => kind == AbilityKind.Push || kind == AbilityKind.Gravity
            || kind == AbilityKind.Magnetism || kind == AbilityKind.Wind;

        public static SimulationStep ScriptedStep(IScriptedPlayerInput source, ulong simulationTick,
            ulong inputTick, float deltaTime)
        {
            // Fusion recoge el lote completo antes de simularlo: Tick permanece fijo en OnInput.
            // Conservar el reloj del continuo; su navegación depende de snapshots ya simulados.
            ulong tick = source is IScriptedInputClock clock && clock.UseInputTick ? inputTick : simulationTick;
            return new SimulationStep(tick, deltaTime, tick * (double)deltaTime);
        }

        /// <summary>QA continuo: mantener el mismo botón atraviesa huecos de entrada sin crear
        /// otros flancos. El host sigue usando WasPressed y validando su raycast/cooldown.</summary>
        public NetPlayerInput MapScriptedHeld(PlayerInputFrame frame, bool capturing, ulong tick,
            int lifeGeneration, bool abilityHeld)
        {
            var input = MapScripted(frame, capturing, tick, lifeGeneration);
            bool known = BuiltIn(frame.SelectedAbility) || _additionalAbilities.Contains(frame.SelectedAbility);
            input.Buttons.Set(NetPlayerInput.ButtonFire,
                input.Buttons.IsSet(NetPlayerInput.ButtonFire) || (capturing && known && abilityHeld));
            return input;
        }

        /// <summary>QA: un poll repetido no vuelve a encolar el mismo flanco en Pulse.</summary>
        public NetPlayerInput MapScripted(PlayerInputFrame frame, bool capturing, ulong tick, int lifeGeneration)
        {
            if (_scriptedCached && _scriptedTick == tick && _scriptedCapturing == capturing
                && _scriptedLast.LifeGeneration == lifeGeneration) return _scriptedLast;
            if (_scriptedCached && _scriptedLast.LifeGeneration != lifeGeneration) ClearEdges();
            _scriptedLast = Map(frame, capturing);
            _scriptedLast.LifeGeneration = lifeGeneration;
            _scriptedCached = true; _scriptedTick = tick; _scriptedCapturing = capturing;
            return _scriptedLast;
        }

        public NetPlayerInput Map(PlayerInputFrame frame, bool capturing)
        {
            bool magnetic = frame.SelectedAbility == AbilityKind.Magnetism;
            bool known = BuiltIn(frame.SelectedAbility) || _additionalAbilities.Contains(frame.SelectedAbility);
            if (!capturing) ClearEdges();
            if (_selection != frame.SelectedAbility) { _shots = 0; _shot = false; }
            _selection = frame.SelectedAbility;
            if (!capturing || !magnetic) { _removals = _resets = 0; _removal = _reset = false; }
            var input = new NetPlayerInput { Move = capturing ? frame.Move : default, Yaw = frame.Yaw, Pitch = frame.Pitch,
                Capturing = capturing, AdditionalAbility = known && !BuiltIn(frame.SelectedAbility) ? frame.SelectedAbility : AbilityKind.None,
                EquipmentSequence = capturing ? frame.EquipmentSequence : 0, ToggleWeapon = capturing && frame.ToggleWeapon };
            input.Buttons.Set(NetPlayerInput.ButtonJump, Pulse(capturing && frame.JumpPressed, ref _jumps, ref _jump));
            if (!known) { _shots = 0; _shot = false; }
            input.Buttons.Set(NetPlayerInput.ButtonFire, Pulse(capturing && known && frame.AbilityPressed, ref _shots, ref _shot));
            input.Buttons.Set(NetPlayerInput.ButtonSprint, capturing && frame.SprintHeld);
            input.Buttons.Set(NetPlayerInput.ButtonInteract, capturing && frame.InteractHeld);
            input.Buttons.Set(NetPlayerInput.ButtonRetry, frame.RetryHeld);
            input.ShieldSample = checked(++_shieldSample);
            input.Buttons.Set(NetPlayerInput.ButtonShield, capturing && frame.ShieldHeld);
            input.Buttons.Set(NetPlayerInput.ButtonGrenadePrepare, Pulse(capturing && frame.GrenadePreparePressed, ref _prepares, ref _prepare));
            input.Buttons.Set(NetPlayerInput.ButtonGrenadeThrow, Pulse(capturing && frame.GrenadeThrowPressed, ref _throws, ref _throw));
            input.Buttons.Set(NetPlayerInput.ButtonGrenadeGravity, frame.GrenadeGravity);
            input.Buttons.Set(NetPlayerInput.ButtonGrenadeNegative, frame.MagneticPolarity == MagneticPolarity.Negative);
            input.Buttons.Set(NetPlayerInput.ButtonGravity, frame.SelectedAbility == AbilityKind.Gravity);
            input.Buttons.Set(NetPlayerInput.ButtonMagnetism, magnetic);
            input.Buttons.Set(NetPlayerInput.ButtonWind, frame.SelectedAbility == AbilityKind.Wind);
            input.Buttons.Set(NetPlayerInput.ButtonMagneticNegative, magnetic && frame.MagneticPolarity == MagneticPolarity.Negative);
            input.Buttons.Set(NetPlayerInput.ButtonMagneticRemove, Pulse(capturing && magnetic && frame.MagnetismRemovePressed, ref _removals, ref _removal));
            input.Buttons.Set(NetPlayerInput.ButtonMagneticReset, Pulse(capturing && magnetic && frame.MagnetismResetPressed, ref _resets, ref _reset));
            return input;
        }

        private void ClearEdges()
        { _jumps = _shots = _removals = _resets = _prepares = _throws = 0; _jump = _shot = _removal = _reset = _prepare = _throw = false; }
        public void DiscardPendingActions() { ClearEdges(); _scriptedCached = false; }

        private static bool Pulse(bool requested, ref int pending, ref bool previous)
        {
            if (requested) ++pending;
            bool pressed = !previous && pending > 0;
            if (pressed) --pending;
            previous = pressed;
            return pressed;
        }
    }
}
