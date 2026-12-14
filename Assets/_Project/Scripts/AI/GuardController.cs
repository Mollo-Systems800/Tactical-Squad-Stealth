using BlackoutProtocol.Core;
using BlackoutProtocol.Stealth;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;

namespace BlackoutProtocol.AI
{
    [DisallowMultipleComponent, RequireComponent(typeof(NavMeshAgent), typeof(VisionSensor), typeof(HearingSensor))]
    [DefaultExecutionOrder(-20)]
    public sealed partial class GuardController : MonoBehaviour, IGuardStateSource
    {
        public const float PatrolSpeed = 1.5f;
        private const float ArrivalTolerance = 0.25f, RepathDelay = 0.5f, StallTimeout = 2f;
        private static readonly int SpeedParameter = Animator.StringToHash("Speed");
        private static readonly ProfilerMarker TickMarker = new ProfilerMarker("Blackout.Guard.Tick");

        [SerializeField] private PatrolRoute route;
        [SerializeField] private Animator animator;
        [SerializeField] private GuardProfile profile;
        [SerializeField] private Light flashlight;

        private readonly Vector3[] searchPoints = new Vector3[5];
        private readonly GuardController[] discoveredBodies = new GuardController[12];
        private NavMeshPath path;
        private HearingSensor hearing;
        private GuardStateMachine machine;
        private GameObject combatTarget;
        private IDetectable combatDetectable;
        private Vector3 destination, stimulus, searchCenter;
        private Quaternion arrivalRotation;
        private float phaseElapsed, bestDistance, stalledTime;
        private double enteredAt, lastStimulusAt, cautiousUntil, nextPathAttempt, lastContactAt;
        private int searchPointCount, searchIndex;
        private bool moving, retried, investigationStarted, combatVisible;

        public NavMeshAgent Agent { get; private set; }
        public PatrolRoute Route => route;
        public VisionSensor Vision { get; private set; }
        public GuardProfile Profile => profile;
        public GuardState State => machine.Current;
        public bool IsNeutralized { get; private set; }
        public bool IsUnconscious { get; private set; }
        public int WaypointIndex { get; private set; }
        public bool IsScanning { get; private set; }
        public int SearchPointCount => searchPointCount;
        public int SearchScansCompleted { get; private set; }
        public Vector3 LastStimulus => stimulus;

        private bool CanNavigate => Agent != null && Agent.isActiveAndEnabled && Agent.isOnNavMesh;
        private enum TravelResult : byte { Running, Arrived, Blocked }

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Vision = GetComponent<VisionSensor>();
            hearing = GetComponent<HearingSensor>();
            CacheCombatComponents();
            path = new NavMeshPath();
            Agent.autoRepath = false;
            Agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            if (profile == null)
            {
                Debug.LogError("GuardController requires a GuardProfile.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (IsNeutralized)
            {
                BodyRegistry.Register(this);
                return;
            }
            machine = default;
            cautiousUntil = 0d;
            stunnedUntil = 0d;
            WaypointIndex = 0;
            enteredAt = Time.timeAsDouble;
            ResetMotion();
            ApplySenses(GuardState.Patrol);
            Agent.updateRotation = true;
            Vision.enabled = true;
            hearing.enabled = true;
            hearing.Heard += OnHeard;
            Vision.Sampled += OnVisionSample;
            EventBus.DetectionChanged += OnDetection;
            SubscribeCombat();
        }

        private void OnDisable()
        {
            EventBus.DetectionChanged -= OnDetection;
            UnsubscribeCombat();
            if (Vision != null)
            {
                Vision.Sampled -= OnVisionSample;
                Vision.enabled = false;
            }
            if (hearing != null)
            {
                hearing.Heard -= OnHeard;
                hearing.enabled = false;
            }
            if (flashlight != null) flashlight.enabled = false;
            Stop();
            BodyRegistry.Unregister(this);
        }

        public bool Neutralize() => Neutralize(false);

        public bool Neutralize(bool unconscious)
        {
            if (IsNeutralized) return false;
            IsNeutralized = true;
            IsUnconscious = unconscious;
            if (health != null)
            {
                if (unconscious) health.Incapacitate();
                else health.MarkDead();
            }
            ReleaseAlarm();
            stunnedUntil = 0d;
            ReleaseCover();
            Stop();
            Agent.enabled = false;
            Vision.enabled = false;
            hearing.enabled = false;
            if (flashlight != null) flashlight.enabled = false;
            if (animator != null)
            {
                animator.enabled = false;
                animator.transform.localPosition = Vector3.up * 0.22f;
                animator.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            if (TryGetComponent(out CapsuleCollider body))
            {
                body.direction = 0;
                body.center = new Vector3(-0.85f, 0.24f, 0f);
                body.radius = 0.24f;
            }
            if (isActiveAndEnabled) BodyRegistry.Register(this);
            EventBus.Publish(new GuardNeutralizedEvent(gameObject, transform.position));
            return true;
        }

        public void ReportEvidence(Vector3 position)
        {
            if (CanReact) ProcessStimulus(position, GuardTransitionCause.Evidence, isEvidence: true);
        }

        private bool CanReact => isActiveAndEnabled && !IsNeutralized && !IsStunned && Time.timeScale > 0f;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!(dt > 0f) || Time.timeScale <= 0f || IsNeutralized) return;
            Tick(dt, Time.timeAsDouble);
        }

