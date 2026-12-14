using System;
using BlackoutProtocol.Core;
using UnityEngine;

namespace BlackoutProtocol.Stealth
{
    public static class NoiseSystem
    {
        internal static event Action<NoiseEvent> Broadcast;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Broadcast = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Connect()
        {
            EventBus.NoiseEmitted -= Route;
            EventBus.NoiseEmitted += Route;
        }

        private static void Route(NoiseEvent noise)
        {
            if (Time.timeScale <= 0f || !(noise.Radius > 0f)) return;
            Vector3 point = noise.Position;
            if (!Finite(point.x) || !Finite(point.y) || !Finite(point.z)) return;
            // The emitter has already applied surface and operator modifiers to Radius.
            Broadcast?.Invoke(noise);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
