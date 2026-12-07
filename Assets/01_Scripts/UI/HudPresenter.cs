using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class HudPresenter : MonoBehaviour
    {
        [SerializeField] private AbilitySlotView _push;
        [SerializeField] private AbilitySlotView _gravity;
        [SerializeField] private ReticleView _reticle;
        [SerializeField] private ActionMessageView _message;
        [SerializeField] private ObjectiveView _objective;
        [SerializeField] private NextStepView _nextStep;
        [SerializeField] private InteractionPromptView _interaction;
        [SerializeField] private PlayerStatusView _status;
        [Serializable] public sealed class DeviceAbilitySlot { public AbilityKind Ability; public AbilitySlotView View; }
        [SerializeField] private DeviceAbilitySlot[] _additionalAbilities = Array.Empty<DeviceAbilitySlot>();
        private readonly DeviceMessageCursor _deviceMessages = new DeviceMessageCursor();
        private ulong _deviceEpoch;
        private bool _bossPermissions;
        // D-065: estilo y disposición de líneas finas (solo presentación; HudTheme.Enabled = salida segura).
        private void Awake() => HudLayoutApplier.Attach(this);
        public void SetBossPermissions(AbilityPermissionSnapshot state)
        {
            _bossPermissions = true;
            if (_push) _push.SetPermission(state.Allows(AbilityKind.Push), BossProgressionPresentation.Locked);
            if (_gravity) _gravity.SetPermission(state.Allows(AbilityKind.Gravity), BossProgressionPresentation.Locked);
            if (_additionalAbilities != null) foreach (var slot in _additionalAbilities)
                if (slot != null && slot.View) slot.View.SetPermission(state.Allows(slot.Ability), BossProgressionPresentation.Locked);
            if (_nextStep) _nextStep.ClearDevice();
            Render();
        }
        private Func<double> _simulationTime;
        private CampaignStoryPresentation _story;
        private MissionBriefingView _storyBriefing;
        private ulong _storyEpoch;
        private bool _storyCompleted;
        private static Guid _storyRun;
        private static readonly HashSet<string> StoryHistory = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStoryHistory() { _storyRun = Guid.Empty; StoryHistory.Clear(); }

        public void BindStory(LevelId level, Guid run, MissionBriefingView briefing, MissionSnapshot initial)
        {
            _story = null; _storyBriefing = null;
            if (_message) _message.ClearStory();
            if (level == LevelId.None) return; // El briefing del laboratorio conserva su comportamiento.
            if (run != _storyRun) { _storyRun = run; StoryHistory.Clear(); }
            // Guid.Empty cubre escenas directas/QA hasta la siguiente sesión de Play o llegada de campaña.
            ISet<string> history = StoryHistory;
            _story = new CampaignStoryPresentation(level, history);
            _storyBriefing = briefing;
            _storyEpoch = initial.Epoch;
            _storyCompleted = initial.IsCompleted;
            string entryId = level + ".briefing";
            if ((!history.Add(entryId) || initial.ActivatedCount > 0) && briefing)
                briefing.Unbind();
            _story.ObserveMission(initial);
        }

        public void SetStoryReceiver(ulong epoch, bool active)
        { _story?.ObserveReceiver(epoch, active); ClearStoryOnEpoch(); }
        public void SetStoryNexus(NexusSnapshot snapshot)
        { _story?.ObserveNexus(snapshot); ClearStoryOnEpoch(); }

        private void ClearStoryOnEpoch()
        {
            if (_story == null || _story.Epoch == _storyEpoch) return;
            _storyEpoch = _story.Epoch;
            if (_message) _message.ClearStory();
            if (_storyBriefing) _storyBriefing.Unbind();
        }

        /// <summary>Aviso breve con la vía de mensajes existente (D-062: «¡Emboscada!»).</summary>
        public void ShowNotice(string message)
        {
            if (_message && !string.IsNullOrWhiteSpace(message)) _message.ShowText(message, Time.unscaledTimeAsDouble);
        }

        public void SetDevice(DeviceAssemblySnapshot state)
        {
            if (_bossPermissions) return;
            if (_deviceEpoch != state.Epoch && _message) _message.Clear();
            _deviceEpoch = state.Epoch;
            if (_push) _push.SetPermission(state.Allows(AbilityKind.Push), DevicePresentation.LockedText(state, AbilityKind.Push));
            if (_gravity) _gravity.SetPermission(state.Allows(AbilityKind.Gravity), DevicePresentation.LockedText(state, AbilityKind.Gravity));
            if (_additionalAbilities != null) foreach (var slot in _additionalAbilities)
                if (slot != null && slot.View) slot.View.SetPermission(state.Allows(slot.Ability), DevicePresentation.LockedText(state, slot.Ability));
            if (_nextStep) _nextStep.SetDevice(state);
            string message = _deviceMessages.Observe(state);
            if (_message && message.Length > 0) _message.ShowText(message, Time.unscaledTimeAsDouble);
            Render();
        }

        public void SetMission(MissionSnapshot snapshot)
        {
            _storyCompleted = snapshot.IsCompleted;
            _story?.ObserveMission(snapshot);
            ClearStoryOnEpoch();
            if (_objective) _objective.Show(snapshot);
            if (_nextStep) _nextStep.Show(snapshot);
            if (_status) _status.SetMission(snapshot);
        }
        public void SetLife(PlayerLifeSnapshot snapshot) { if (_status) _status.SetLife(snapshot); }
        public void SetHealthMode(bool health) { if (_status) _status.SetHealthMode(health); }
        public void SetRetry(RetrySnapshot snapshot) { if (_status) _status.SetRetry(snapshot); }
        public void SetCampaign(CampaignSnapshot snapshot) { if (_status) _status.SetCampaign(snapshot); }
        public void SetCampaignMessage(string message) { if (_status) _status.SetCampaignMessage(message); }
        public void SetInteraction(string displayName, ObjectiveSnapshot state)
        {
            if (_interaction) _interaction.Show(displayName, state);
        }
        public void SetTrapInteraction(bool armed)
        { if (_interaction) _interaction.ShowAction(armed ? "Liberar peso" : "Rearmar peso — despeja la posición"); }
        public void SetInstantInteraction(string name)
        { if (_interaction) _interaction.ShowAction("Recoger " + name); }

        // Cápsula con energía y escudo completos: la recogida se rechaza (ResourceFull); no anunciar E.
        public void SetCapsuleInteraction(string name, bool full)
        {
            if (!full) SetInstantInteraction(name);
            else if (_interaction) _interaction.ShowInfo(CapsulePromptRules.FullText);
        }

        public void Bind(Func<double> simulationTime, float pushCooldown, float gravityCooldown)
        {
            _simulationTime = simulationTime ?? throw new ArgumentNullException(nameof(simulationTime));
            _deviceMessages.Clear();
            SetDevice(DeviceAssemblySnapshot.Unrestricted);
            if (_push) _push.Configure(pushCooldown);
            if (_gravity) _gravity.Configure(gravityCooldown);
            if (_message) _message.Clear();
            if (_objective) _objective.Clear();
            if (_nextStep) _nextStep.ClearMission();
            if (_interaction) _interaction.Clear();
            if (_status) _status.Clear();
        }

        public void SetState(AbilityState state)
        {
            if (state.Kind == AbilityKind.Push && _push) _push.SetState(state);
            if (state.Kind == AbilityKind.Gravity && _gravity) _gravity.SetState(state);
            Render();
        }

        public void SetSelected(AbilityKind kind)
        {
            if (_push) _push.SetSelected(kind == AbilityKind.Push);
            if (_gravity) _gravity.SetSelected(kind == AbilityKind.Gravity);
            if (_additionalAbilities != null) foreach (var slot in _additionalAbilities)
                if (slot != null && slot.View) slot.View.SetSelected(slot.Ability == kind);
            // Evita mostrar la validez de la habilidad anterior hasta la siguiente consulta.
            SetTarget(default);
        }

        public void SetTarget(TargetQueryResult target)
        {
            if (_reticle) _reticle.Show(target);
        }

        public void ShowResult(ActionResult result)
        {
            if (_bossPermissions && result.Reason == ActionReason.AbilityLocked)
            { if (_message) _message.ShowText(BossProgressionPresentation.Locked, Time.unscaledTimeAsDouble); return; }
            if (_simulationTime != null && _message)
                _message.Show(result, Time.unscaledTimeAsDouble);
        }

        private void Update() => Render();
        private void Render()
        {
            if (_simulationTime == null) return;
            double now = _simulationTime();
            if (_push) _push.Render(now);
            if (_gravity) _gravity.Render(now);
            if (_additionalAbilities != null) foreach (var slot in _additionalAbilities)
                if (slot != null && slot.View) slot.View.Render(now);
            if (_message) _message.Render(Time.unscaledTimeAsDouble);
            if (_story != null && _message && _story.TryTake(
                (_message.IsVisible && (!_storyCompleted || _message.IsStoryVisible || _message.IsDeviceVisible))
                || (_storyBriefing && _storyBriefing.IsVisible), out string story, combine: _storyCompleted))
                _message.ShowStory(story, Time.unscaledTimeAsDouble);
            if (_status) _status.Render(now);
        }

        public void Unbind()
        {
            _story = null; _storyBriefing = null; _storyEpoch = 0;
            _deviceMessages.Clear();
            SetDevice(DeviceAssemblySnapshot.Unrestricted);
            if (_nextStep) _nextStep.ClearDevice();
            _simulationTime = null;
            if (_push) { _push.SetState(default); _push.SetSelected(false); _push.Render(0); }
            if (_gravity) { _gravity.SetState(default); _gravity.SetSelected(false); _gravity.Render(0); }
            if (_additionalAbilities != null) foreach (var slot in _additionalAbilities)
                if (slot != null && slot.View) { slot.View.SetState(default); slot.View.SetSelected(false); slot.View.Render(0); }
            SetTarget(default);
            if (_message) _message.Clear();
            if (_objective) _objective.Clear();
            if (_nextStep) _nextStep.ClearMission();
            if (_interaction) _interaction.Clear();
            if (_status) _status.Clear();
        }
    }
}
