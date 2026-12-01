using Fracture.AI;
using Fracture.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelLocomotionAnimatorTests
    {
        [Test]
        public void SpeedIgnoresVerticalMotionAndConvergesToHorizontalSpeed()
        {
            float speed = 0f;
            for (int i = 0; i < 120; i++)
                speed = SentinelLocomotionAnimator.Smooth(speed, Vector3.zero, new Vector3(0.02f, 5f, 0f), 1f / 60f, 0.2f);
            Assert.That(speed, Is.EqualTo(1.2f).Within(0.01f));
        }

        [Test]
        public void ZeroDeltaTimeKeepsCurrentSpeed()
            => Assert.That(SentinelLocomotionAnimator.Smooth(0.7f, Vector3.zero, Vector3.one, 0f, 0.2f), Is.EqualTo(0.7f));

        [Test]
        public void DraggedOrToppledNeutralizedGuardianDoesNotWalk()
        {
            Assert.That(SentinelLocomotionAnimator.CanWalk(SentinelState.Neutralized), Is.False);
            Assert.That(SentinelLocomotionAnimator.CanWalk(SentinelState.Manipulated), Is.False);
            Assert.That(SentinelLocomotionAnimator.CanWalk(SentinelState.Chase), Is.True);
            // Arrastre físico a 1 m/s con el estado neutralizado: la velocidad visual cae a 0.
            Assert.That(SentinelLocomotionAnimator.Step(1f, Vector3.zero, new Vector3(1f / 60f, 0f, 0f), 1f / 60f, 0.2f, false, 6f), Is.EqualTo(0f));
        }

        [Test]
        public void TeleportOrRestartIsTreatedAsRepositionNotAStep()
        {
            // Salto de 10 m en un frame (reinicio o corrección del proxy): no activa Andar.
            Assert.That(SentinelLocomotionAnimator.Step(0.5f, Vector3.zero, new Vector3(10f, 0f, 0f), 1f / 60f, 0.2f, true, 6f), Is.EqualTo(0f));
            // Un paso real a 2,2 m/s sí acumula velocidad.
            Assert.That(SentinelLocomotionAnimator.Step(0f, Vector3.zero, new Vector3(2.2f / 60f, 0f, 0f), 1f / 60f, 0.2f, true, 6f), Is.GreaterThan(0f));
        }

        [Test]
        public void PresenterReportsExternalStateForProxies()
        {
            var go = new GameObject("Proxy");
            try
            {
                var presenter = go.AddComponent<SentinelStatePresenter>();
                presenter.SetState(SentinelState.Neutralized);
                Assert.That(presenter.State, Is.EqualTo(SentinelState.Neutralized));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void PlaybackRateIsOneAtRestAndClampedWhileWalking()
        {
            Assert.That(SentinelLocomotionAnimator.PlaybackRate(0f, 1.25f), Is.EqualTo(1f));
            Assert.That(SentinelLocomotionAnimator.PlaybackRate(1.25f, 1.25f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(SentinelLocomotionAnimator.PlaybackRate(0.3f, 1.25f), Is.EqualTo(0.6f));
            Assert.That(SentinelLocomotionAnimator.PlaybackRate(10f, 1.25f), Is.EqualTo(1.8f));
        }
    }
}
