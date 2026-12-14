using UnityEngine;

namespace BlackoutProtocol.Squad
{
    public sealed class DestinationFeedback : MonoBehaviour
    {
        [SerializeField] private LineRenderer ring;
        [SerializeField] private LineRenderer route;
        [SerializeField] private LineRenderer holdArc;
        private bool hasDestination, selected, holding;

        public int RoutePointCount => hasDestination ? route.positionCount : 0;

        public void Show(Vector3 destination, Vector3[] corners, int count)
        {
            transform.position = destination + Vector3.up*0.04f;
            route.positionCount = count;
            for (int i = 0; i < count; i++) route.SetPosition(i, corners[i]+Vector3.up*0.04f);
            hasDestination = true;
            Refresh();
        }

        public void Clear() { hasDestination = false; Refresh(); }
        public void SetSelected(bool value) { selected = value; Refresh(); }
        public void ShowHold(Vector3 position, Vector3 forward, float angle, float radius)
        {
            holding = true;
            if (holdArc == null) return;
            const int segments = 16;
            position += Vector3.up * 0.05f;
            holdArc.positionCount = segments + 3;
            holdArc.SetPosition(0, position);
            for (int i = 0; i <= segments; i++)
                holdArc.SetPosition(i + 1, position + Quaternion.AngleAxis(Mathf.Lerp(-angle, angle, i / (float)segments), Vector3.up) * forward * radius);
            holdArc.SetPosition(segments + 2, position);
            Refresh();
        }

        public void ClearHold() { holding = false; Refresh(); }

        private void Refresh()
        {
            ring.enabled = hasDestination && selected;
            route.enabled = hasDestination && selected && route.positionCount > 1;
            if (holdArc != null) holdArc.enabled = holding && selected;
        }
    }
}
