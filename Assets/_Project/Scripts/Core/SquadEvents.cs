using UnityEngine;

namespace BlackoutProtocol.Core
{
    public enum MovementPhase : byte { Started, Arrived, Cancelled, Rejected, Failed, Retrying }
    public enum OperatorStance : byte { Stand, Crouch, Run }
    public enum MoveFailure : byte { None, NoSelection, InvalidPoint, OffNavMesh, Unreachable, PathTooComplex, QueueFull, Disabled, Blocked }

    public enum InteractionPhase : byte { Queued, Approaching, Started, Progress, Completed, Cancelled, Failed, Rejected }
    public enum InteractionFailure : byte { None, NoSelection, Unavailable, Busy, Unreachable, OutOfReach, InvalidDuration, QueueFull, WrongOperator }

    public enum OperatorMissionActionKind : byte
    {
        CampaignAccessBreached, SilentTakedown, ManifestRecovered, CameraNetworkDisabled, BeaconActivated
    }

    public readonly struct OperatorMissionActionEvent
    {
        public readonly int OperatorId;
        public readonly OperatorMissionActionKind Action;

        public OperatorMissionActionEvent(int operatorId, OperatorMissionActionKind action)
        { OperatorId = operatorId; Action = action; }
    }

    public readonly struct OperatorInteractionEvent
    {
        public readonly int OperatorId;
        public readonly InteractionPhase Phase;
        public readonly float Progress;
        public readonly InteractionFailure Failure;

        public OperatorInteractionEvent(int operatorId, InteractionPhase phase, float progress, InteractionFailure failure)
        { OperatorId = operatorId; Phase = phase; Progress = progress; Failure = failure; }
    }

    public readonly struct SquadSelectionEvent
    {
        public readonly int SelectedMask;
        public readonly int PrimarySlot;
        public SquadSelectionEvent(int mask, int primarySlot) { SelectedMask = mask; PrimarySlot = primarySlot; }
    }

    public readonly struct OperatorMoveEvent
    {
        public readonly int OperatorId;
        public readonly Vector3 Destination;
        public readonly MovementPhase Phase;
        public readonly MoveFailure Failure;
        public OperatorMoveEvent(int id, Vector3 destination, MovementPhase phase, MoveFailure failure = MoveFailure.None)
        { OperatorId = id; Destination = destination; Phase = phase; Failure = failure; }
    }

    public readonly struct SelectionDragEvent
    {
        public readonly Rect ScreenRect;
        public readonly bool Visible;
        public SelectionDragEvent(Rect rect, bool visible) { ScreenRect = rect; Visible = visible; }
    }

    public readonly struct OperatorPlanEvent
    {
        public readonly int OperatorId, Waypoints;
        public readonly OperatorStance Stance;
        public readonly bool Holding, Following;

        public OperatorPlanEvent(int id, int waypoints, OperatorStance stance, bool holding, bool following)
        { OperatorId = id; Waypoints = waypoints; Stance = stance; Holding = holding; Following = following; }
    }

    public readonly struct SquadColumnEvent
    {
        public readonly bool Enabled;
        public SquadColumnEvent(bool enabled) => Enabled = enabled;
    }
}
