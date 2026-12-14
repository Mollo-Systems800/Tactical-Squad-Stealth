using BlackoutProtocol.Squad;
using UnityEngine;

namespace BlackoutProtocol.Interaction
{
    [DisallowMultipleComponent]
    public sealed class AccessCard : InteractionTarget
    {
        [SerializeField, Min(0f)] private float duration = 0.35f;
        private Operator user;
        public bool IsCollected { get; private set; }

        public override bool CanInteract(Operator op)
            => isActiveAndEnabled && !IsCollected && op != null && op.CanReceiveOrders && !op.HasAccessCard;

        public override float GetDuration(Operator op) => duration;
        public override void Begin(Operator op)
        {
            if (CanInteract(op)) user = op;
        }

        public override void Cancel(Operator op)
        {
            if (user == op) user = null;
        }

        public override void Complete(Operator op)
        {
            if (user != op || !CanInteract(op)) return;
            user = null;
            IsCollected = true;
            op.GrantAccessCard();
            gameObject.SetActive(false);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            user = null;
        }
    }
}
