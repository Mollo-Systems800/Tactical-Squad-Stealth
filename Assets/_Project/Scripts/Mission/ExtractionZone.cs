using UnityEngine;

namespace BlackoutProtocol.Mission
{
    [DisallowMultipleComponent]
    public sealed class ExtractionZone : MonoBehaviour
    {
        public const float Radius = 4f;
        public const float HoldSeconds = 5f;
        [SerializeField] private LineRenderer ring;
        public bool IsUnlocked { get; private set; }
        public int Inside { get; private set; }
        public int Survivors { get; private set; }
        public float Progress { get; private set; }

        public bool Contains(Vector3 position)
        {
            Vector3 offset = position - transform.position;
            return Mathf.Abs(offset.y) <= 1.5f && offset.x * offset.x + offset.z * offset.z <= Radius * Radius;
        }

        internal void SetUnlocked(bool value)
        {
            IsUnlocked = value;
            ring.enabled = value;
            if (!value) Progress = 0f;
        }

        internal bool Advance(int survivors, int inside, float delta)
        {
            Survivors = survivors;
            Inside = IsUnlocked ? inside : 0;
            if (!IsUnlocked || survivors == 0 || inside != survivors)
            {
                Progress = 0f;
                return false;
            }
            Progress = Mathf.Min(HoldSeconds, Progress + delta);
            return Progress >= HoldSeconds;
        }
    }
}
