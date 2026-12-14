using BlackoutProtocol.AI;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using UnityEngine;

namespace BlackoutProtocol.Interaction
{
    [DisallowMultipleComponent, RequireComponent(typeof(GuardController))]
    public sealed class TakedownTarget : InteractionTarget
    {
        public const float Reach = 1.5f;
        private const float RearDot = -0.5f;
        [SerializeField] private LayerMask obstructionMask = (1 << 8) | (1 << 10);
        private GuardController guard;
        private Transform pose;
        private Operator user;
        public bool IsAvailable => isActiveAndEnabled && guard != null && guard.isActiveAndEnabled
            && !guard.IsNeutralized && guard.State != GuardState.Combat;

        public override bool FollowsTarget => true;
        public override InteractionMode ResolveMode(InteractionMode requested) => requested == InteractionMode.NonLethal
            ? requested : InteractionMode.Lethal;
        public override bool CanInteract(Operator op, InteractionMode mode)
            => (mode == InteractionMode.NonLethal || mode == InteractionMode.Lethal) && CanInteract(op);

        private void Awake()
        {
            guard = GetComponent<GuardController>();
            pose = transform;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            user = null;
        }

        public override bool CanInteract(Operator op)
            => isActiveAndEnabled && op != null && op.CanReceiveOrders && guard.isActiveAndEnabled
                && !guard.IsNeutralized && guard.State != GuardState.Combat;

        public override bool CanPlanFrom(Vector3 origin) => IsBehind(origin);

        public override bool TryGetApproach(Vector3 origin, out Vector3 point)
        {
            point = pose.position - pose.forward * 0.95f;
            return true;
        }

        public override bool IsInReach(Operator op, Vector3 point)
        {
            Vector3 origin = op.transform.position;
            Vector3 offset = pose.position - origin;
            float distance = offset.magnitude;
            if (distance > Reach + 0.0001f || !IsBehind(origin)) return false;
            return !Physics.Raycast(origin + Vector3.up * 0.9f, offset / distance, distance, obstructionMask,
                QueryTriggerInteraction.Ignore);
        }

        public override float GetDuration(Operator op) => op.Profile.Role == OperatorRole.Infiltrator ? 0.8f : 1.2f;

        public override void Begin(Operator op)
        {
            if (user == null && CanInteract(op) && IsInReach(op, default)) user = op;
        }

        public override void Cancel(Operator op)
        {
            if (user == op) user = null;
        }

        public override void Complete(Operator op) => Complete(op, InteractionMode.Lethal);

        public override void Complete(Operator op, InteractionMode mode)
        {
            if (user != op || !CanInteract(op) || !IsInReach(op, default)) return;
            user = null;
            Vector3 position = pose.position;
            bool applied = mode == InteractionMode.NonLethal ? guard.Neutralize(unconscious: true)
                : guard.NeutralizeWithDamage(op.gameObject);
            if (!applied) return;
            EventBus.Publish(new OperatorMissionActionEvent(op.Profile.Id, OperatorMissionActionKind.SilentTakedown));
            EventBus.Publish(new NoiseEvent(position, 3f, NoiseType.Takedown, op.gameObject));
            EventBus.Publish(new NoiseEvent(position, 6f, NoiseType.Body, op.gameObject));
        }

        private bool IsBehind(Vector3 origin)
        {
            Vector3 offset = origin - pose.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= 0.000001f) return false;
            return Vector3.Dot(pose.forward, offset.normalized) <= RearDot + 0.0001f;
        }
    }
}
