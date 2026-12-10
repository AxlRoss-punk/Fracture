using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class MissionBriefingView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text _text;
        [SerializeField] private CanvasGroup _group;
        [SerializeField, TextArea] private string _message = MissionBriefingPresentation.DefaultText;
        [SerializeField] private LevelId _storyLevel = LevelId.None;
        [SerializeField, Min(0f)] private float _duration = 10f;
        private readonly MissionBriefingPresentation _presentation = new MissionBriefingPresentation();
        private Func<double> _simulationTime;
        private StoryBackdrop _backdrop;
        public StoryBackdrop Backdrop => _backdrop;
        public LevelId StoryLevel => _storyLevel;
        public bool IsVisible => isActiveAndEnabled && _presentation.IsVisible;

        public void Bind(Func<double> simulationTime, MissionSnapshot snapshot, double elapsed = 0d)
        {
            _simulationTime = simulationTime ?? throw new ArgumentNullException(nameof(simulationTime));
            _presentation.Begin(snapshot, _simulationTime(), _duration, elapsed);
            Present();
        }

        public void SetMission(MissionSnapshot snapshot)
        {
            _presentation.SetMission(snapshot);
            Present();
        }

        private void Update()
        {
            if (_simulationTime == null || !_presentation.IsVisible) return;
            _presentation.Render(_simulationTime());
            if (!_presentation.IsVisible) Present();
        }

        private void Present()
        {
            string text = !_presentation.IsVisible ? string.Empty
                : _storyLevel == LevelId.None ? _message : CampaignStory.Intro(_storyLevel) + "\n" + _message;
            // D-067 A8 / D-067f: con texto de historia, escena a pantalla completa y el texto en su franja de diálogo.
            bool story = _presentation.IsVisible && _storyLevel != LevelId.None;
            if (story && !_backdrop) _backdrop = StoryBackdrop.Create(transform);
            if (_backdrop) { if (story) _backdrop.Show(StoryBackdropTable.ForLevel(_storyLevel), text); else _backdrop.Hide(); }
            if (_text) _text.text = text; // queda bajo el lienzo de historia (orden 80)
            // El grupo opcional oculta también el fondo, sin desactivar esta vista.
            if (_group) _group.alpha = _presentation.IsVisible ? 1f : 0f;
        }

        public void Unbind()
        {
            _simulationTime = null;
            _presentation.Clear();
            Present();
        }

        private void OnDisable() => Unbind();

        private void OnDestroy() { if (!_backdrop) return; if (Application.isPlaying) Destroy(_backdrop.gameObject); else DestroyImmediate(_backdrop.gameObject); }
    }
}
