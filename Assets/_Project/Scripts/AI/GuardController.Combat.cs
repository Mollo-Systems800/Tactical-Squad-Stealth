using BlackoutProtocol.Combat;
using BlackoutProtocol.Core;
using BlackoutProtocol.Stealth;
using UnityEngine;
using UnityEngine.AI;

namespace BlackoutProtocol.AI
{
    public sealed partial class GuardController
    {
        [SerializeField] private bool heavyArmor;
        private GuardHitscan gun;
        private Health health, combatHealth;
        private DetectionMeter meter;
        private CoverPoint cover;
        private double nextCoverSearch, stunnedUntil, coverPeekUntil;
        private CapsuleCollider combatBody;
        private Vector3 combatBodyCenter, combatRigRest;
        private bool coverPeeking;
        public bool IsStunned => Time.timeAsDouble < stunnedUntil;

        private void CacheCombatComponents()
        {
            TryGetComponent(out gun);
            TryGetComponent(out health);
            if (heavyArmor && health != null) health.Configure(100f, 0.35f, helmet: true);
            TryGetComponent(out meter);
            TryGetComponent(out combatBody);
            if (combatBody != null) combatBodyCenter = combatBody.center;
            if (animator != null) combatRigRest = animator.transform.localPosition;
        }

        private void SubscribeCombat()
        {
            EventBus.GuardCallout += OnCallout;
            EventBus.AlertChanged += OnAreaAlert;
            EventBus.DoorBreached += OnDoorBreach;
            if (health != null) health.Died += OnKilled;
        }

        private void UnsubscribeCombat()
        {
            EventBus.GuardCallout -= OnCallout;
            EventBus.AlertChanged -= OnAreaAlert;
            EventBus.DoorBreached -= OnDoorBreach;
            if (health != null) health.Died -= OnKilled;
            ReleaseCover();
            ReleaseAlarm();
        }

        private void OnKilled() => Neutralize();

        public bool NeutralizeWithDamage(GameObject source)
        {
            if (IsNeutralized) return false;
            if (health != null && health.IsAlive) health.ApplyDamage(health.Remaining, source, torso: false);
            return IsNeutralized || Neutralize();
        }

        private void OnDoorBreach(DoorBreachEvent value)
        {
            if (!isActiveAndEnabled || IsNeutralized || Time.timeScale <= 0f) return;
            Vector3 delta = transform.position - value.Position;
            if (Vector3.Dot(delta, value.Direction) <= 0f || delta.sqrMagnitude > value.Radius * value.Radius) return;
            Vector3 origin = value.Position + Vector3.up * 1.2f;
            Vector3 ray = Vision.EyePosition - origin;
            float length = ray.magnitude;
            if (length > 0.001f && Vision.ClipRay(origin, ray / length, length) < length) return;

            double now = Time.timeAsDouble;
            stunnedUntil = System.Math.Max(stunnedUntil, now + value.StunSeconds);
            if (State != GuardState.Combat && State != GuardState.Suspicion)
                Transition(GuardState.Suspicion, GuardTransitionCause.Breached, value.Position, now);
            ResetMotion();
            ReleaseAlarm();
            ReleaseCover();
            if (State == GuardState.Suspicion)
            {
                stimulus = value.Position;
                enteredAt = lastStimulusAt = stunnedUntil;
            }
            else
            {
                combatVisible = false;
                lastContactAt = stunnedUntil;
            }
            Vision.enabled = false;
            if (animator != null) animator.SetFloat(SpeedParameter, 0f);
        }

        private void SetCombatTarget(GameObject target, double now)
        {
            if (combatTarget == target) return;
            combatTarget = target;
            target.TryGetComponent(out combatDetectable);
            target.TryGetComponent(out combatHealth);
            if (gun != null) gun.BeginContact(now, meter != null && meter.Difficulty == DetectionDifficulty.Hard);
            nextCoverSearch = now;
        }

        private void OnCallout(GuardCalloutEvent value)
        {
            if (!CanReact || State == GuardState.Combat || value.Guard == gameObject || value.Target == null) return;
            float distanceSq = (transform.position - value.Origin).sqrMagnitude;
            double now = Time.timeAsDouble;
            if (distanceSq <= GuardCalloutEvent.HearingRadius * GuardCalloutEvent.HearingRadius)
            {
                SetCombatTarget(value.Target, now);
                combatVisible = false;
                lastContactAt = now;
                Transition(GuardState.Combat, GuardTransitionCause.ConfirmedContact, value.Position, now);
            }
            else if (distanceSq <= GuardCalloutEvent.ConvergenceRadius * GuardCalloutEvent.ConvergenceRadius)
                SearchFromAlly(value.Position, now);
        }

