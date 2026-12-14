using System;
using BlackoutProtocol.Core;
using UnityEngine;

namespace BlackoutProtocol.Mission
{
    public enum TrainingObjective : byte { Manifest, Beacon }

    public sealed class SandboxObjectives : MonoBehaviour
    {
        public const byte RequiredCampaignAssignmentMask = 0x1f;
        private const byte AlphaBreach = 1 << 0;
        private const byte BravoTakedown = 1 << 1;
        private const byte BravoManifest = 1 << 2;
        private const byte CharlieCameraNetwork = 1 << 3;
        private const byte CharlieBeacon = 1 << 4;
        private int completed;
        private byte campaignAssignments;
        private bool requireCampaignAssignments;
        public event Action Changed;
        public bool IsComplete => completed == 3;
        public bool RequiresCampaignAssignments => requireCampaignAssignments;
        public byte CampaignAssignmentMask => campaignAssignments;
        public bool CampaignAssignmentsComplete => !requireCampaignAssignments
            || campaignAssignments == RequiredCampaignAssignmentMask;
        public bool AlphaBreachComplete => (campaignAssignments & AlphaBreach) != 0;
        public bool BravoTakedownComplete => (campaignAssignments & BravoTakedown) != 0;
        public bool BravoManifestComplete => (campaignAssignments & BravoManifest) != 0;
        public bool CharlieCameraNetworkComplete => (campaignAssignments & CharlieCameraNetwork) != 0;
        public bool CharlieBeaconComplete => (campaignAssignments & CharlieBeacon) != 0;
        public int AlphaAssignmentCount => (campaignAssignments & AlphaBreach) != 0 ? 1 : 0;
        public int BravoAssignmentCount => ((campaignAssignments & BravoTakedown) != 0 ? 1 : 0)
            + ((campaignAssignments & BravoManifest) != 0 ? 1 : 0);
        public int CharlieAssignmentCount => ((campaignAssignments & CharlieCameraNetwork) != 0 ? 1 : 0)
            + ((campaignAssignments & CharlieBeacon) != 0 ? 1 : 0);
        public bool HasCompleted(TrainingObjective objective) => (completed & (1 << (int)objective)) != 0;

        public void ConfigureCampaignAssignments(bool required)
        {
            if (requireCampaignAssignments == required) return;
            requireCampaignAssignments = required;
            campaignAssignments = 0;
            Changed?.Invoke();
        }

        public bool CanCompletePrimary(int operatorId, TrainingObjective objective)
        {
            if (!requireCampaignAssignments) return true;
            return objective == TrainingObjective.Manifest ? operatorId == 1
                : objective == TrainingObjective.Beacon && operatorId == 2;
        }

        public bool CanCompleteCameraNetwork(int operatorId) => !requireCampaignAssignments || operatorId == 2;
        public bool CanBreachCampaignAccess(int operatorId) => !requireCampaignAssignments || operatorId == 0;

        public bool HasCompletedAssignments(int operatorId)
        {
            if (!requireCampaignAssignments) return true;
            return operatorId switch
            {
                0 => (campaignAssignments & AlphaBreach) != 0,
                1 => (campaignAssignments & (BravoTakedown | BravoManifest)) == (BravoTakedown | BravoManifest),
                2 => (campaignAssignments & (CharlieCameraNetwork | CharlieBeacon)) == (CharlieCameraNetwork | CharlieBeacon),
                _ => false
            };
        }

        public void RecordCampaignAction(OperatorMissionActionEvent value)
        {
            if (!requireCampaignAssignments) return;
            byte flag = value.Action switch
            {
                OperatorMissionActionKind.CampaignAccessBreached when value.OperatorId == 0 => AlphaBreach,
                OperatorMissionActionKind.SilentTakedown when value.OperatorId == 1 => BravoTakedown,
                OperatorMissionActionKind.ManifestRecovered when value.OperatorId == 1 => BravoManifest,
                OperatorMissionActionKind.CameraNetworkDisabled when value.OperatorId == 2 => CharlieCameraNetwork,
                OperatorMissionActionKind.BeaconActivated when value.OperatorId == 2 => CharlieBeacon,
                _ => 0
            };
            if (flag == 0 || (campaignAssignments & flag) != 0) return;
            campaignAssignments |= flag;
            Changed?.Invoke();
        }

        public void Complete(TrainingObjective objective)
        {
            if ((uint)objective > (uint)TrainingObjective.Beacon || HasCompleted(objective)) return;
            completed |= 1 << (int)objective;
            Changed?.Invoke();
        }
    }
}
