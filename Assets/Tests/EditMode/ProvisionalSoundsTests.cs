using System;
using System.Reflection;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    // Relevo 2 F4-03: solo síntesis de muestras; nunca Play, AudioClip ni un dispositivo de audio.
    public sealed class ProvisionalSoundsTests
    {
        private static float[] Samples(SoundCue cue)
        {
            MethodInfo generate = typeof(ProvisionalSounds).GetMethod("CreateSamples", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(generate, Is.Not.Null);
            return (float[])generate.Invoke(null, new object[] { cue });
        }

        [TestCase(SoundCue.Click, 3087)]
        [TestCase(SoundCue.Invalid, 7056)]
        [TestCase(SoundCue.Push, 6174)]
        [TestCase(SoundCue.Gravity, 19845)]
        [TestCase(SoundCue.Activate, 14112)]
        [TestCase(SoundCue.Down, 17640)]
        [TestCase(SoundCue.Respawn, 13231)]
        [TestCase(SoundCue.Victory, 39690)]
        public void CueHasExpectedDurationFiniteBoundedSignalAndSoftEdges(SoundCue cue, int expectedSamples)
        {
            float[] data = Samples(cue);
            Assert.That(data.Length, Is.EqualTo(expectedSamples));
            float peak = 0f;
            foreach (float sample in data)
            {
                Assert.That(float.IsNaN(sample) || float.IsInfinity(sample), Is.False);
                peak = Math.Max(peak, Math.Abs(sample));
            }
            Assert.That(peak, Is.InRange(0.1f, 0.95f), "Señal presente sin superar el límite de amplitud existente.");
            Assert.That(data[0], Is.Zero);
            Assert.That(Math.Abs(data[data.Length - 1]), Is.LessThan(0.01f));
        }

        [TestCase(SoundCue.Click)]
        [TestCase(SoundCue.Invalid)]
        [TestCase(SoundCue.Push)]
        [TestCase(SoundCue.Gravity)]
        [TestCase(SoundCue.Activate)]
        [TestCase(SoundCue.Down)]
        [TestCase(SoundCue.Respawn)]
        [TestCase(SoundCue.Victory)]
        public void CueIsDeterministicAndGenerationDoesNotCountAsPlayback(SoundCue cue)
        {
            int playedBefore = ProvisionalSounds.PlayedCount;
            SoundCue lastBefore = ProvisionalSounds.LastCue;
            CollectionAssert.AreEqual(Samples(cue), Samples(cue));
            Assert.That(ProvisionalSounds.PlayedCount, Is.EqualTo(playedBefore));
            Assert.That(ProvisionalSounds.LastCue, Is.EqualTo(lastBefore));
        }
    }
}
