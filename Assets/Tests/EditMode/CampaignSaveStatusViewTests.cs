using System.Reflection;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>Con Health activo las vidas solo aparecen en PlayerHealthView; el aviso de guardado se conserva.</summary>
    public sealed class CampaignSaveStatusViewTests
    {
        private GameObject _root;
        private TMPro.TextMeshProUGUI _text;
        private CampaignSaveStatusView _view;
        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Guardado", typeof(RectTransform));
            var textObject = new GameObject("Texto", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            textObject.transform.SetParent(_root.transform, false);
            _text = textObject.GetComponent<TMPro.TextMeshProUGUI>();
            _view = _root.AddComponent<CampaignSaveStatusView>();
            typeof(CampaignSaveStatusView).GetField("_text", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_view, _text);
        }
        [TearDown] public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void WithoutHealthShowsLivesAndMessage()
        {
            _view.Present("Guardado", 2);
            Assert.That(_text.text, Is.EqualTo("Vidas del equipo: 2\nGuardado"));
        }
        [Test]
        public void HealthModeHidesDuplicateLivesAndRestoresThemWhenLeft()
        {
            _view.Present("", 3);
            _view.LivesShownByHealth = true;
            Assert.That(_text.text, Is.Empty);
            _view.Present("Guardado", 2);
            Assert.That(_text.text, Is.EqualTo("Guardado"));
            _view.LivesShownByHealth = false;
            Assert.That(_text.text, Is.EqualTo("Vidas del equipo: 2\nGuardado"));
        }
    }
}
