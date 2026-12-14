using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using UnityEngine;
using UnityEngine.AI;

namespace BlackoutProtocol.Interaction
{
    public enum DoorState : byte { Closed, Open, Locked }

    [DisallowMultipleComponent, RequireComponent(typeof(NavMeshObstacle), typeof(Rigidbody))]
    public sealed class Door : InteractionTarget
    {
        public const float QuietTime = 1.5f, FastTime = 0.6f, BreachTime = 0.8f;
        public const float QuietRadius = 3f, FastRadius = 8f, BreachRadius = 25f, LockpickRadius = 2f;
        [SerializeField] private DoorState initialState;
        [SerializeField] private bool loudGate;
        [SerializeField] private bool campaignAssignmentDoor;
        [SerializeField] private Transform front, back, hinge;
        [SerializeField] private BoxCollider leaf;
        [SerializeField, Min(0.1f)] private float halfWidth = 0.55f;

        private readonly NavMeshAgent[] waiting = new NavMeshAgent[15];
        private Transform frame;
        private NavMeshObstacle obstacle;
        private Quaternion closedRotation;
        private Operator user;
        private SandboxObjectives objectives;
        private InteractionMode activeMode;
        private int waitCount;
        private bool autoOpening;
        private double opensAt;

        public DoorState State { get; private set; }
        public bool IsCampaignAssignmentDoor => campaignAssignmentDoor;
        public bool IsInUse => user != null || autoOpening;

        public void BindObjectives(SandboxObjectives value) => objectives = value;

        private void Awake()
        {
            frame = transform;
            obstacle = GetComponent<NavMeshObstacle>();
            if (hinge == null || leaf == null || front == null || back == null)
            {
                Debug.LogError("Door requires a leaf, hinge and approach points on both sides.", this);
                enabled = false;
                return;
            }
            closedRotation = hinge.localRotation;
            SetState(initialState);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            StopAutomaticOpening();
            ReleaseWaiting();
            user = null;
        }

        public override InteractionMode ResolveMode(InteractionMode requested)
        {
            if (requested != InteractionMode.Default) return requested;
            if (campaignAssignmentDoor) return InteractionMode.Breach;
            return State == DoorState.Locked ? InteractionMode.Lockpick
                : loudGate ? InteractionMode.Fast : InteractionMode.Quiet;
        }

        public override InteractionFailure GetUnavailableFailure(Operator op, InteractionMode mode)
        {
            if (campaignAssignmentDoor && objectives != null && objectives.RequiresCampaignAssignments
                && (op == null || !objectives.CanBreachCampaignAccess(op.Profile.Id)))
                return InteractionFailure.WrongOperator;
            return base.GetUnavailableFailure(op, mode);
        }

        public override bool CanInteract(Operator op) => CanInteract(op, ResolveMode(InteractionMode.Default));
        public override bool CanInteract(Operator op, InteractionMode mode)
        {
            if (!isActiveAndEnabled || op == null || !op.CanReceiveOrders || State == DoorState.Open) return false;
            if (campaignAssignmentDoor && (objectives == null
                || (objectives.RequiresCampaignAssignments
                    && (mode != InteractionMode.Breach || !objectives.CanBreachCampaignAccess(op.Profile.Id))))) return false;
            return mode switch
            {
                InteractionMode.Quiet => State == DoorState.Closed && !loudGate,
                InteractionMode.Fast => State == DoorState.Closed,
                InteractionMode.Breach => true,
                InteractionMode.Lockpick => State == DoorState.Locked,
                InteractionMode.Keycard => State == DoorState.Locked && op.HasAccessCard,
                _ => false
            };
        }

        public override float GetDuration(Operator op) => GetDuration(op, ResolveMode(InteractionMode.Default));
        public override float GetDuration(Operator op, InteractionMode mode) => mode switch
        {
            InteractionMode.Quiet => QuietTime,
            InteractionMode.Fast => FastTime,
            InteractionMode.Breach => BreachTime,
            InteractionMode.Lockpick => op.Profile.Role == OperatorRole.Infiltrator ? 2.5f : 5f,
            InteractionMode.Keycard => 0.6f,
            _ => 0f
        };

        public override bool TryGetApproach(Vector3 origin, out Vector3 point)
        {
            Transform anchor = Vector3.Dot(origin - frame.position, frame.forward) >= 0f ? front : back;
            point = anchor != null ? anchor.position : default;
            return anchor != null;
        }

        public override void Begin(Operator op) => Begin(op, ResolveMode(InteractionMode.Default));
        public override void Begin(Operator op, InteractionMode mode)
        {
            if (user != null || !CanInteract(op, mode)) return;
            user = op;
            activeMode = mode;
        }

        public override void Cancel(Operator op)
        {
            if (user == op) user = null;
        }

