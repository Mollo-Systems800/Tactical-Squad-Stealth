using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using UnityEngine;

namespace BlackoutProtocol.Interaction
{
    public sealed class TrainingObjectiveTarget : InteractionTarget
    {
        [SerializeField] private SandboxObjectives objectives;
        [SerializeField] private TrainingObjective objective;
        private Operator user;
        public TrainingObjective Objective => objective;
        public bool IsComplete => objectives != null && objectives.HasCompleted(objective);
        public void BindObjectives(SandboxObjectives value) => objectives = value;

        public override bool CanInteract(Operator op)
            => isActiveAndEnabled && op != null && op.CanReceiveOrders && objectives != null
                && objectives.CanCompletePrimary(op.Profile.Id, objective) && !objectives.HasCompleted(objective);

        public override float GetDuration(Operator op) => objective == TrainingObjective.Beacon
            ? 4f : op.Profile.Role == OperatorRole.Tech ? 3f : 5f;

        public override void Begin(Operator op)
        {
            if (CanInteract(op)) user = op;
        }

        public override void Complete(Operator op)
        {
            if (user != op || !CanInteract(op)) return;
            user = null;
            objectives.Complete(objective);
            OperatorMissionActionKind action = objective == TrainingObjective.Manifest
                ? OperatorMissionActionKind.ManifestRecovered : OperatorMissionActionKind.BeaconActivated;
            EventBus.Publish(new OperatorMissionActionEvent(op.Profile.Id, action));
        }

        public override void Cancel(Operator op) { if (user == op) user = null; }
        protected override void OnDisable() { base.OnDisable(); user = null; }
    }
}
