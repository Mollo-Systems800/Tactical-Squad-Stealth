using System.Collections.Generic;
using UnityEngine;

namespace BlackoutProtocol.AI
{
    public static class BodyRegistry
    {
        private static readonly List<GuardController> Bodies = new List<GuardController>(12);
        public static int Count => Bodies.Count;
        public static GuardController GetBody(int index) => Bodies[index];
        internal static void Register(GuardController guard)
        {
            if (!Bodies.Contains(guard)) Bodies.Add(guard);
        }
        internal static void Unregister(GuardController guard) => Bodies.Remove(guard);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Bodies.Clear();
    }
}
