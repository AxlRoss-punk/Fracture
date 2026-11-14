using Fracture.Contracts;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Adapta flancos consumidos a botones Fusion, dejando una muestra de liberación entre usos.</summary>
    public sealed class NetInputMapper
    {
        private int _jumps, _shots;
        private bool _jump, _shot;
        private bool _scriptedCached, _scriptedCapturing;
        private ulong _scriptedTick;
        private NetPlayerInput _scriptedLast;

        /// <summary>QA: un poll repetido no vuelve a encolar el mismo flanco en Pulse.</summary>
        public NetPlayerInput MapScripted(PlayerInputFrame frame, bool capturing, ulong tick, int lifeGeneration)
        {
            if (_scriptedCached && _scriptedTick == tick && _scriptedCapturing == capturing
                && _scriptedLast.LifeGeneration == lifeGeneration) return _scriptedLast;
            _scriptedLast = Map(frame, capturing);
            _scriptedLast.LifeGeneration = lifeGeneration;
            _scriptedCached = true; _scriptedTick = tick; _scriptedCapturing = capturing;
            return _scriptedLast;
        }

        public NetPlayerInput Map(PlayerInputFrame frame, bool capturing)
        {
            if (!capturing) { _jumps = _shots = 0; _jump = _shot = false; }
            var input = new NetPlayerInput { Move = capturing ? frame.Move : default, Yaw = frame.Yaw, Pitch = frame.Pitch };
            input.Buttons.Set(NetPlayerInput.ButtonJump, Pulse(capturing && frame.JumpPressed, ref _jumps, ref _jump));
            input.Buttons.Set(NetPlayerInput.ButtonFire, Pulse(capturing && frame.AbilityPressed, ref _shots, ref _shot));
            input.Buttons.Set(NetPlayerInput.ButtonSprint, capturing && frame.SprintHeld);
            input.Buttons.Set(NetPlayerInput.ButtonInteract, capturing && frame.InteractHeld);
            input.Buttons.Set(NetPlayerInput.ButtonRetry, frame.RetryHeld);
            input.Buttons.Set(NetPlayerInput.ButtonGravity, frame.SelectedAbility == AbilityKind.Gravity);
            return input;
        }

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
