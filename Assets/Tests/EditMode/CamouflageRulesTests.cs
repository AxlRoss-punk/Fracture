using System.Collections.Generic;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>B7 (ESPECIFICACION §10): reglas de camuflaje, sensor por objetivo y cerebro.</summary>
    public sealed class CamouflageRulesTests
    {
        private static readonly CamouflageSettings Settings = new CamouflageSettings(1f, 2f, .5f, 2f, 1f);
        private const float Dt = .02f;
        private readonly List<Object> _created = new List<Object>();
        private static readonly Vector3 Origin = new Vector3(4321f, 1234f, 2468f);
        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; --i) if (_created[i]) Object.DestroyImmediate(_created[i]);
            _created.Clear(); UnityEngine.Physics.SyncTransforms();
        }

        private static CamouflageState Run(CamouflageState state, CamouflageSample sample, int steps)
        { for (int i = 0; i < steps; ++i) state = CamouflageRules.Step(Settings, state, sample, Dt); return state; }
        private static CamouflageSample Still(bool inside = true) => new CamouflageSample(inside, 0f, false, false);

        [Test] public void EnteringTakesExactlyOneSecondAndLeavingBreaksIt()
        {
            var state = Run(default, Still(), 49);
            Assert.That(state.Status, Is.EqualTo(CamouflageStatus.Exposed));
            state = Run(state, Still(), 1);
            Assert.That(state.Status, Is.EqualTo(CamouflageStatus.Camouflaged), "50 pasos de 0,02 = 1 s inclusivo.");
            ulong revision = state.Revision;
            state = Run(state, Still(false), 1);
            Assert.That(state.Status, Is.EqualTo(CamouflageStatus.Outside));
            Assert.That(state.Revision, Is.GreaterThan(revision));
            state = Run(state, Still(), 1);
            Assert.That(state.Status, Is.EqualTo(CamouflageStatus.Exposed), "Volver a entrar reinicia el segundo.");
        }

        [Test] public void SprintOrSpeedAboveTwoBreaksButExactlyTwoIsAllowed()
        {
            var hidden = Run(default, Still(), 50);
            Assert.That(Run(hidden, new CamouflageSample(true, 0f, true, false), 1).Status, Is.EqualTo(CamouflageStatus.Exposed));
            Assert.That(Run(hidden, new CamouflageSample(true, 2.01f, false, false), 1).Status, Is.EqualTo(CamouflageStatus.Exposed));
            Assert.That(Run(hidden, new CamouflageSample(true, 2f, false, false), 1).Status, Is.EqualTo(CamouflageStatus.Camouflaged));
            Assert.That(Run(default, new CamouflageSample(true, 2f, false, false), 50).Status, Is.EqualTo(CamouflageStatus.Camouflaged));
        }

        [Test] public void FiringBreaksAndLocksForOneSecondBeforeCountingAgain()
        {
            var hidden = Run(default, Still(), 50);
            var shot = CamouflageRules.Step(Settings, hidden, new CamouflageSample(true, 0f, false, true), Dt);
            Assert.That(shot.Status, Is.EqualTo(CamouflageStatus.Exposed));
            var locked = Run(shot, Still(), 50);
            Assert.That(locked.Status, Is.EqualTo(CamouflageStatus.Exposed), "Bloqueo de 1 s y luego 1 s de entrada.");
            Assert.That(Run(locked, Still(), 50).Status, Is.EqualTo(CamouflageStatus.Camouflaged));
        }

        [Test] public void InvalidSettingsAreRejectedAndSignatureTracksBalance()
        {
            Assert.Throws<System.ArgumentException>(() => new CamouflageSettings(0f, 2f, .5f, 2f, 1f));
            Assert.Throws<System.ArgumentException>(() => new CamouflageSettings(1f, 2f, 1.5f, 2f, 1f));
            Assert.Throws<System.ArgumentException>(() => new CamouflageSettings(1f, 2f, .5f, .5f, 1f));
            Assert.That(Settings.CombineSignature(1), Is.Not.EqualTo(new CamouflageSettings(1f, 2f, .5f, 3f, 1f).CombineSignature(1)));
            var data = ScriptableObject.CreateInstance<CamouflageData>(); _created.Add(data);
            Assert.That(data.Signature, Is.EqualTo(Settings.CombineSignature(14695981039346656037UL)), "El SO por defecto es el balance §10.");
        }

        [Test] public void VolumeBoundsAreInclusive()
        {
            var go = new GameObject("Escondite"); _created.Add(go);
            go.transform.position = Origin;
            var box = go.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(2, 2, 2);
            var volume = go.AddComponent<CamouflageVolume>();
            Assert.That(volume.IsValid, Is.True);
            Assert.That(volume.Contains(Origin + new Vector3(1f, -1f, 1f)), Is.True, "Esquina exacta cuenta como dentro.");
            Assert.That(volume.Contains(Origin + new Vector3(1.01f, 0, 0)), Is.False);
            box.isTrigger = false; Assert.That(volume.IsValid, Is.False);
        }

        [Test] public void ReducedRangeNeverDropsBelowProximityRadius()
        {
            Assert.That(SentinelDetectionRules.EffectiveRange(12f, 2.5f, .5f), Is.EqualTo(6f));
            Assert.That(SentinelDetectionRules.EffectiveRange(4f, 2.5f, .5f), Is.EqualTo(2.5f));
            Assert.That(SentinelDetectionRules.EffectiveRange(12f, 2.5f, float.NaN), Is.EqualTo(12f));
            Assert.That(SentinelDetectionRules.DetectionMultiplier(.5f), Is.EqualTo(1f));
        }

        private SentinelData Data()
        {
            var d = ScriptableObject.CreateInstance<SentinelData>(); _created.Add(d);
            typeof(SentinelData).GetField("_occluderMask", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(d, (LayerMask)(1 << 0));
            return d;
        }
        private Transform Target(Vector3 offset)
        { var go = new GameObject("Objetivo"); _created.Add(go); go.transform.position = Origin + offset; return go.transform; }

        [Test] public void TwoTargetsWithDifferentCamouflageArePerceivedPerTarget()
        {
            var data = Data();
            Transform hidden = Target(new Vector3(0, 0, 8)), open = Target(new Vector3(0, 0, 10));
            var effects = new Dictionary<Transform, CamouflageEffect> { { hidden, Settings.Effect } };
            UnityEngine.Physics.SyncTransforms();
            var p = SentinelSensor.Sense(Origin, Vector3.forward, new[] { hidden, open }, data, null, effects);
            Assert.That(p.VisibleTarget, Is.EqualTo(1), "A 8 m el camuflado queda fuera de 6 m; el otro, a 10 m, se ve.");
            Assert.That(p.DetectionMultiplier, Is.EqualTo(1f));
            Assert.That(data.DetectionRange, Is.EqualTo(12f), "El sensor no modifica SentinelData.");
            hidden.position = Origin + new Vector3(0, 0, 5); UnityEngine.Physics.SyncTransforms();
            p = SentinelSensor.Sense(Origin, Vector3.forward, new[] { hidden, open }, data, null, effects);
            Assert.That(p.VisibleTarget, Is.Zero);
            Assert.That(p.DetectionMultiplier, Is.EqualTo(2f));
        }

        [Test] public void ProximityAndEstablishedChaseIgnoreCamouflage()
        {
            var data = Data();
            Transform near = Target(new Vector3(0, 0, -2f));
            var effects = new Dictionary<Transform, CamouflageEffect> { { near, Settings.Effect } };
            UnityEngine.Physics.SyncTransforms();
            var p = SentinelSensor.Sense(Origin, Vector3.forward, new[] { near }, data, null, effects);
            Assert.That(p.VisibleTarget, Is.Zero, "Proximidad detrás del Centinela sigue capturando.");
            Assert.That(p.InProximity, Is.True);
            near.position = Origin + new Vector3(0, 0, 9); UnityEngine.Physics.SyncTransforms();
            Assert.That(SentinelSensor.Sense(Origin, Vector3.forward, new[] { near }, data, null, effects).VisibleTarget, Is.EqualTo(-1));
            p = SentinelSensor.Sense(Origin, Vector3.forward, new[] { near }, data, null, effects, near);
            Assert.That(p.VisibleTarget, Is.Zero, "El objetivo de una persecución establecida queda exento.");
            Assert.That(p.DetectionMultiplier, Is.EqualTo(1f));
        }

        [Test] public void BrainDoublesDetectionDelayOnlyForCamouflagedCandidate()
        {
            var data = Data();
            var brain = new SentinelBrain(data, new[] { Vector3.zero, Vector3.forward * 5 });
            var camouflaged = new SentinelPerception(0, Vector3.forward * 5, false, 2f);
            double t = 0;
            for (ulong tick = 1; tick <= 15; ++tick) { t += Dt; brain.Step(camouflaged, Vector3.zero, new SimulationStep(tick, Dt, t)); }
            Assert.That(brain.State, Is.EqualTo(SentinelState.Patrol), "0,3 s no bastan con detección ×2.");
            for (ulong tick = 16; tick <= 30; ++tick) { t += Dt; brain.Step(camouflaged, Vector3.zero, new SimulationStep(tick, Dt, t)); }
            Assert.That(brain.State, Is.EqualTo(SentinelState.Chase), "0,6 s sí.");
            var plain = new SentinelBrain(data, new[] { Vector3.zero, Vector3.forward * 5 });
            var open = new SentinelPerception(0, Vector3.forward * 5, false);
            t = 0;
            for (ulong tick = 1; tick <= 15; ++tick) { t += Dt; plain.Step(open, Vector3.zero, new SimulationStep(tick, Dt, t)); }
            Assert.That(plain.State, Is.EqualTo(SentinelState.Chase));
        }
    }
}
