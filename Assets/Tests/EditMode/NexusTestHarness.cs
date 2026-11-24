using Fracture.Contracts;
using Fracture.Missions;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    internal sealed class NexusTestHarness
    {
        internal const float Delta = .25f;
        internal readonly NexusSettings Data = NexusSettings.Initial;
        internal readonly NexusRules Rules;
        internal ulong Tick;
        internal NexusSnapshot State => Rules.Snapshot;
        internal NexusTestHarness()
        { Rules = new NexusRules(Data, Delta, 1); Rules.Step(0, new NexusSafety(access: true), null, null); }
        internal NexusGrateSample Grate(int index, ulong id = 1, ulong generation = 1, float mass = 25,
            float gap = .1f, float speed = .5f, Vector3? center = null, bool supported = true,
            ulong? epoch = null, ulong? producerTick = null, NexusPhase phase = NexusPhase.F1)
            => new NexusGrateSample(new NexusPiece(id, generation), epoch ?? State.Epoch, producerTick ?? Tick,
                phase, index, mass, gap, speed, center ?? new Vector3(1, 2.5f, 1), supported);
        internal NexusImpactSample Impact(ulong encounter = 1, ulong id = 1, ulong generation = 1, float mass = 25,
            float height = 2.3f, float speed = 3, bool band = true, ulong? epoch = null,
            ulong? producerTick = null, NexusPhase phase = NexusPhase.F2)
            => new NexusImpactSample(new NexusPiece(id, generation), epoch ?? State.Epoch, producerTick ?? Tick,
                phase, encounter, mass, height, speed, band);
        internal void Step(NexusGrateSample[] grates = null, NexusImpactSample[] impacts = null, NexusSafety? safety = null,
            bool restarting = false)
        { ++Tick; Rules.Step(Tick, safety ?? new NexusSafety(access: true), grates, impacts, restarting: restarting); }
        internal void To(ulong tick, NexusSafety? safety = null)
        { while (Tick < tick) Step(safety: safety); }
        internal void SealBoth()
        { for (int i = 0; i <= 4; ++i) Step(new[] { Grate(0), Grate(1, id: 2) }); }
        internal void F2(NexusSafety? safety = null)
        { SealBoth(); To(State.PhaseUntil, safety); }
    }
}
