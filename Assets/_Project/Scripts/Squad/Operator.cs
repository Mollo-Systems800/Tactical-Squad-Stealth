using BlackoutProtocol.Core;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Squad.Commands;
using UnityEngine;
using UnityEngine.AI;

namespace BlackoutProtocol.Squad
{
    [DisallowMultipleComponent, RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider), typeof(NoiseEmitter))]
    public sealed partial class Operator : MonoBehaviour, IDetectable, IDirectLightDetectable
    {
        [SerializeField] private OperatorProfile profile;
        [SerializeField] private Animator animator;
        [SerializeField] private SelectionVisual selectionVisual;
        [SerializeField] private DestinationFeedback destinationFeedback;
        [SerializeField] private Transform[] samplePoints;
        [SerializeField, Range(0f, 1f)] private float ambientLightLevel = 0.65f;

        private static readonly int SpeedParameter = Animator.StringToHash("Speed");
        private static readonly int StanceParameter = Animator.StringToHash("Stance");
        internal const float MovementThreshold = 0.05f;
        private const int QueueCapacity = 16;
        private const float HoldHalfAngle = 45f, HoldPreviewRadius = 2.6f;
        private MoveCommand[] moves;
        private InteractCommand[] interactions;
        private HoldCommand holdCommand;
        private StanceCommand stanceCommand;
        private CommandQueue commands;
        private NavMeshQueryFilter planningFilter;
        private Vector3[] preview, followCorners;
        private NavMeshPath followPath;
        private NoiseEmitter noise;
        private ITacticalLightSample lightSample;
        private float[] sampleWeights;
        private float speed;
        private bool crouchRequested, previewDirty, planPublished, following;
        private bool restorePositionSync, restoreRotationSync;
        private bool pursuingColumnSlot;
        private int columnRetries;
        private double nextColumnRetry;
        private Vector3 columnProgressPosition;
        private OperatorPlanEvent lastPlan;
        private OperatorStance columnStance;

        public OperatorProfile Profile => profile;
        public Health Vitality { get; private set; }
        public bool HasAccessCard { get; private set; }
        public void GrantAccessCard() => HasAccessCard = true;
        public NavMeshAgent Agent { get; private set; }
        public Animator Animator => animator;
        public Transform[] SamplePoints => samplePoints;
        public float[] SampleWeights => sampleWeights;
        public float CurrentLightLevel => lightSample != null && lightSample.HasSample ? lightSample.Level : ambientLightLevel;
        public bool IsInDirectTacticalLight => lightSample != null && lightSample.HasSample && lightSample.IsDirect;
        public float PostureMotionFactor => Stance == OperatorStance.Crouch ? (speed < MovementThreshold ? 0.4f : 0.6f)
            : speed < MovementThreshold ? 0.7f : Stance == OperatorStance.Run ? 1.6f : 1f;
        public OperatorStance Stance { get; private set; }
        public bool IsHolding { get; private set; }
        public Vector3 HoldForward { get; private set; }
        public float HoldArcDegrees => HoldHalfAngle * 2f;
        public bool IsFollowingColumn => following;
        public bool IsSelected => selectionVisual != null && selectionVisual.IsSelected;
        public int WaypointCount => commands?.Count ?? 0;
        public int PreviewPointCount => destinationFeedback == null ? 0 : destinationFeedback.RoutePointCount;
        public bool IsMoving => WaypointCount > 0 || (following && pursuingColumnSlot);
        public bool CanReceiveOrders => commands != null && isActiveAndEnabled && Agent != null && Agent.isActiveAndEnabled && Agent.isOnNavMesh;

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            TryGetComponent(out Health vitality);
            Vitality = vitality;
            noise = GetComponent<NoiseEmitter>();
            TryGetComponent(out lightSample);
            if (profile == null || !profile.IsValid || animator == null || selectionVisual == null || destinationFeedback == null
                || noise == null || samplePoints == null || samplePoints.Length != 3
                || samplePoints[0] == null || samplePoints[1] == null || samplePoints[2] == null)
            { Debug.LogError("Operator prefab has invalid profile, visuals or sample points.", this); enabled = false; return; }
            Agent.speed = profile.WalkingSpeed;
            if (Vitality != null)
            {
                Vitality.Configure(profile.MaxHealth, profile.TorsoArmorReduction);
                Vitality.Died += OnKilled;
            }
            Agent.autoRepath = false;
            Agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            Agent.SetAreaCost(NavMesh.GetAreaFromName("Door"), 2f);
            Agent.SetAreaCost(NavMesh.GetAreaFromName("Restricted"), 3f);
            planningFilter = new NavMeshQueryFilter { agentTypeID = Agent.agentTypeID, areaMask = Agent.areaMask };
            for (int i = 0; i < 32; i++) planningFilter.SetAreaCost(i, Agent.GetAreaCost(i));
            animator.applyRootMotion = false;
            commands = new CommandQueue(QueueCapacity);
            moves = new MoveCommand[QueueCapacity + 1];
            interactions = new InteractCommand[QueueCapacity + 1];
            for (int i = 0; i < moves.Length; i++)
            {
                moves[i] = new MoveCommand(this, Agent);
                interactions[i] = new InteractCommand(this, Agent);
            }
            holdCommand = new HoldCommand(this);
            stanceCommand = new StanceCommand(this);
            preview = new Vector3[QueueCapacity * NavigationQuery.MaxCorners];
            followCorners = new Vector3[NavigationQuery.MaxCorners];
            followPath = new NavMeshPath();
            sampleWeights = new[] { 0.4f, 0.4f, 0.2f };
            InitializeCombat();
            // Feedback is in the same scene and independent of the moving transform.
            destinationFeedback.transform.SetParent(null, true);
            selectionVisual.SetSelected(false);
            destinationFeedback.SetSelected(false);
            destinationFeedback.Clear();
            destinationFeedback.ClearHold();
        }

        private void Update()
        {
            if (commands == null) return;
            float dt = Time.deltaTime;
            if (dt > 0f && Time.timeScale > 0f)
            {
                if (IsHolding && CanReceiveOrders)
                {
                    Agent.nextPosition = transform.position;
                    Agent.velocity = Vector3.zero;
                }
                speed = !IsHolding && CanReceiveOrders ? Agent.velocity.magnitude : 0f;
                if (noise.isActiveAndEnabled) noise.Sample(transform.position, Stance, profile.MovementNoiseMultiplier, speed, dt);
                commands.Tick(dt);
                ApplyStance();
                TickCombat(Time.timeAsDouble);
                animator.SetFloat(SpeedParameter, speed < MovementThreshold ? 0f : speed, 0.1f, dt);
                animator.SetFloat(StanceParameter, Stance == OperatorStance.Crouch ? 1f : 0f, 0.1f, dt);
            }
            RefreshPlan();
        }

        public bool TryMoveTo(Vector3 requested, bool enqueue = false, bool run = false, CoverPoint cover = null)
        {
            MoveFailure failure = CanReceiveOrders ? MoveFailure.QueueFull : MoveFailure.Disabled;
            if (CanReceiveOrders && (!enqueue || commands.Count < commands.Capacity))
            {
                Vector3? origin = PlannedOrigin(enqueue);
                for (int i = 0; i < moves.Length; i++)
                {
                    MoveCommand move = moves[i];
                    if (move.IsRented) continue;
                    planningFilter.areaMask = Agent.areaMask;
                    if (!move.TryPrepare(requested, run, origin, planningFilter, out failure, cover)) break;
                    bool accepted = enqueue ? commands.TryEnqueue(move) : commands.TryReplace(move);
                    if (accepted && CanReceiveOrders)
                    {
                        EndColumnFollow();
                        SetHolding(false);
                        previewDirty = true;
                        RefreshPlan();
                        return true;
                    }
                    if (accepted) commands.CancelAll(CommandCancelReason.OwnerDisabled);
                    else move.Dispose();
                    failure = accepted ? MoveFailure.Disabled : MoveFailure.QueueFull;
                    break;
                }
            }
            EventBus.Publish(new OperatorMoveEvent(profile == null ? -1 : profile.Id, requested, MovementPhase.Rejected, failure));
            return false;
        }

        public bool TryInteract(InteractionTarget target, bool enqueue = false, InteractionMode mode = InteractionMode.Default)
        {
            InteractionFailure failure = InteractionFailure.Unavailable;
            if (CanReceiveOrders)
            {
                failure = InteractionFailure.QueueFull;
                if (!enqueue || commands.Count < commands.Capacity)
                {
                    planningFilter.areaMask = Agent.areaMask;
                    Vector3? origin = PlannedOrigin(enqueue);
                    foreach (InteractCommand interaction in interactions)
                    {
                        if (interaction.IsRented) continue;
                        if (!interaction.TryPrepare(target, mode, origin, planningFilter, out failure)) break;
                        bool accepted = enqueue ? commands.TryEnqueue(interaction) : commands.TryReplace(interaction);
                        if (accepted && CanReceiveOrders)
                        {
                            EndColumnFollow();
                            SetHolding(false);
                            ReportInteraction(InteractionPhase.Queued, 0f, InteractionFailure.None);
                            RefreshPlan();
                            return true;
                        }
                        if (accepted) commands.CancelAll(CommandCancelReason.OwnerDisabled);
                        else interaction.Dispose();
                        failure = accepted ? InteractionFailure.Unavailable : InteractionFailure.QueueFull;
                        break;
                    }
                }
            }
            ReportInteraction(InteractionPhase.Rejected, 0f, failure);
            return false;
        }

        private Vector3? PlannedOrigin(bool enqueue)
            => enqueue && commands.At(commands.Count - 1) is IPathOrder tail ? tail.Destination : null;

        public void ToggleCrouch() => ExecuteImmediate(stanceCommand, interrupt: false);
        public void HoldPosition() => ExecuteImmediate(holdCommand, interrupt: true);

        private void ExecuteImmediate(InstantOrder order, bool interrupt)
        {
            if (!CanReceiveOrders || !order.TryPrepare()) return;
            if (!commands.TryExecuteImmediate(order, interrupt)) order.Dispose();
            RefreshPlan();
        }

        internal bool ApplyCrouchToggle()
        {
            if (!CanReceiveOrders) return false;
            crouchRequested = !crouchRequested;
            return true;
        }

        internal bool ApplyHold()
        {
            if (!CanReceiveOrders) return false;
            EndColumnFollow();
            StopAgent();
            previewDirty = true;
            HoldForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            SetHolding(true);
            return true;
        }

        public void CancelMovement()
        {
            CancelOrders();
            RefreshPlan();
        }

        private void CancelOrders()
        {
            commands?.CancelAll(CommandCancelReason.User);
            EndColumnFollow();
            StopAgent();
            previewDirty = true;
        }

        private void SetHolding(bool value)
        {
            if (value && !IsHolding && CanReceiveOrders)
            {
                // A paused NavMeshAgent can still carry native steering velocity into
                // the first frame after resuming. Keep its anchor fixed during Hold.
                restorePositionSync = Agent.updatePosition;
                restoreRotationSync = Agent.updateRotation;
                Agent.updatePosition = Agent.updateRotation = false;
                Agent.nextPosition = transform.position;
                Agent.velocity = Vector3.zero;
            }
            else if (!value && IsHolding && Agent != null)
            {
                if (Agent.isActiveAndEnabled && Agent.isOnNavMesh) Agent.nextPosition = transform.position;
                Agent.updatePosition = restorePositionSync;
                Agent.updateRotation = restoreRotationSync;
            }
            IsHolding = value;
            if (value) destinationFeedback.ShowHold(transform.position, HoldForward, HoldHalfAngle, HoldPreviewRadius);
            else destinationFeedback.ClearHold();
        }

        internal void BeginColumnFollow(OperatorStance stance)
        {
            if (!CanReceiveOrders) return;
            CancelOrders();
            if (!CanReceiveOrders) return;
            SetHolding(false);
            columnStance = stance;
            following = true;
            pursuingColumnSlot = false;
            RefreshPlan();
        }

        internal bool TryGetColumnSeed(float distance, out Vector3 position)
        {
            position = default;
            if (!CanReceiveOrders || PreviewPointCount < 2) return false;
            Vector3 start = Agent.nextPosition;
            Vector3 heading = Vector3.ProjectOnPlane(preview[1] - preview[0], Vector3.up).normalized;
            if (heading.sqrMagnitude < 0.5f) return false;
            planningFilter.areaMask = Agent.areaMask;
            if (!NavMesh.SamplePosition(start - heading * distance, out NavMeshHit hit, 0.35f, planningFilter)
                || NavMesh.Raycast(start, hit.position, out _, planningFilter)) return false;
            position = hit.position;
            return true;
        }

        internal void SetColumnTarget(Vector3 target, OperatorStance stance, bool targetChanged)
        {
            if (!following || !CanReceiveOrders) return;
            columnStance = stance;
            if (occupiedCover != null) LeaveCover();
            if (Agent.isStopped && Agent.hasPath && TraversalWait.Contains(Agent)) return;
            if ((Agent.nextPosition - target).sqrMagnitude < 0.18f * 0.18f)
            {
                pursuingColumnSlot = false;
                if (!Agent.isStopped || Agent.hasPath) StopAgent();
                return;
            }

            double now = Time.timeAsDouble;
            bool startPursuit = !pursuingColumnSlot;
            if (startPursuit || (Agent.nextPosition - columnProgressPosition).sqrMagnitude >= 0.01f)
            {
                pursuingColumnSlot = true;
                columnProgressPosition = Agent.nextPosition;
                columnRetries = 0;
                nextColumnRetry = now + 1.5;
            }

            bool retry = now >= nextColumnRetry;
            if (retry)
            {
                if (columnRetries >= 3)
                {
                    EndColumnFollow();
                    ReportMove(target, MovementPhase.Failed, MoveFailure.Blocked);
                    return;
                }
                columnRetries++;
                nextColumnRetry = now + 1.5;
            }
            if (!startPursuit && !targetChanged && !retry) return;
            if (NavigationQuery.TryBuild(Agent, target, followPath, followCorners, out _, out _, out _)
                && Agent.SetPath(followPath)) Agent.isStopped = false;
            else StopAgent();
        }

        internal void EndColumnFollow()
        {
            if (!following) return;
            following = false;
            pursuingColumnSlot = false;
            StopAgent();
            RefreshPlan();
        }

        private void StopAgent()
        {
            if (Agent != null && Agent.isActiveAndEnabled && Agent.isOnNavMesh)
            { Agent.isStopped = true; Agent.ResetPath(); }
        }

        private void ApplyStance()
        {
            OperatorStance next = following ? columnStance : commands.Active is MoveCommand move && move.Run
                ? OperatorStance.Run : crouchRequested || (occupiedCover != null && occupiedCover.Height == CoverHeight.Low) ? OperatorStance.Crouch : OperatorStance.Stand;
            if (next == Stance) return;
            Stance = next;
            float baseSpeed = next == OperatorStance.Crouch ? OperatorProfile.CrouchSpeed
                : next == OperatorStance.Run ? OperatorProfile.RunSpeed : OperatorProfile.WalkSpeed;
            if (Agent != null) Agent.speed = baseSpeed * profile.MovementMultiplier;
        }

        public void SetSelected(bool selected, int avoidancePriority)
        {
            if (selectionVisual != null) selectionVisual.SetSelected(selected);
            if (destinationFeedback != null) destinationFeedback.SetSelected(selected);
            SetAvoidancePriority(avoidancePriority);
        }

        internal void SetAvoidancePriority(int priority)
        {
            if (Agent != null) Agent.avoidancePriority = Mathf.Clamp(priority, 0, 99);
        }

        internal void InvalidatePreview() => previewDirty = true;

        internal void ReportInteraction(InteractionPhase phase, float progress, InteractionFailure failure)
        {
            if (phase != InteractionPhase.Progress && phase != InteractionPhase.Rejected) InvalidatePreview();
            EventBus.Publish(new OperatorInteractionEvent(profile == null ? -1 : profile.Id, phase, progress, failure));
        }

        internal void ReportMove(Vector3 destination, MovementPhase phase, MoveFailure failure = MoveFailure.None)
        {
            previewDirty = true;
            EventBus.Publish(new OperatorMoveEvent(profile.Id, destination, phase, failure));
        }

        private void RefreshPlan()
        {
            if (commands == null || !isActiveAndEnabled) return;
            if (previewDirty)
            {
                previewDirty = false;
                int points = 0;
                Vector3 destination = default;
                for (int i = 0; i < commands.Count; i++)
                    if (commands.At(i) is IPathOrder order)
                    { points = order.CopyPreview(preview, points); destination = order.Destination; }
                if (points > 0) destinationFeedback.Show(destination, preview, points);
                else destinationFeedback.Clear();
            }

            bool run = commands.At(0) is MoveCommand first && first.Run;
            OperatorStance planned = following ? columnStance : run ? OperatorStance.Run
                : crouchRequested || (occupiedCover != null && occupiedCover.Height == CoverHeight.Low) ? OperatorStance.Crouch : OperatorStance.Stand;
            var plan = new OperatorPlanEvent(profile.Id, WaypointCount, planned, IsHolding, following);
            if (planPublished && lastPlan.Waypoints == plan.Waypoints && lastPlan.Stance == planned
                && lastPlan.Holding == plan.Holding && lastPlan.Following == following) return;
            planPublished = true;
            lastPlan = plan;
            EventBus.Publish(plan);
        }

        private void OnDisable()
        {
            commands?.CancelAll(CommandCancelReason.OwnerDisabled);
            ResetCombat();
            following = false;
            pursuingColumnSlot = false;
            crouchRequested = false;
            speed = 0f;
            planPublished = false;
            StopAgent();
            if (noise != null) noise.ResetTravel();
            if (selectionVisual != null) selectionVisual.SetSelected(false);
            if (destinationFeedback != null) { SetHolding(false); destinationFeedback.Clear(); }
        }

        private void OnKilled()
        {
            enabled = false;
            if (Agent != null) Agent.enabled = false;
            if (TryGetComponent(out CapsuleCollider capsule)) capsule.enabled = false;
            if (animator == null) return;
            animator.enabled = false;
            animator.transform.localPosition = Vector3.up * 0.22f;
            animator.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        private void OnDestroy()
        {
            if (damageHandler != null) EventBus.DamageApplied -= damageHandler;
            if (Vitality != null) Vitality.Died -= OnKilled;
            commands?.Dispose();
            if (destinationFeedback != null) Destroy(destinationFeedback.gameObject);
        }
    }
}