        private void Tick(float dt, double now)
        {
            using (TickMarker.Auto())
            {
                if (stunnedUntil > 0d)
                {
                    if (now < stunnedUntil) return;
                    stunnedUntil = 0d;
                    Vision.enabled = true;
                }
                if (gun != null) gun.Tick(now);
                if (coverPeeking && now >= coverPeekUntil) EndCoverPeek();
                switch (State)
                {
                    case GuardState.Patrol: TickPatrol(dt, now); break;
                    case GuardState.Suspicion: TickSuspicion(dt, now); break;
                    case GuardState.Search: TickSearch(dt, now); break;
                    case GuardState.Combat: TickCombat(dt, now); break;
                }
                if (animator != null)
                    animator.SetFloat(SpeedParameter, CanNavigate ? Agent.velocity.magnitude : 0f, 0.12f, dt);
            }
        }

        private void OnHeard(GuardHeardNoiseEvent value)
        {
            if (value.Noise.Source != null && value.Noise.Source.layer == gameObject.layer) return;
            if (CanReact) ProcessStimulus(value.Noise.Position, GuardTransitionCause.Noise, isEvidence: false);
        }

        private void ProcessStimulus(Vector3 position, GuardTransitionCause cause, bool isEvidence)
        {
            double now = Time.timeAsDouble;
            if (State == GuardState.Patrol)
            {
                Transition(GuardState.Suspicion, cause, position, now);
            }
            else if (State == GuardState.Suspicion && (isEvidence || now - enteredAt <= profile.SecondStimulusWindow))
            {
                Transition(GuardState.Search, isEvidence ? cause : GuardTransitionCause.RepeatedStimulus, position, now);
            }
            else if (State == GuardState.Search)
            {
                lastStimulusAt = now;
                stimulus = position;
                // Finish the sweep already in progress. The next sweep uses the latest stimulus.
            }
        }

        private void OnDetection(DetectionChangedEvent value)
        {
            if (!CanReact || value.Stage < DetectionStage.Suspicious || value.Observer != gameObject
                || !value.Visible || value.Target == null) return;
            if (value.Stage == DetectionStage.Suspicious && value.PreviousStage >= DetectionStage.Suspicious) return;
            Vector3 position = value.Target.transform.position;
            double now = Time.timeAsDouble;
            if (value.Stage == DetectionStage.Confirmed)
            {
                if (State == GuardState.Combat && combatVisible && combatTarget != value.Target) return;
                SetCombatTarget(value.Target, now);
                combatVisible = true;
                lastContactAt = now;
                stimulus = position;
                if (State != GuardState.Combat)
                {
                    Transition(GuardState.Combat, GuardTransitionCause.ConfirmedContact, position, now);
                    EventBus.Publish(new GuardContactEvent(gameObject, value.Target, position, true));
                    EventBus.Publish(new GuardCalloutEvent(gameObject, value.Target, transform.position, position));
                }
            }
            else
            {
                ProcessStimulus(position, GuardTransitionCause.VisualSuspicion, isEvidence: false);
            }
        }

