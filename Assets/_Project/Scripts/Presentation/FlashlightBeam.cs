using UnityEngine;

namespace BlackoutProtocol.Presentation
{
    [RequireComponent(typeof(Light), typeof(LineRenderer))]
    public sealed class FlashlightBeam : MonoBehaviour
    {
        [SerializeField] private LayerMask blockers = (1 << 8) | (1 << 10);
        private Light lamp;
        private LineRenderer beam;
        private Transform pose;
        private double nextSample;
        private bool visible;

        private void Awake()
        {
            lamp = GetComponent<Light>();
            beam = GetComponent<LineRenderer>();
            pose = transform;
            beam.enabled = false;
        }

        private void OnDisable()
        {
            if (beam != null) beam.enabled = false;
            visible = false;
        }

        private void LateUpdate()
        {
            bool active = lamp.enabled && lamp.intensity > 0f;
            if (visible != active)
            {
                visible = active;
                beam.enabled = active;
                nextSample = 0d;
            }
            double now = Time.timeAsDouble;
            if (!visible || now < nextSample) return;
            nextSample = now + 0.066;
            float length = Mathf.Min(9f, lamp.range);
            if (Physics.Raycast(pose.position, pose.forward, out RaycastHit hit, length, blockers, QueryTriggerInteraction.Ignore))
                length = hit.distance;
            beam.SetPosition(1, Vector3.forward * length);
        }
    }
}
