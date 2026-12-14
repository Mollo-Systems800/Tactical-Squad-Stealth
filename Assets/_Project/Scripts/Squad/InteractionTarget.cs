using BlackoutProtocol.Core;
using UnityEngine;

namespace BlackoutProtocol.Squad
{
    public enum InteractionMode : byte { Default, Quiet, Fast, Breach, Lockpick, Keycard, NonLethal, Lethal }

    [DisallowMultipleComponent]
    public abstract class InteractionTarget : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform approachPoint;
        private object reservation;

        public bool HasApproachPoint => approachPoint != null;
        public Vector3 ApproachPosition => approachPoint.position;
        public virtual bool FollowsTarget => false;
        public virtual InteractionMode ResolveMode(InteractionMode requested) => InteractionMode.Default;
        public virtual InteractionFailure GetUnavailableFailure(Operator op, InteractionMode mode)
            => InteractionFailure.Unavailable;

        protected virtual void OnDisable() => reservation = null;
        internal bool OwnsReservation(object command) => ReferenceEquals(reservation, command);

        protected internal bool TryReserve(object command)
        {
            if (!isActiveAndEnabled || reservation != null) return false;
            reservation = command;
            return true;
        }

        protected internal void Release(object command)
        {
            if (ReferenceEquals(reservation, command)) reservation = null;
        }

        public virtual bool CanInteract(Operator op, InteractionMode mode) => mode == InteractionMode.Default && CanInteract(op);
        public virtual float GetDuration(Operator op, InteractionMode mode) => GetDuration(op);
        public virtual void Begin(Operator op, InteractionMode mode) => Begin(op);
        public virtual void Complete(Operator op, InteractionMode mode) => Complete(op);
        public virtual void Cancel(Operator op, InteractionMode mode) => Cancel(op);

        public virtual bool TryGetApproach(Vector3 origin, out Vector3 point)
        {
            point = HasApproachPoint ? ApproachPosition : default;
            return HasApproachPoint;
        }

        public virtual bool CanPlanFrom(Vector3 origin) => true;

        public virtual bool IsInReach(Operator op, Vector3 point)
            => (op.transform.position - point).sqrMagnitude <= 0.65f * 0.65f;

        public abstract bool CanInteract(Operator op);
        public abstract float GetDuration(Operator op);
        public abstract void Begin(Operator op);
        public abstract void Complete(Operator op);
        public abstract void Cancel(Operator op);
    }
}