        private void OnVisionSample(double now)
        {
            if (!CanReact) return;
            if (State == GuardState.Combat)
            {
                combatVisible = combatTarget != null && combatTarget.activeInHierarchy && combatDetectable != null
                    && Vision.TryGetObservation(combatDetectable, out var observation) && observation.Exposure > 0f;
                if (combatVisible)
                {
                    stimulus = combatTarget.transform.position;
                    lastContactAt = now;
                    EventBus.Publish(new GuardContactEvent(gameObject, combatTarget, stimulus, false));
                }
                else if (cover != null)
                {
                    ReleaseCover();
                    Stop();
                    moving = false;
                }
            }
            else if (State == GuardState.Search)
            {
                for (int i = 0; i < Vision.ObservationCount; i++)
                {
                    if (Vision.GetObservation(i).Exposure <= 0f) continue;
                    lastStimulusAt = now;
                    break;
                }
            }
            if (State != GuardState.Combat) DiscoverBodies();
        }

        private void DiscoverBodies()
        {
            for (int i = 0; i < BodyRegistry.Count; i++)
            {
                GuardController body = BodyRegistry.GetBody(i);
                if (body == null || body == this) continue;
                int empty = -1;
                bool seen = false;
                for (int j = 0; j < discoveredBodies.Length; j++)
                {
                    if (discoveredBodies[j] == body) { seen = true; break; }
                    if (empty < 0 && discoveredBodies[j] == null) empty = j;
                }
                if (seen || empty < 0) continue;
                Vector3 position = body.transform.position;
                if (VisionSensor.Classify(transform.forward, position - transform.position, out _, Vision.RangeMultiplier) == VisionZone.Outside)
                    continue;
                Vector3 eye = Vision.EyePosition;
                Vector3 ray = position + Vector3.up * 0.24f - eye;
                float distance = ray.magnitude;
                if (distance > 0.001f && Vision.ClipRay(eye, ray / distance, distance) < distance) continue;
                discoveredBodies[empty] = body;
                ProcessStimulus(position, GuardTransitionCause.Evidence, isEvidence: true);
            }
        }

        private void Transition(GuardState next, GuardTransitionCause cause, Vector3 position, double now)
        {
            if (!machine.TryChange(next, cause, out GuardState previous)) return;
            enteredAt = lastStimulusAt = now;
            stimulus = position;
            ResetMotion();
            if (next != GuardState.Combat)
            {
                ReleaseAlarm();
                combatTarget = null;
                combatDetectable = null;
                combatVisible = false;
                combatHealth = null;
                ReleaseCover();
            }
            if (next == GuardState.Patrol) cautiousUntil = now + profile.CautiousDuration;
            ApplySenses(next);
            if (next == GuardState.Search) PlanSearch(position);
            EventBus.Publish(new GuardStateChangedEvent(gameObject, previous, next, cause, position));
        }

        private void ApplySenses(GuardState state)
        {
            Agent.speed = state switch
            {
                GuardState.Suspicion => profile.SuspicionSpeed,
                GuardState.Search => profile.SearchSpeed,
                GuardState.Combat => profile.CombatSpeed,
                _ => profile.PatrolSpeed
            };
            Vision.RangeMultiplier = state switch
            {
                GuardState.Search => profile.SearchVision,
                GuardState.Combat => profile.CombatVision,
                GuardState.Patrol when Time.timeAsDouble < cautiousUntil => profile.CautiousVision,
                _ => 1f
            };
            hearing.RadiusMultiplier = state == GuardState.Search ? profile.SearchHearing : 1f;
            if (flashlight != null) flashlight.enabled = state == GuardState.Search || state == GuardState.Combat;
        }

        private void TickPatrol(float dt, double now)
        {
            if (now >= cautiousUntil) Vision.RangeMultiplier = 1f;
            if (!CanNavigate) return;
            if (route == null || route.Count == 0)
            {
                if (moving) Stop();
                moving = IsScanning = false;
                return;
            }
            PatrolWaypoint waypoint = route.GetWaypoint(WaypointIndex);
            if (waypoint.Marker == null)
            {
                if (moving) Stop();
                AdvancePatrol();
                return;
            }

            if (IsScanning)
            {
                if (Sweep(waypoint.Marker.eulerAngles.y, waypoint.SweepHalfAngle, waypoint.WaitSeconds, dt)) AdvancePatrol();
                return;
            }
            if (moving)
            {
                TravelResult result = TrackTravel(dt);
                if (result == TravelResult.Arrived) BeginScan();
                else if (result == TravelResult.Blocked) RecoverPatrol(now);
            }
            else if (now >= nextPathAttempt)
            {
                if (!TryTravel(waypoint.Marker.position, 0.6f)) RecoverPatrol(now);
                else if (!moving) BeginScan();
            }
        }

