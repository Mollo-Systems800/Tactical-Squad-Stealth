using UnityEngine;

namespace BlackoutProtocol.Stealth
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class LightZone : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float level = 0.4f;
        private BoxCollider volume;
        public float Level => level;

        private void Awake() => volume = GetComponent<BoxCollider>();
        private void OnEnable() => LightingSampler.Zones.Add(this);
        private void OnDisable() => LightingSampler.Zones.Remove(this);

        internal bool Contains(Vector3 position)
        {
            if (volume == null || !volume.enabled) return false;
            Vector3 offset = volume.transform.InverseTransformPoint(position) - volume.center;
            Vector3 halfSize = volume.size * 0.5f;
            return Mathf.Abs(offset.x) <= halfSize.x && Mathf.Abs(offset.y) <= halfSize.y && Mathf.Abs(offset.z) <= halfSize.z;
        }

        private void Reset() => GetComponent<BoxCollider>().isTrigger = true;
    }
}
