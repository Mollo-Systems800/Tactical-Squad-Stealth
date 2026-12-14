using System;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using UnityEngine;
using Unity.Profiling;

namespace BlackoutProtocol.Mission
{
    [Flags]
    public enum MissionSecondary : byte { None = 0, Alarm = 1, Ghost = 2, Keycard = 4, FullSquad = 8 }
    public enum MissionRank : byte { S, A, B, C, F }

    public readonly struct MissionResult
    {
        public readonly MissionRank Rank;
        public readonly MissionSecondary Secondaries;
        public readonly AlertLevel PeakAlert;
        public readonly int Primaries, Extracted;
        public readonly byte CampaignAssignmentMask;
        public readonly float Elapsed;

        public MissionResult(int primaries, MissionSecondary secondaries, AlertLevel peakAlert, int extracted,
            float elapsed, byte campaignAssignmentMask = 0)
        {
            Primaries = primaries;
            Secondaries = secondaries;
            PeakAlert = peakAlert;
            Extracted = extracted;
            Elapsed = elapsed;
            CampaignAssignmentMask = campaignAssignmentMask;
            var flags = (int)secondaries;
            bool multipleSecondaries = (flags & (flags - 1)) != 0;
            if (extracted == 0 || primaries == 0) Rank = MissionRank.F;
            else if (primaries == 1) Rank = MissionRank.C;
            else if (multipleSecondaries && peakAlert <= AlertLevel.Suspicion && extracted == 3) Rank = MissionRank.S;
            else if (peakAlert <= AlertLevel.Search && extracted >= 2) Rank = MissionRank.A;
            else Rank = MissionRank.B;
        }
    }

    [DisallowMultipleComponent]
    public sealed class MissionManager : MonoBehaviour
    {
        private static readonly ProfilerMarker UpdateMarker = new ProfilerMarker("Blackout.Mission.Update");
        [SerializeField] private SquadManager squad;
        [SerializeField] private SandboxObjectives objectives;
        [SerializeField] private ExtractionZone extraction;
        [SerializeField] private SceneSet campaignMission;
        private AlarmDevice alarm;
        private bool recoveredKeycard;

        public event Action<MissionResult> Finished;
        public event Action ProgressChanged;
        public AlertLevel PeakAlert { get; private set; }
        public float Elapsed { get; private set; }
        public bool IsFinished { get; private set; }
        public MissionResult Result { get; private set; }
        public ExtractionZone Extraction => extraction;
        public SceneSet CampaignMission => campaignMission;
        public bool RequiresCampaignAssignments => campaignMission != null;
        public bool CampaignAssignmentsComplete => objectives.CampaignAssignmentsComplete;
        public byte CampaignAssignmentMask => objectives.CampaignAssignmentMask;
        public int AlphaAssignmentCount => objectives.AlphaAssignmentCount;
        public int BravoAssignmentCount => objectives.BravoAssignmentCount;
        public int CharlieAssignmentCount => objectives.CharlieAssignmentCount;
        public bool AlphaBreachComplete => objectives.AlphaBreachComplete;
        public bool BravoTakedownComplete => objectives.BravoTakedownComplete;
        public bool BravoManifestComplete => objectives.BravoManifestComplete;
        public bool CharlieCameraNetworkComplete => objectives.CharlieCameraNetworkComplete;
        public bool CharlieBeaconComplete => objectives.CharlieBeaconComplete;
        public bool IsExtractionUnlocked => objectives.IsComplete && CampaignAssignmentsComplete;

        public void BindSecurity(AlarmDevice device) => alarm = device;

        private void OnEnable()
        {
            EventBus.AlertChanged += OnAlert;
            EventBus.SquadDefeated += OnDefeat;
            EventBus.OperatorMissionActionCompleted += OnOperatorMissionAction;
            objectives.Changed += OnObjectivesChanged;
            objectives.ConfigureCampaignAssignments(RequiresCampaignAssignments);
            OnObjectivesChanged();
        }

        private void OnDisable()
        {
            EventBus.AlertChanged -= OnAlert;
            EventBus.SquadDefeated -= OnDefeat;
            EventBus.OperatorMissionActionCompleted -= OnOperatorMissionAction;
            objectives.Changed -= OnObjectivesChanged;
            objectives.ConfigureCampaignAssignments(false);
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            if (IsFinished || delta <= 0f || Time.timeScale <= 0f) return;
            using var timing = UpdateMarker.Auto();
            Elapsed += delta;
            int survivors = 0, inside = 0;
            bool requiredOperatorUnavailable = false;
            for (int i = 0; i < squad.Count; i++)
            {
                Operator op = squad[i];
                if (op == null)
                {
                    if (RequiresCampaignAssignments && !objectives.HasCompletedAssignments(i)) requiredOperatorUnavailable = true;
                    continue;
                }
                recoveredKeycard |= op.HasAccessCard;
                if (op.Vitality == null || !op.Vitality.IsAlive)
                {
                    if (RequiresCampaignAssignments && !objectives.HasCompletedAssignments(op.Profile.Id))
                        requiredOperatorUnavailable = true;
                    continue;
                }
                survivors++;
                if (extraction.Contains(op.transform.position)) inside++;
            }

            if (requiredOperatorUnavailable) { Finish(0); return; }
            if (survivors == 0) { Finish(0); return; }
            if (extraction.Advance(survivors, inside, delta)) Finish(survivors);
        }

        public void Abort() => Finish(0);

        private void OnObjectivesChanged()
        {
            extraction.SetUnlocked(IsExtractionUnlocked);
            ProgressChanged?.Invoke();
        }

        private void OnOperatorMissionAction(OperatorMissionActionEvent value)
            => objectives.RecordCampaignAction(value);

        private void OnAlert(AlertChangedEvent value)
        {
            if (!IsFinished && value.Current > PeakAlert) PeakAlert = value.Current;
        }

        private void OnDefeat(SquadDefeatedEvent value)
        {
            if (value.Squad == squad.gameObject) Finish(0);
        }

        private void Finish(int extracted)
        {
            if (IsFinished) return;
            IsFinished = true;
            int primaries = (objectives.HasCompleted(TrainingObjective.Manifest) ? 1 : 0)
                + (objectives.HasCompleted(TrainingObjective.Beacon) ? 1 : 0);
            MissionSecondary secondaries = MissionSecondary.None;
            if (alarm != null && alarm.IsDisabled) secondaries |= MissionSecondary.Alarm;
            for (int i = 0; !recoveredKeycard && i < squad.Count; i++)
                recoveredKeycard = squad[i] != null && squad[i].HasAccessCard;
            if (recoveredKeycard) secondaries |= MissionSecondary.Keycard;
            if (extracted > 0 && PeakAlert <= AlertLevel.Suspicion) secondaries |= MissionSecondary.Ghost;
            if (extracted == squad.Count) secondaries |= MissionSecondary.FullSquad;
            Result = new MissionResult(primaries, secondaries, PeakAlert, extracted, Elapsed, CampaignAssignmentMask);
            if (primaries == 2 && CampaignAssignmentsComplete && extracted > 0 && campaignMission != null)
                CampaignSession.Complete(campaignMission);
            squad.Pause.Freeze();
            Finished?.Invoke(Result);
        }
    }
}
