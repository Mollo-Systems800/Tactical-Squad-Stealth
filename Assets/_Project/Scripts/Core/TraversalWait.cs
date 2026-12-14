using UnityEngine;
using UnityEngine.AI;

namespace BlackoutProtocol.Core
{
    public static class TraversalWait
    {
        private static readonly NavMeshAgent[] Agents = new NavMeshAgent[15];
        private static int count;

        public static bool Contains(NavMeshAgent agent)
        {
            for (int i = 0; i < count; i++)
                if (ReferenceEquals(Agents[i], agent)) return true;
            return false;
        }

        public static bool TryBegin(NavMeshAgent agent)
        {
            if (agent == null || count >= Agents.Length || Contains(agent)) return false;
            Agents[count++] = agent;
            return true;
        }

        public static void End(NavMeshAgent agent)
        {
            for (int i = 0; i < count; i++)
            {
                if (!ReferenceEquals(Agents[i], agent)) continue;
                Agents[i] = Agents[--count];
                Agents[count] = null;
                return;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            System.Array.Clear(Agents, 0, Agents.Length);
            count = 0;
        }
    }
}
