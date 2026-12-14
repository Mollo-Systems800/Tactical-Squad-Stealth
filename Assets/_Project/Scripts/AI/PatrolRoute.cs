using System;
using UnityEngine;

namespace BlackoutProtocol.AI
{
    [Serializable]
    public struct PatrolWaypoint
    {
        [SerializeField] private Transform marker;
        [SerializeField, Range(2f, 6f)] private float waitSeconds;
        [SerializeField, Range(0f, 90f)] private float sweepHalfAngle;

        public Transform Marker => marker;
        public float WaitSeconds => Mathf.Clamp(waitSeconds, 2f, 6f);
        public float SweepHalfAngle => sweepHalfAngle;
    }

    [DisallowMultipleComponent]
    public sealed class PatrolRoute : MonoBehaviour
    {
        [SerializeField] private PatrolWaypoint[] waypoints;

        public int Count => waypoints?.Length ?? 0;
        public PatrolWaypoint GetWaypoint(int index) => waypoints[index];

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.56f, 0.16f);
            for (int i = 0; i < Count; i++)
            {
                Transform marker = waypoints[i].Marker;
                if (marker == null) continue;
                Vector3 position = marker.position + Vector3.up * 0.1f;
                Gizmos.DrawWireSphere(position, 0.21f);
                Gizmos.DrawRay(position, marker.forward * 0.7f);
                Transform next = waypoints[(i + 1) % Count].Marker;
                if (next != null && next != marker) Gizmos.DrawLine(position, next.position + Vector3.up * 0.1f);
            }
        }
    }
}
