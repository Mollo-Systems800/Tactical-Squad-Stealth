using BlackoutProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BlackoutProtocol.Squad
{
    public static class NavigationQuery
    {
        public const float SampleRadius = 2f;
        public const int MaxCorners = 128;

        public static bool TryBuild(NavMeshAgent agent, Vector3 requested, NavMeshPath path, Vector3[] corners,
            out Vector3 destination, out int count, out MoveFailure failure,
            Vector3? plannedOrigin = null, NavMeshQueryFilter plannedFilter = default)
        {
            destination = default; count = 0;
            failure = MoveFailure.InvalidPoint;
            if (!Finite(requested.x) || !Finite(requested.y) || !Finite(requested.z)) return false;
            if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
            { failure = MoveFailure.OffNavMesh; return false; }
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(requested, out NavMeshHit hit, SampleRadius, filter)) return false;
            destination = hit.position;
            bool built = plannedOrigin.HasValue
                ? NavMesh.CalculatePath(plannedOrigin.Value, destination, plannedFilter, path)
                : agent.CalculatePath(destination, path);
            return TryReadPath(built, path, corners, out count, out failure);
        }

        internal static bool TryRebuild(NavMeshAgent agent, Vector3 destination, NavMeshPath path, Vector3[] corners,
            out int count, out MoveFailure failure)
            => TryReadPath(agent.CalculatePath(destination, path), path, corners, out count, out failure);

        private static bool TryReadPath(bool built, NavMeshPath path, Vector3[] corners, out int count, out MoveFailure failure)
        {
            count = 0;
            if (!built || path.status != NavMeshPathStatus.PathComplete)
            { failure = MoveFailure.Unreachable; return false; }
            count = path.GetCornersNonAlloc(corners);
            if (count >= corners.Length) { failure = MoveFailure.PathTooComplex; return false; }
            failure = MoveFailure.None;
            return true;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
