using UnityEngine;

namespace BlackoutProtocol.Mission
{
    public enum MissionMarkerKind : byte { Spawn, Entry, Objective, Extraction, Patrol, Camera, BlindSpot, LightPool }

    [DisallowMultipleComponent]
    public sealed class MissionLayoutMarker : MonoBehaviour
    {
        [SerializeField] private MissionMarkerKind kind;
        [SerializeField, Min(0f)] private float radius;
        public MissionMarkerKind Kind => kind;
        public float Radius => radius;

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = kind switch
            {
                MissionMarkerKind.Spawn => new Color(0.3f, 0.85f, 1f),
                MissionMarkerKind.Entry => new Color(0.9f, 0.72f, 0.2f),
                MissionMarkerKind.Extraction => new Color(0.35f, 1f, 0.65f),
                MissionMarkerKind.BlindSpot => new Color(0.7f, 0.5f, 1f),
                MissionMarkerKind.LightPool => new Color(1f, 0.66f, 0.26f),
                _ => Color.white
            };
            Vector3 point = transform.position + Vector3.up * 0.035f;
            if (kind == MissionMarkerKind.Camera)
            {
                for (int i = 0; i < 2; i++)
                {
                    Vector3 direction = Quaternion.AngleAxis(i == 0 ? -75f : 75f, Vector3.up) * transform.forward;
                    Gizmos.DrawLine(point, point + direction * 18f);
                }
            }
            if (radius <= 0f) { Gizmos.DrawWireSphere(point, 0.24f); return; }
            UnityEditor.Handles.color = Gizmos.color;
            UnityEditor.Handles.DrawWireDisc(point, Vector3.up, radius);
        }
#endif
    }
}
