using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using UnityEngine;

namespace BlackoutProtocol.Interaction
{
    public sealed class SecurityTerminal : InteractionTarget
    {
        [SerializeField] private SecurityCamera[] network;
        [SerializeField] private AlarmDevice alarm;
        [SerializeField] private bool campaignTechTerminal;
        private SandboxObjectives objectives;
        private Operator user;
        public bool IsCameraNetworkTerminal => alarm == null && network != null && network.Length > 0;
        public bool IsCameraNetworkDisabled
        {
            get
            {
                if (!IsCameraNetworkTerminal) return false;
                for (int i = 0; i < network.Length; i++)
                    if (network[i] != null && !network[i].IsShutdown) return false;
                return true;
            }
        }

        public void BindObjectives(SandboxObjectives value) => objectives = value;

        public override bool CanInteract(Operator op)
        {
            if (!isActiveAndEnabled || op == null || !op.CanReceiveOrders) return false;
            if (alarm != null) return alarm.CanDisable;
            if (network == null) return false;
            if (campaignTechTerminal && (objectives == null
                || (objectives.RequiresCampaignAssignments && !objectives.CanCompleteCameraNetwork(op.Profile.Id)))) return false;
            foreach (SecurityCamera camera in network)
                if (camera != null && !camera.IsShutdown) return true;
            return false;
        }

        public override float GetDuration(Operator op) => alarm != null ? 6f
            : op.Profile.Role == OperatorRole.Tech ? 4f : 8f;

        public override void Begin(Operator op)
        {
            if (user == null && CanInteract(op)) user = op;
        }

        public override void Complete(Operator op)
        {
            if (user != op || !CanInteract(op)) return;
            Operator actor = user;
            user = null;
            if (alarm != null) { alarm.DisableAlarm(); return; }
            foreach (SecurityCamera camera in network)
                if (camera != null) camera.Shutdown();
            EventBus.Publish(new OperatorMissionActionEvent(actor.Profile.Id, OperatorMissionActionKind.CameraNetworkDisabled));
        }

        public override void Cancel(Operator op) { if (user == op) user = null; }

        protected override void OnDisable()
        {
            base.OnDisable();
            user = null;
        }
    }
}
