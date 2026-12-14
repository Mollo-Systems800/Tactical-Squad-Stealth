using UnityEngine;

namespace BlackoutProtocol.Core
{
    public enum GuardState : byte { Patrol, Suspicion, Search, Combat }

    public enum GuardTransitionCause : byte
    {
        Noise, VisualSuspicion, Evidence, RepeatedStimulus, InvestigationComplete,
        SearchExpired, ConfirmedContact, ContactLost, TargetUnavailable, AlliedContact, Breached
    }

    public interface IGuardStateSource
    {
        GuardState State { get; }
        bool IsNeutralized { get; }
    }

    public readonly struct GuardStateChangedEvent
    {
        public readonly GameObject Guard;
        public readonly GuardState Previous, Current;
        public readonly GuardTransitionCause Cause;
        public readonly Vector3 Position;

        public GuardStateChangedEvent(GameObject guard, GuardState previous, GuardState current,
            GuardTransitionCause cause, Vector3 position)
        { Guard = guard; Previous = previous; Current = current; Cause = cause; Position = position; }
    }

    public readonly struct GuardHeardNoiseEvent
    {
        public readonly GameObject Guard;
        public readonly NoiseEvent Noise;
        public readonly float EffectiveDistance, EffectiveRadius;
        public readonly int Walls;

        public GuardHeardNoiseEvent(GameObject guard, in NoiseEvent noise, float distance, float radius, int walls)
        { Guard = guard; Noise = noise; EffectiveDistance = distance; EffectiveRadius = radius; Walls = walls; }
    }

    public readonly struct GuardNeutralizedEvent
    {
        public readonly GameObject Guard;
        public readonly Vector3 Position;

        public GuardNeutralizedEvent(GameObject guard, Vector3 position) { Guard = guard; Position = position; }
    }
}
