using BlackoutProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BlackoutProtocol.Squad.Commands
{
    internal sealed class InteractCommand : ICommand, IPathOrder
    {
        private const float SnapTolerance = 0.65f;
        private readonly Operator owner;
        private readonly MoveCommand approach;
        private InteractionTarget target;
        private InteractionMode mode;
        private Vector3 point;
        private float duration, elapsed, nextRepath;
        private int lastPercent;
        private bool began, reserved;
        public bool IsRented { get; private set; }
        public CommandStatus Status { get; private set; }
        public Vector3 Destination => approach.Destination;

        public InteractCommand(Operator owner, NavMeshAgent agent)
        {
            this.owner = owner;
            approach = new MoveCommand(owner, agent, reportMovement: false);
        }

        public bool TryPrepare(InteractionTarget requested, InteractionMode requestedMode, Vector3? origin,
            NavMeshQueryFilter filter, out InteractionFailure failure)
        {
            failure = InteractionFailure.Unavailable;
            if (IsRented || !IsUsable(requested)) return false;
            InteractionMode resolved = requested.ResolveMode(requestedMode);
            Vector3 from = origin ?? owner.Agent.nextPosition;
            if (!requested.CanInteract(owner, resolved))
            {
                failure = requested.GetUnavailableFailure(owner, resolved);
                return false;
            }
            if (!requested.CanPlanFrom(from)) return false;
            failure = InteractionFailure.Unreachable;
            if (!requested.TryGetApproach(from, out point) || !PrepareApproach(point, origin, filter)) return false;

            target = requested;
            mode = resolved;
            began = reserved = false;
            elapsed = nextRepath = 0f;
            lastPercent = 0;
            IsRented = true;
            Status = CommandStatus.Ready;
            failure = InteractionFailure.None;
            return true;
        }

        public void Begin()
        {
            if (!IsRented || Status != CommandStatus.Ready) return;
            if (!IsUsable(target)) { Fail(InteractionFailure.Unavailable); return; }
            if (!target.CanInteract(owner, mode)) { Fail(target.GetUnavailableFailure(owner, mode)); return; }
            if (!target.CanPlanFrom(owner.Agent.nextPosition)) { Fail(InteractionFailure.Unreachable); return; }
            if (!target.TryReserve(this)) { Fail(InteractionFailure.Busy); return; }
            reserved = true;
            Status = CommandStatus.Running;
            if (!target.TryGetApproach(owner.Agent.nextPosition, out Vector3 current)
                || !UpdateApproach(current, 0.01f))
            { Fail(InteractionFailure.Unreachable); return; }
            approach.Begin();
            if (approach.Status == CommandStatus.Failed) { Fail(InteractionFailure.Unreachable); return; }
            if (approach.Status == CommandStatus.Succeeded) StartInteraction();
            else Report(InteractionPhase.Approaching);
        }

        public void Tick(float deltaTime)
        {
            if (Status != CommandStatus.Running) return;
            if (!owner.CanReceiveOrders || !IsUsable(target)) { Fail(InteractionFailure.Unavailable); return; }
            if (!target.OwnsReservation(this)) { Fail(InteractionFailure.Busy); return; }
            if (!target.CanInteract(owner, mode)) { Fail(target.GetUnavailableFailure(owner, mode)); return; }
            if (!began)
            {
                if (target.FollowsTarget && Time.time >= nextRepath)
                {
                    nextRepath = Time.time + 0.25f;
                    if (!target.TryGetApproach(owner.Agent.nextPosition, out Vector3 current)
                        || !UpdateApproach(current, 0.3f))
                    { Fail(InteractionFailure.Unreachable); return; }
                    approach.Begin();
                }
                approach.Tick(deltaTime);
                if (approach.Status == CommandStatus.Failed) Fail(InteractionFailure.Unreachable);
                else if (approach.Status == CommandStatus.Succeeded) StartInteraction();
                return;
            }

            if (!target.IsInReach(owner, point)) { Fail(InteractionFailure.OutOfReach); return; }
            elapsed += deltaTime;
            if (elapsed >= duration)
            {
                target.Complete(owner, mode);
                began = false;
                Status = CommandStatus.Succeeded;
                Release();
                Report(InteractionPhase.Completed, 1f);
                return;
            }

            int percent = (int)(elapsed / duration * 100f);
            if (percent == lastPercent) return;
            lastPercent = percent;
            Report(InteractionPhase.Progress, elapsed / duration);
        }

        private bool UpdateApproach(Vector3 current, float threshold)
        {
            if ((point - current).sqrMagnitude <= threshold * threshold) return true;
            approach.Cancel(CommandCancelReason.Replaced);
            approach.Dispose();
            point = current;
            return PrepareApproach(point);
        }

        private bool PrepareApproach(Vector3 location, Vector3? origin = null, NavMeshQueryFilter filter = default)
        {
            if (!approach.TryPrepare(location, false, origin, filter, out _)) return false;
            if ((approach.Destination - location).sqrMagnitude <= SnapTolerance * SnapTolerance) return true;
            approach.Dispose();
            return false;
        }

        public int CopyPreview(Vector3[] route, int index) => approach.CopyPreview(route, index);

        public void Cancel(CommandCancelReason reason)
        {
            if (!IsRented || (Status != CommandStatus.Ready && Status != CommandStatus.Running)) return;
            bool wasRunning = Status == CommandStatus.Running;
            Status = CommandStatus.Cancelled;
            Abort(reason);
            if (wasRunning || reason == CommandCancelReason.User) Report(InteractionPhase.Cancelled);
        }

        public void Dispose()
        {
            Release();
            approach.Dispose();
            target = null;
            IsRented = false;
        }

        private void StartInteraction()
        {
            if (!IsUsable(target)) { Fail(InteractionFailure.Unavailable); return; }
            if (!target.CanInteract(owner, mode)) { Fail(target.GetUnavailableFailure(owner, mode)); return; }
            if (!target.IsInReach(owner, point)) { Fail(InteractionFailure.OutOfReach); return; }
            duration = target.GetDuration(owner, mode);
            if (!(duration > 0f) || float.IsInfinity(duration)) { Fail(InteractionFailure.InvalidDuration); return; }
            began = true;
            target.Begin(owner, mode);
            Report(InteractionPhase.Started);
        }

        private static bool IsUsable(InteractionTarget value) => value != null && value.isActiveAndEnabled;

        private void Fail(InteractionFailure failure)
        {
            Status = CommandStatus.Failed;
            Abort(CommandCancelReason.ExecutionError);
            Report(InteractionPhase.Failed, failure: failure);
        }

        private void Abort(CommandCancelReason reason)
        {
            approach.Cancel(reason);
            try { if (began && target != null) target.Cancel(owner, mode); }
            finally { began = false; Release(); }
        }

        private void Release()
        {
            if (reserved && target != null) target.Release(this);
            reserved = false;
        }

        private void Report(InteractionPhase phase, float progress = 0f, InteractionFailure failure = InteractionFailure.None)
            => owner.ReportInteraction(phase, progress, failure);
    }
}