        public override void Complete(Operator op) => Complete(op, activeMode);
        public override void Complete(Operator op, InteractionMode mode)
        {
            if (user != op || mode != activeMode || !CanInteract(op, mode)) return;
            user = null;
            Vector3 origin = frame.position;
            if (mode == InteractionMode.Lockpick || mode == InteractionMode.Keycard)
            {
                SetState(DoorState.Closed);
                if (mode == InteractionMode.Lockpick)
                    EventBus.Publish(new NoiseEvent(origin, LockpickRadius, NoiseType.Door, op.gameObject));
                return;
            }

            SetState(DoorState.Open);
            if (mode != InteractionMode.Breach)
            {
                EmitOpening(op.gameObject, loudGate ? BreachRadius : mode == InteractionMode.Fast ? FastRadius : QuietRadius);
                if (loudGate) EventBus.Publish(new AlertStimulus(AlertCause.Evidence, origin));
                return;
            }

            Vector3 normal = frame.forward;
            if (Vector3.Dot(op.transform.position - origin, normal) >= 0f) normal = -normal;
            bool alpha = op.Profile.Role == OperatorRole.Breacher;
            Physics.SyncTransforms();
            EventBus.Publish(new DoorBreachEvent(origin, normal, alpha ? 4f : 3f, alpha ? 2f : 1.5f));
            if (campaignAssignmentDoor)
                EventBus.Publish(new OperatorMissionActionEvent(op.Profile.Id, OperatorMissionActionKind.CampaignAccessBreached));
            EventBus.Publish(new NoiseEvent(origin, BreachRadius, NoiseType.Breach, op.gameObject));
            EventBus.Publish(new AlertStimulus(AlertCause.Evidence, origin));
        }

        private void OnTriggerStay(Collider other)
        {
            if (loudGate || !isActiveAndEnabled || State != DoorState.Closed || Time.timeScale <= 0f
                || !other.TryGetComponent(out NavMeshAgent agent) || !HasPath(agent) || agent.isStopped
                || !CrossesDoor(agent) || waitCount >= waiting.Length || !TraversalWait.TryBegin(agent)) return;
            waiting[waitCount++] = agent;
            agent.isStopped = true;
        }

        private void Update()
        {
            if (State != DoorState.Closed || Time.timeScale <= 0f || waitCount == 0) return;
            for (int i = waitCount - 1; i >= 0; i--)
            {
                NavMeshAgent agent = waiting[i];
                if (HasPath(agent) && agent.isStopped && CrossesDoor(agent)) continue;
                Resume(agent);
                waiting[i] = waiting[--waitCount];
                waiting[waitCount] = null;
            }

            if (waitCount == 0) { StopAutomaticOpening(); return; }
            if (!autoOpening)
            {
                if (!TryReserve(this)) return;
                autoOpening = true;
                opensAt = Time.timeAsDouble + QuietTime;
            }
            if (Time.timeAsDouble < opensAt) return;
            GameObject opener = waiting[0].gameObject;
            SetState(DoorState.Open);
            StopAutomaticOpening();
            EmitOpening(opener, QuietRadius);
        }

        private bool CrossesDoor(NavMeshAgent agent)
        {
            Vector3 from = frame.InverseTransformPoint(agent.nextPosition);
            Vector3 to = frame.InverseTransformPoint(agent.steeringTarget);
            if (from.z * to.z >= 0f || Mathf.Abs(from.y) > 0.5f || Mathf.Abs(from.z - to.z) <= 0.001f)
                return false;
            float crossingX = Mathf.Lerp(from.x, to.x, from.z / (from.z - to.z));
            return Mathf.Abs(crossingX) <= halfWidth;
        }

        private void SetState(DoorState value)
        {
            State = value;
            bool open = value == DoorState.Open;
            obstacle.enabled = value == DoorState.Locked || (loudGate && !open);
            leaf.enabled = !open;
            hinge.localRotation = open ? closedRotation * Quaternion.Euler(0f, 95f, 0f) : closedRotation;
            if (open) ReleaseWaiting();
        }

        private void EmitOpening(GameObject source, float radius)
            => EventBus.Publish(new NoiseEvent(frame.position, radius, NoiseType.Door, source));

        private void StopAutomaticOpening()
        {
            if (!autoOpening) return;
            autoOpening = false;
            Release(this);
        }

        private void ReleaseWaiting()
        {
            for (int i = 0; i < waitCount; i++)
            {
                Resume(waiting[i]);
                waiting[i] = null;
            }
            waitCount = 0;
        }

        private static bool HasPath(NavMeshAgent agent)
            => agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && agent.hasPath;

        private static void Resume(NavMeshAgent agent)
        {
            TraversalWait.End(agent);
            if (HasPath(agent) && agent.isStopped) agent.isStopped = false;
        }
    }
}