        private void RecoverPatrol(double now)
        {
            Stop();
            moving = false;
            if (retried) AdvancePatrol();
            else retried = true;
            nextPathAttempt = now + RepathDelay;
        }

        private void AdvancePatrol()
        {
            WaypointIndex = (WaypointIndex + 1) % route.Count;
            IsScanning = retried = moving = false;
        }

        private void TickSuspicion(float dt, double now)
        {
            double elapsed = now - enteredAt;
            if (elapsed >= profile.InvestigationDuration)
            {
                Transition(GuardState.Patrol, GuardTransitionCause.InvestigationComplete, stimulus, now);
                return;
            }
            if (elapsed < profile.TurnDuration)
            {
                Face(stimulus, dt);
                return;
            }
            if (!investigationStarted)
            {
                investigationStarted = true;
                TryTravel(stimulus, 2f);
            }
            if (moving && TrackTravel(dt) != TravelResult.Running) { Stop(); moving = false; }
            if (!moving) Face(stimulus, dt);
        }

        private void PlanSearch(Vector3 center)
        {
            searchCenter = center;
            searchIndex = searchPointCount = SearchScansCompleted = 0;
            if (!CanNavigate) return;
            var filter = QueryFilter();
            TryAddSearchPoint(center, filter);
            for (int i = 0; i < 24 && searchPointCount < profile.SearchPointCount && searchPointCount < searchPoints.Length; i++)
            {
                float angle = (i * 137.50776f + Vision.SensorId * 37f) * Mathf.Deg2Rad;
                float radius = profile.SearchRadius * (0.42f + 0.16f * (i % 4));
                Vector3 offset = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                TryAddSearchPoint(center + offset, filter);
            }
        }

        private void TryAddSearchPoint(Vector3 requested, NavMeshQueryFilter filter)
        {
            if (!NavMesh.SamplePosition(requested, out NavMeshHit hit, 1.5f, filter)
                || (hit.position - searchCenter).sqrMagnitude > profile.SearchRadius * profile.SearchRadius) return;
            for (int i = 0; i < searchPointCount; i++)
                if ((hit.position - searchPoints[i]).sqrMagnitude < 1f) return;
            if (Agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete)
                searchPoints[searchPointCount++] = hit.position;
        }

        private void TickSearch(float dt, double now)
        {
            if (now - lastStimulusAt >= profile.SearchTimeout)
            {
                Transition(GuardState.Patrol, GuardTransitionCause.SearchExpired, stimulus, now);
                return;
            }
            if (IsScanning)
            {
                if (!Sweep(arrivalRotation.eulerAngles.y, 65f, profile.SearchScanDuration, dt)) return;
                SearchScansCompleted++;
                NextSearchPoint();
                return;
            }
            if (moving)
            {
                TravelResult result = TrackTravel(dt);
                if (result == TravelResult.Arrived) BeginScan();
                else if (result == TravelResult.Blocked) { Stop(); NextSearchPoint(); }
                return;
            }
            if (now < nextPathAttempt) return;
            if (searchPointCount == 0) { BeginScan(); return; }
            if (!TravelTo(searchPoints[searchIndex]))
            {
                NextSearchPoint();
                nextPathAttempt = now + RepathDelay;
            }
            else if (!moving) BeginScan();
        }

        private void NextSearchPoint()
        {
            IsScanning = moving = false;
            if (searchPointCount == 0 || ++searchIndex >= searchPointCount)
            {
                if ((stimulus - searchCenter).sqrMagnitude > 4f)
                {
                    int completed = SearchScansCompleted;
                    PlanSearch(stimulus);
                    SearchScansCompleted = completed;
                }
                else searchIndex = 0;
            }
        }

