using System.Globalization;
using System.Reflection;
using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class HudPresentationTests
    {
        [TestCase(0d, "")]
        [TestCase(-1d, "")]
        [TestCase(1.26d, "1,3")]
        [TestCase(0.04d, "0,0")]
        [TestCase(1.8d, "1,8")]
        [TestCase(4d, "4,0")]
        public void Seconds_UsesOneCommaDecimalRegardlessOfCurrentCulture(double remaining, string expected)
        {
            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                foreach (string culture in new[] { "en-US", "es-ES" })
                {
                    CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                    Assert.That(HudPresentation.Seconds(remaining), Is.EqualTo(expected), culture);
                }
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }

        [TestCase(10d, 8d, 2f, 1f)]
        [TestCase(10d, 9d, 2f, 0.5f)]
        [TestCase(10d, 10d, 2f, 0f)]
        [TestCase(10d, 11d, 2f, 0f)]
        [TestCase(10d, 0d, 2f, 1f)]
        [TestCase(10d, 9d, 0f, 0f)]
        public void Fill_IsRemainingFractionClamped(double readyAt, double now, float cooldown, float expected)
            => Assert.That(HudPresentation.Fill(readyAt, now, cooldown), Is.EqualTo(expected));

        [TestCase(ActionReason.Cooldown, "En recarga")]
        [TestCase(ActionReason.OutOfRange, "Fuera de alcance")]
        [TestCase(ActionReason.Blocked, "Bloqueado")]
        [TestCase(ActionReason.ExcessiveMass, "Demasiado pesado")]
        [TestCase(ActionReason.NoTarget, "Sin objetivo")]
        [TestCase(ActionReason.MissingCapability, "No se puede manipular")]
        [TestCase(ActionReason.Invalid, "")]
        [TestCase(ActionReason.Accepted, "")]
        [TestCase(ActionReason.DuplicateOrObsolete, "")]
        [TestCase(ActionReason.Downed, "")]
        [TestCase(ActionReason.UnavailableBody, "")]
        public void Message_MapsOnlyRequestedRejections(ActionReason reason, string expected)
            => Assert.That(HudPresentation.Message(reason), Is.EqualTo(expected));

        [TestCase(TargetQueryReason.Valid, true)]
        [TestCase(TargetQueryReason.NoTarget, false)]
        [TestCase(TargetQueryReason.BlockedByGeometry, false)]
        [TestCase(TargetQueryReason.OutOfRange, false)]
        [TestCase(TargetQueryReason.MissingCapability, false)]
        public void Reticle_OnlyValidReasonIsCyan(TargetQueryReason reason, bool valid)
            => Assert.That(HudPresentation.ReticleColor(reason, Color.white, Color.cyan),
                Is.EqualTo(valid ? Color.cyan : Color.white));

        [TestCase(5d, 1f)]
        [TestCase(5.6d, 0.5f)]
        [TestCase(6.2d, 0f)]
        [TestCase(7d, 0f)]
        public void Message_FadesOverOnePointTwoSeconds(double now, float alpha)
            => Assert.That(HudPresentation.MessageAlpha(5d, now, 1.2f), Is.EqualTo(alpha).Within(0.00001f));

        [Test]
        public void Slot_AppliesSelectionFillAndRemainingText()
        {
            var root = new GameObject("Slot");
            var imageObject = new GameObject("Fill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var textObject = new GameObject("Seconds", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            try
            {
                var slot = root.AddComponent<AbilitySlotView>();
                var image = imageObject.GetComponent<UnityEngine.UI.Image>();
                var text = textObject.GetComponent<TMPro.TextMeshProUGUI>();
                SetField(slot, "_selection", image);
                SetField(slot, "_cooldownFill", image);
                SetField(slot, "_seconds", text);
                slot.Configure(2f);
                slot.SetState(new AbilityState(new PlayerId(1), AbilityKind.Push, 10d, 1, true));
                slot.SetSelected(true);
                slot.Render(9d);
                Assert.That(image.enabled, Is.True);
                Assert.That(image.fillAmount, Is.EqualTo(0.5f));
                Assert.That(text.text, Is.EqualTo("1,0"));
                slot.Render(10d);
                slot.SetSelected(false);
                Assert.That(image.enabled, Is.False);
                Assert.That(image.fillAmount, Is.Zero);
                Assert.That(text.text, Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(imageObject);
                Object.DestroyImmediate(textObject);
            }
        }

        [Test]
        public void MessageView_IgnoresDuplicatesAndClearsAtExpiry()
        {
            var root = new GameObject("Message", typeof(CanvasGroup));
            try
            {
                var view = root.AddComponent<ActionMessageView>();
                var group = root.GetComponent<CanvasGroup>();
                SetField(view, "_group", group);
                view.Show(new ActionResult(default, ActionReason.Cooldown, default, 0), 5d);
                Assert.That(group.alpha, Is.EqualTo(1f));
                view.Show(new ActionResult(default, ActionReason.DuplicateOrObsolete, default, 0), 5.6d);
                view.Render(5.6d);
                Assert.That(group.alpha, Is.EqualTo(0.5f).Within(0.00001f));
                view.Render(6.3d);
                Assert.That(group.alpha, Is.Zero);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void SetField(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
