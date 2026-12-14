using BlackoutProtocol.Squad;
using UnityEngine;
using UnityEngine.AI;

namespace BlackoutProtocol.Interaction
{
    [DisallowMultipleComponent]
    public sealed class FenceCut : InteractionTarget
    {
        [SerializeField] private NavMeshObstacle obstacle;
        [SerializeField] private GameObject wire;
        private Operator user;
        public bool IsCut { get; private set; }

        public override bool CanInteract(Operator op)
            => isActiveAndEnabled && !IsCut && op != null && op.CanReceiveOrders;
        public override float GetDuration(Operator op) => op.Profile.Role == OperatorRole.Infiltrator ? 3f : 5f;
        public override void Begin(Operator op) { if (CanInteract(op)) user = op; }
        public override void Cancel(Operator op) { if (user == op) user = null; }
        public override void Complete(Operator op)
        {
            if (user != op || !CanInteract(op)) return;
            user = null;
            IsCut = true;
            obstacle.enabled = false;
            wire.SetActive(false);
        }

        protected override void OnDisable() { base.OnDisable(); user = null; }
    }
}