        private void OnAreaAlert(AlertChangedEvent value)
        {
            if (!CanReact || State != GuardState.Patrol || value.Current != AlertLevel.Search
                || (value.Cause != AlertCause.Evidence && value.Cause != AlertCause.Gunfire && value.Cause != AlertCause.CameraContact)
                || (transform.position - value.Position).sqrMagnitude > 30f * 30f) return;
            SearchFromAlly(value.Position, Time.timeAsDouble);
        }

        private void SearchFromAlly(Vector3 position, double now)
        {
            if (State == GuardState.Search)
            {
                stimulus = position;
                lastStimulusAt = now;
            }
            else Transition(GuardState.Search, GuardTransitionCause.AlliedContact, position, now);
        }

        private void FireAtContact(double now)
        {
            if (gun == null || combatHealth == null || !Vision.TryGetObservation(combatDetectable, out var observation)) return;
            Transform[] samples = combatDetectable.SamplePoints;
            if (samples == null || samples.Length != 3) return;
            byte visible = observation.VisiblePoints;
            int index = (visible & 2) != 0 ? 1 : (visible & 1) != 0 ? 0 : (visible & 4) != 0 ? 2 : -1;
            if (index >= 0 && samples[index] != null)
                gun.TryFire(now, cover != null && !moving ? cover.PeekOrigin : Vision.EyePosition, samples[index].position, combatHealth, index,
                    cover != null && !moving ? 0.6f : Agent.velocity.sqrMagnitude > 0.04f ? 1.5f : 1f);
        }

        private bool UseCover(float dt, double now)
        {
            if (cover != null && !cover.IsAvailable(this)) ReleaseCover();
            if (cover == null && now >= nextCoverSearch)
            {
                nextCoverSearch = now + 0.75;
                FindCover();
                if (cover != null && moving) return true;
            }
            if (cover == null) return false;
            if (moving)
            {
                TravelResult travel = TrackTravel(dt);
                if (travel == TravelResult.Running) return true;
                Stop();
                moving = false;
                if (travel == TravelResult.Blocked)
                {
                    ReleaseCover();
                    return false;
                }
            }

            Face(stimulus, dt);
            if (!ClearToContact(cover.PeekOrigin))
            {
                ReleaseCover();
                return false;
            }
            if (animator != null) animator.SetFloat("Stance", cover.Height == CoverHeight.Low ? 1f : 0f);
            if (gun != null && combatHealth != null && gun.TryFire(now, cover.PeekOrigin, combatHealth.AimPoint, combatHealth, 1, 0.6f))
                BeginCoverPeek(now);
            return true;
        }

        private void FindCover()
        {
            if (!CanNavigate || combatHealth == null) return;
            CoverPoint best = null;
            float bestDistance = 8f * 8f;
            for (int i = 0; i < CoverPoint.Count; i++)
            {
                CoverPoint candidate = CoverPoint.At(i);
                Vector3 position = candidate.transform.position;
                float distance = (transform.position - position).sqrMagnitude;
                if (distance >= bestDistance || !candidate.IsAvailable(this) || !ClearToContact(candidate.PeekOrigin)
                    || ClearToContact(position + Vector3.up * 0.65f)) continue;
                if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 0.35f, QueryFilter())
                    || !Agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                best = candidate;
                bestDistance = distance;
            }
            if (best == null || !best.TryReserve(this)) return;
            cover = best;
            if (!TryTravel(cover.transform.position, 0.35f)) ReleaseCover();
        }

        private bool ClearToContact(Vector3 origin)
        {
            Transform[] points = combatDetectable?.SamplePoints;
            if (points == null || points.Length != 3 || points[1] == null) return false;
            Vector3 ray = points[1].position - origin;
            float length = ray.magnitude;
            return length <= 0.001f || Vision.ClipRay(origin, ray / length, length) >= length;
        }

        private void BeginCoverPeek(double now)
        {
            coverPeekUntil = now + 0.6d;
            if (coverPeeking) return;
            coverPeeking = true;
            Vector3 shift = transform.InverseTransformDirection(cover.SidePeek);
            if (combatBody != null) combatBody.center = combatBodyCenter + shift;
            if (animator != null) animator.transform.localPosition = combatRigRest + shift
                + (cover.Height == CoverHeight.Low ? Vector3.up * 0.32f : Vector3.zero);
        }

        private void EndCoverPeek()
        {
            if (!coverPeeking) return;
            coverPeeking = false;
            if (combatBody != null) combatBody.center = combatBodyCenter;
            if (animator != null) animator.transform.localPosition = combatRigRest;
        }

        private void ReleaseCover()
        {
            EndCoverPeek();
            if (cover != null)
            {
                cover.Release(this);
                if (animator != null) animator.SetFloat("Stance", 0f);
            }
            cover = null;
        }
    }
}
