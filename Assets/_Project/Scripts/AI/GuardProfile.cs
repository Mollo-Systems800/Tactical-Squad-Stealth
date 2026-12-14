using UnityEngine;

namespace BlackoutProtocol.AI
{
    [CreateAssetMenu(menuName = "Blackout Protocol/Guard Profile")]
    public sealed class GuardProfile : ScriptableObject
    {
        [field: SerializeField, Min(0.1f)] public float PatrolSpeed { get; private set; } = 1.5f;
        [field: SerializeField, Min(0.1f)] public float SuspicionSpeed { get; private set; } = 2f;
        [field: SerializeField, Min(0.1f)] public float SearchSpeed { get; private set; } = 2.5f;
        [field: SerializeField, Min(0.1f)] public float CombatSpeed { get; private set; } = 4f;

        [field: SerializeField, Range(1f, 2f)] public float TurnDuration { get; private set; } = 1.5f;
        [field: SerializeField, Min(2f)] public float InvestigationDuration { get; private set; } = 8f;
        [field: SerializeField, Min(0f)] public float SecondStimulusWindow { get; private set; } = 10f;
        [field: SerializeField, Min(0f)] public float CautiousDuration { get; private set; } = 30f;
        [field: SerializeField, Min(1f)] public float CautiousVision { get; private set; } = 1.1f;
        [field: SerializeField, Min(1f)] public float SearchVision { get; private set; } = 1.15f;
        [field: SerializeField, Min(1f)] public float CombatVision { get; private set; } = 1.15f;
        [field: SerializeField, Min(1f)] public float SearchHearing { get; private set; } = 1.2f;
        [field: SerializeField, Range(3, 5)] public int SearchPointCount { get; private set; } = 4;
        [field: SerializeField, Min(1f)] public float SearchRadius { get; private set; } = 8f;
        [field: SerializeField, Min(0.1f)] public float SearchScanDuration { get; private set; } = 3f;
        [field: SerializeField, Min(0.1f)] public float SearchTimeout { get; private set; } = 25f;
        [field: SerializeField, Min(0.1f)] public float ContactLossDuration { get; private set; } = 8f;
        [field: SerializeField, Min(0.1f)] public float CombatStandOff { get; private set; } = 6f;
    }
}