        private void TickCombat(float dt, double now)
        {
            if (combatTarget == null || !combatTarget.activeInHierarchy || (combatHealth != null && !combatHealth.IsAlive))
            {
                Transition(GuardState.Search, GuardTransitionCause.TargetUnavailable, stimulus, now);
                return;
            }
            if (now - lastContactAt >= profile.ContactLossDuration)
            {
                Transition(GuardState.Search, GuardTransitionCause.ContactLost, stimulus, now);
                return;
            }
            if (TryActivateAlarm(dt, now)) return;
            if ((combatVisible || cover != null) && UseCover(dt, now)) return;
            if (combatVisible) FireAtContact(now);
            float standOff = combatVisible ? profile.CombatStandOff : ArrivalTolerance;
            if ((transform.position - stimulus).sqrMagnitude <= standOff * standOff)
            {
                if (moving) { Stop(); moving = false; }
                Face(stimulus, dt);
                return;
            }
            if (moving && TrackTravel(dt) != TravelResult.Running) { Stop(); moving = false; }
            if (now < nextPathAttempt || (moving && (destination - stimulus).sqrMagnitude < 1f)) return;
            nextPathAttempt = now + RepathDelay;
            if (!TryTravel(stimulus, 2f)) { Stop(); moving = false; }
        }

        private NavMeshQueryFilter QueryFilter()
            => new NavMeshQueryFilter { agentTypeID = Agent.agentTypeID, areaMask = Agent.areaMask };

        private bool TryTravel(Vector3 point, float snapRadius)
            => CanNavigate && NavMesh.SamplePosition(point, out NavMeshHit hit, snapRadius, QueryFilter()) && TravelTo(hit.position);

        private bool TravelTo(Vector3 point)
        {
            if (!CanNavigate) return false;
            destination = point;
            if (AtDestination())
            {
                Stop();
                moving = false;
                return true;
            }
            if (!Agent.CalculatePath(destination, path) || path.status != NavMeshPathStatus.PathComplete || !Agent.SetPath(path))
                return false;
            Agent.updateRotation = true;
            Agent.isStopped = false;
            bestDistance = float.PositiveInfinity;
            stalledTime = 0f;
            moving = true;
            return true;
        }

        private TravelResult TrackTravel(float dt)
        {
            if (!CanNavigate) return TravelResult.Blocked;
            if (Agent.isStopped && Agent.hasPath && TraversalWait.Contains(Agent)) return TravelResult.Running;
            if (AtDestination() && Agent.velocity.sqrMagnitude <= 0.0225f) return TravelResult.Arrived;
            float remaining = Agent.remainingDistance;
            if (Agent.hasPath && Agent.pathStatus == NavMeshPathStatus.PathComplete && remaining < bestDistance - 0.08f)
            {
                bestDistance = remaining;
                stalledTime = 0f;
                return TravelResult.Running;
            }
            stalledTime += dt;
            return stalledTime >= StallTimeout || (!Agent.pathPending && (!Agent.hasPath || Agent.pathStatus != NavMeshPathStatus.PathComplete))
                ? TravelResult.Blocked : TravelResult.Running;
        }

        private bool AtDestination()
            => (Agent.nextPosition - destination).sqrMagnitude <= ArrivalTolerance * ArrivalTolerance;

        private void BeginScan()
        {
            Stop();
            arrivalRotation = transform.rotation;
            phaseElapsed = 0f;
            moving = false;
            IsScanning = true;
        }

        private bool Sweep(float centerYaw, float halfAngle, float duration, float dt)
        {
            phaseElapsed += dt;
            float progress = Mathf.Clamp01(phaseElapsed / duration);
            float sweep = Mathf.Sin(progress * 2f * Mathf.PI) * halfAngle;
            Quaternion look = Quaternion.Euler(0f, centerYaw + sweep, 0f);
            transform.rotation = Quaternion.Slerp(arrivalRotation, look, Mathf.Clamp01(phaseElapsed / 0.35f));
            return progress >= 1f;
        }

        private void Face(Vector3 point, float dt)
        {
            Vector3 heading = point - transform.position;
            heading.y = 0f;
            if (heading.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), 220f * dt);
        }

        private void ResetMotion()
        {
            Stop();
            moving = retried = IsScanning = investigationStarted = false;
            nextPathAttempt = 0d;
        }

        private void Stop()
        {
            if (!CanNavigate) return;
            Agent.isStopped = true;
            Agent.ResetPath();
            Agent.velocity = Vector3.zero;
            Agent.updateRotation = false;
        }
    }
}
