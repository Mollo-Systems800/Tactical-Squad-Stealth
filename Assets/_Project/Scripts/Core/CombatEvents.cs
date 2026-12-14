using UnityEngine;

namespace BlackoutProtocol.Core
{
    public enum AlertLevel : byte { Infiltration, Suspicion, Search, Combat }
    public enum AlertCause : byte { Noise, Investigation, Evidence, Gunfire, CameraContact, VisualContact, Alarm, Decay }

    public readonly struct AlertStimulus
    {
        public readonly AlertCause Cause;
        public readonly Vector3 Position;
        public AlertStimulus(AlertCause cause, Vector3 position) { Cause = cause; Position = position; }
    }

    public readonly struct AlertChangedEvent
    {
        public readonly AlertLevel Previous, Current;
        public readonly AlertCause Cause;
        public readonly Vector3 Position;
        public readonly bool Locked;
        public AlertChangedEvent(AlertLevel previous, AlertLevel current, AlertCause cause, Vector3 position, bool locked)
        { Previous = previous; Current = current; Cause = cause; Position = position; Locked = locked; }
    }

    public readonly struct GuardContactEvent
    {
        public readonly GameObject Guard, Target;
        public readonly Vector3 Position;
        public readonly bool FirstContact;
        public GuardContactEvent(GameObject guard, GameObject target, Vector3 position, bool firstContact)
        { Guard = guard; Target = target; Position = position; FirstContact = firstContact; }
    }

    public readonly struct GuardCalloutEvent
    {
        public const float HearingRadius = 25f;
        public const float ConvergenceRadius = 30f;
        public readonly GameObject Guard, Target;
        public readonly Vector3 Origin, Position;
        public GuardCalloutEvent(GameObject guard, GameObject target, Vector3 origin, Vector3 position)
        { Guard = guard; Target = target; Origin = origin; Position = position; }
    }

    public readonly struct DoorBreachEvent
    {
        public readonly Vector3 Position, Direction;
        public readonly float Radius, StunSeconds;

        public DoorBreachEvent(Vector3 position, Vector3 direction, float radius, float stunSeconds)
        { Position = position; Direction = direction; Radius = radius; StunSeconds = stunSeconds; }
    }

    public readonly struct DamageEvent
    {
        public readonly GameObject Target, Source;
        public readonly float Applied, Remaining;
        public DamageEvent(GameObject target, GameObject source, float applied, float remaining)
        { Target = target; Source = source; Applied = applied; Remaining = remaining; }
    }

    public readonly struct SquadDefeatedEvent
    {
        public readonly GameObject Squad;
        public SquadDefeatedEvent(GameObject squad) => Squad = squad;
    }
}
