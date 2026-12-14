using UnityEngine;

namespace BlackoutProtocol.Core
{
    public enum DifficultyLevel : byte { Normal, Hard }

    [CreateAssetMenu(menuName = "Blackout Protocol/Difficulty Profile")]
    public sealed class DifficultyProfile : ScriptableObject
    {
        [SerializeField] private DifficultyLevel level;
        [SerializeField] private string revision = "gdd-v1";
        [SerializeField, Min(0.1f)] private float vision = 1f, detection = 1f, hearing = 1f;
        [SerializeField, Min(0.01f)] private float reaction = 0.6f, alertDecay = 1f, incomingDamage = 1f;
        public DifficultyLevel Level => level;
        public string Revision => revision;
        public float Vision => vision;
        public float Detection => detection;
        public float Hearing => hearing;
        public float Reaction => reaction;
        public float AlertDecay => alertDecay;
        public float IncomingDamage => incomingDamage;
        public bool IsValid => (level == DifficultyLevel.Normal || level == DifficultyLevel.Hard)
            && !string.IsNullOrWhiteSpace(revision) && Positive(vision) && Positive(detection)
            && Positive(hearing) && Positive(reaction) && Positive(alertDecay) && Positive(incomingDamage);
        private static bool Positive(float value) => value > 0f && !float.IsInfinity(value);
    }
}
