using BlackoutProtocol.Squad;
using UnityEngine;

namespace BlackoutProtocol.Interaction
{
    [DisallowMultipleComponent]
    public sealed class TrainingConsole : InteractionTarget
    {
        [SerializeField, Min(0.1f)] private float duration = 1.5f;
        [SerializeField] private Renderer indicator;
        [SerializeField] private Material idleMaterial, inUseMaterial, activeMaterial;
        public bool IsPowered { get; private set; }
        public bool IsInUse { get; private set; }

        public override bool CanInteract(Operator op) => isActiveAndEnabled && op != null && op.CanReceiveOrders;
        public override float GetDuration(Operator op) => duration;

        public override void Begin(Operator op)
        {
            IsInUse = true;
            if (indicator != null) indicator.sharedMaterial = inUseMaterial;
        }

        public override void Complete(Operator op)
        {
            IsPowered = !IsPowered;
            RestoreIndicator();
        }

        public override void Cancel(Operator op) => RestoreIndicator();

        protected override void OnDisable()
        {
            base.OnDisable();
            RestoreIndicator();
        }

        private void RestoreIndicator()
        {
            IsInUse = false;
            if (indicator != null) indicator.sharedMaterial = IsPowered ? activeMaterial : idleMaterial;
        }
    }
}
