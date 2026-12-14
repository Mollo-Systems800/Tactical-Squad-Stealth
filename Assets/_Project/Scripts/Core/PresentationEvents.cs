using UnityEngine;

namespace BlackoutProtocol.Core
{
    public enum StepSoundSurface : byte { Concrete, Grass, Metal }

    public readonly struct StepSoundEvent
    {
        public readonly Vector3 Position;
        public readonly StepSoundSurface Surface;
        public readonly OperatorStance Stance;

        public StepSoundEvent(Vector3 position, StepSoundSurface surface, OperatorStance stance)
        {
            Position = position;
            Surface = surface;
            Stance = stance;
        }
    }

    public readonly struct ShotFeedbackEvent
    {
        public readonly GameObject Shooter, Damaged;
        public readonly Vector3 Origin, Direction, Point, Normal;
        public readonly bool Contact, SolidSurface;
        public readonly float NoiseRadius;

        public ShotFeedbackEvent(GameObject shooter, GameObject damaged, Vector3 origin, Vector3 direction,
            Vector3 point, Vector3 normal, bool contact, bool solidSurface, float noiseRadius)
        {
            Shooter = shooter;
            Damaged = damaged;
            Origin = origin;
            Direction = direction;
            Point = point;
            Normal = normal;
            Contact = contact;
            SolidSurface = solidSurface;
            NoiseRadius = noiseRadius;
        }
    }
}
