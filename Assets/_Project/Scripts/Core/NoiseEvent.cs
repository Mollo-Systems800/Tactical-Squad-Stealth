using System;
using UnityEngine;

namespace BlackoutProtocol.Core
{
    public enum NoiseType : byte { Step, Door, Breach, Gunshot, Body, Takedown, Flashbang }

    public readonly struct NoiseEvent
    {
        public readonly Vector3 Position;
        public readonly float Radius;
        public readonly NoiseType Type;
        public readonly GameObject Source;

        public NoiseEvent(Vector3 position, float radius, NoiseType type, GameObject source)
        {
            if (float.IsNaN(radius) || float.IsInfinity(radius) || radius < 0f)
                throw new ArgumentOutOfRangeException(nameof(radius));
            Position = position;
            Radius = radius;
            Type = type;
            Source = source;
        }
    }
}
