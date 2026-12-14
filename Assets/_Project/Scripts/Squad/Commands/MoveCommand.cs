using BlackoutProtocol.Core;
using BlackoutProtocol.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace BlackoutProtocol.Squad.Commands
{
    // One of a fixed set owned by an Operator. Dispose returns it to that pool.
    public sealed class MoveCommand : ICommand, IPathOrder
    {
        private const int MaxRetries = 3;
        private const float StallTime = 1.5f, MissingPathTime = 0.25f, ProgressStep = 0.1f;
        private readonly Operator owner;
        private readonly NavMeshAgent agent;
        private readonly bool reportMovement;
        private readonly NavMeshPath path = new NavMeshPath();
        private readonly Vector3[] corners = new Vector3[NavigationQuery.MaxCorners];
        private Vector3 destination;
        private CoverPoint cover;
        private bool reservedCover;
        private int cornerCount;
        private int retries;
        private float progressDistance, withoutProgress;
        public Vector3 Destination => destination;
        public bool Run { get; private set; }
        public bool IsRented { get; private set; }
        public CommandStatus Status { get; private set; }

        public MoveCommand(Operator owner, NavMeshAgent agent, bool reportMovement = true)
        { this.owner = owner; this.agent = agent; this.reportMovement = reportMovement; }

        public bool TryPrepare(Vector3 requested, bool run, Vector3? origin, NavMeshQueryFilter filter, out MoveFailure failure, CoverPoint requestedCover = null)
        {
            failure = MoveFailure.QueueFull;
            if (IsRented) return false;
            if (!NavigationQuery.TryBuild(agent, requested, path, corners, out destination, out cornerCount, out failure, origin, filter)) return false;
            if (requestedCover != null && (requestedCover.Position - destination).sqrMagnitude > 0.25f) return false;
            cover = requestedCover;
            Run = run;
            IsRented = true; Status = CommandStatus.Ready;
            return true;
        }

        public void Begin()
        {
            if (Status != CommandStatus.Ready || !IsRented) return;
            if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh) { Fail(MoveFailure.OffNavMesh); return; }
            owner.LeaveCover();
            if (cover != null)
            {
                if (!cover.TryReserve(owner)) { Fail(MoveFailure.Blocked); return; }
                reservedCover = true;
            }
            if ((agent.nextPosition - destination).sqrMagnitude <= agent.stoppingDistance * agent.stoppingDistance)
            { Arrive(); return; }
            // A queued command starts after its predecessor, potentially from another polygon.
            // Revalidate against the current topology before submitting the destination.
            retries = 0;
            progressDistance = float.PositiveInfinity;
            withoutProgress = 0f;
            if (!TryAssignPath())
            {
                StopAgent();
                Status = CommandStatus.Running;
                owner.InvalidatePreview();
                return;
            }
            Status = CommandStatus.Running;
            Report(MovementPhase.Started);
        }

        public int CopyPreview(Vector3[] route, int index)
        {
            for (int i = 0; i < cornerCount; i++)
            {
                if (index > 0 && (route[index - 1] - corners[i]).sqrMagnitude < 0.0001f) continue;
                route[index++] = corners[i];
            }
            return index;
        }

        public void Tick(float deltaTime)
        {
            if (Status != CommandStatus.Running) return;
            if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh) { Fail(MoveFailure.OffNavMesh); return; }
            if (reservedCover && (cover == null || !cover.IsAvailable(owner))) { Fail(MoveFailure.Blocked); return; }
            if (agent.isStopped && agent.hasPath && TraversalWait.Contains(agent)) return;
            float tolerance = agent.stoppingDistance + 0.08f;
            float remaining = agent.remainingDistance;
            bool routeValid = !agent.pathPending && agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete
                && !float.IsInfinity(remaining) && !float.IsNaN(remaining);
            bool atDestination = (agent.nextPosition - destination).sqrMagnitude <= tolerance * tolerance;
            if (!agent.pathPending && atDestination && (!routeValid || remaining <= tolerance) && agent.velocity.sqrMagnitude <= 0.01f)
            {
                agent.ResetPath();
                Arrive();
                return;
            }

            if (routeValid && remaining <= progressDistance - ProgressStep)
            {
                progressDistance = remaining;
                withoutProgress = 0f;
                return;
            }

            withoutProgress += deltaTime;
            if (withoutProgress < (routeValid || agent.pathPending ? StallTime : MissingPathTime)) return;
            if (retries >= MaxRetries) { Fail(routeValid ? MoveFailure.Blocked : MoveFailure.Unreachable); return; }
            retries++;
            withoutProgress = 0f;
            if (TryAssignPath()) progressDistance = float.PositiveInfinity;
            else StopAgent();
            Report(MovementPhase.Retrying);
        }

        private bool TryAssignPath()
        {
            if (!NavigationQuery.TryRebuild(agent, destination, path, corners, out int count, out _)
                || !agent.SetDestination(destination))
            {
                cornerCount = 0;
                return false;
            }
            cornerCount = count;
            agent.isStopped = false;
            return true;
        }

        public void Cancel(CommandCancelReason reason)
        {
            if (!IsRented || Status == CommandStatus.Cancelled || Status == CommandStatus.Succeeded || Status == CommandStatus.Failed) return;
            bool started = Status == CommandStatus.Running;
            Status = CommandStatus.Cancelled;
            if (started) StopAgent();
            if (started || reason == CommandCancelReason.User) Report(MovementPhase.Cancelled);
        }

        private void Fail(MoveFailure failure)
        {
            Status = CommandStatus.Failed;
            StopAgent();
            Report(MovementPhase.Failed, failure);
        }

        private void Report(MovementPhase phase, MoveFailure failure = MoveFailure.None)
        {
            if (reportMovement) owner.ReportMove(destination, phase, failure);
            else owner.InvalidatePreview();
        }

        private void StopAgent()
        {
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            { agent.isStopped = true; agent.ResetPath(); }
        }

        private void Arrive()
        {
            if (reservedCover && cover != null) owner.AdoptCover(cover);
            reservedCover = false;
            Status = CommandStatus.Succeeded;
            Report(MovementPhase.Arrived);
        }

        public void Dispose()
        {
            if (reservedCover && cover != null) cover.Release(owner);
            reservedCover = false;
            cover = null;
            IsRented = false;
        }
    }
}
