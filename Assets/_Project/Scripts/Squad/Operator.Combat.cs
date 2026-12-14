using BlackoutProtocol.Combat;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad.Commands;
using UnityEngine;

namespace BlackoutProtocol.Squad
{
    public sealed partial class Operator
    {
        private readonly Collider[] combatCandidates = new Collider[32];
        private FocusOrder[] focusOrders;
        private Health threat, autoTarget;
        private CoverPoint occupiedCover;
        private CapsuleCollider body;
        private Vector3 rigRest, capsuleRest;
        private double nextTargetSearch, peekUntil, threatUntil;
        private bool reloadRequested, peeking;
        private System.Action<DamageEvent> damageHandler;

        public WeaponController Weapon { get; private set; }
        public bool FireAtWill { get; private set; }
        public CoverPoint OccupiedCover => occupiedCover;
        public bool IsPeeking => peeking;

        private void InitializeCombat()
        {
            TryGetComponent(out WeaponController weapon);
            Weapon = weapon;
            if (weapon == null) return;
            body = GetComponent<CapsuleCollider>();
            rigRest = animator.transform.localPosition;
            capsuleRest = body.center;
            focusOrders = new FocusOrder[QueueCapacity + 1];
            for (int i = 0; i < focusOrders.Length; i++) focusOrders[i] = new FocusOrder(this);
        }

        private void OnEnable()
        {
            damageHandler ??= RememberAttacker;
            // Keep the subscription through disable/death so Delegate.Remove cannot allocate inside a shot.
            // Rebind once on enable: this also handles EventBus reset with Domain Reload disabled.
            EventBus.DamageApplied -= damageHandler;
            EventBus.DamageApplied += damageHandler;
        }

        private void RememberAttacker(DamageEvent value)
        {
            if (!isActiveAndEnabled || Vitality == null || !Vitality.IsAlive
                || value.Target != gameObject || value.Source == null || value.Source.layer != 11) return;
            if (value.Source.TryGetComponent(out threat)) threatUntil = Time.timeAsDouble + 8d;
        }

        public void ToggleFireRule()
        {
            if (!CanReceiveOrders || Weapon == null) return;
            FireAtWill = !FireAtWill;
            autoTarget = null;
            nextTargetSearch = 0d;
        }

        public void RequestReload()
        {
            if (CanReceiveOrders && Weapon != null) reloadRequested = true;
        }

        public bool TryFocusFire(Health target, bool enqueue = false)
        {
            if (!CanReceiveOrders || Weapon == null || target == null || !target.IsAlive || target.gameObject.layer != 11)
                return false;
            foreach (FocusOrder order in focusOrders)
            {
                if (!order.TryPrepare(target)) continue;
                bool accepted = enqueue ? commands.TryEnqueue(order) : commands.TryReplace(order);
                if (!accepted) { order.Dispose(); return false; }
                EndColumnFollow();
                previewDirty = true;
                RefreshPlan();
                return true;
            }
            return false;
        }

        public bool TryTakeCover(CoverPoint point, bool enqueue = false)
            => point != null && point.IsAvailable(this) && TryMoveTo(point.Position, enqueue, false, point);

        internal void AdoptCover(CoverPoint point) => occupiedCover = point;

        internal void LeaveCover()
        {
            if (occupiedCover != null) occupiedCover.Release(this);
            occupiedCover = null;
            EndPeek();
        }

        private void EndPeek()
        {
            if (!peeking) return;
            peeking = false;
            animator.transform.localPosition = rigRest;
            body.center = capsuleRest;
        }

        private Vector3 ShotOrigin
        {
            get
            {
                if (occupiedCover != null) return occupiedCover.PeekOrigin;
                return (samplePoints[0].position + samplePoints[1].position) * 0.5f;
            }
        }

        private void TickCombat(double now)
        {
            if (occupiedCover != null && !occupiedCover.IsAvailable(this)) LeaveCover();
            if (peeking && (occupiedCover == null || now >= peekUntil)) EndPeek();
            if (Weapon == null) return;
            Weapon.Tick(now);
            if (reloadRequested)
            {
                reloadRequested = false;
                Weapon.RequestReload(now);
            }
            if (commands.Active is FocusOrder || !Weapon.CanSustainFire) return;

            Vector3 origin = ShotOrigin;
            if (now < threatUntil && CanShoot(threat, origin)) { Fire(threat, now, origin); return; }
            if (!FireAtWill) return;
            if (now >= nextTargetSearch)
            {
                nextTargetSearch = now + 0.2d;
                autoTarget = FindTarget(origin);
            }
            if (autoTarget != null) Fire(autoTarget, now, origin);
        }

        private Health FindTarget(Vector3 origin)
        {
            int count = Physics.OverlapSphereNonAlloc(origin, Weapon.MaxRange, combatCandidates, 1 << 11,
                QueryTriggerInteraction.Ignore);
            Health best = null;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider candidate = combatCandidates[i];
                combatCandidates[i] = null;
                if (candidate == null) continue;
                var target = candidate.GetComponentInParent<Health>();
                if (target == null || !target.IsAlive) continue;
                float next = (target.AimPoint - origin).sqrMagnitude;
                if (next >= distance || !CanShoot(target, origin)) continue;
                best = target;
                distance = next;
            }
            return best;
        }

        private bool CanShoot(Health target, Vector3 origin)
        {
            if (target == null || !target.isActiveAndEnabled || !target.IsAlive) return false;
            Vector3 aim = target.AimPoint;
            if (IsHolding)
            {
                Vector3 offset = aim - origin;
                offset.y = 0f;
                if (Vector3.Dot(HoldForward, offset.normalized) < 0.7071068f) return false;
            }
            return Weapon.HasLane(origin, aim, target);
        }

        internal bool TickFocusedFire(Health target, out bool finished)
        {
            finished = Weapon == null || !Weapon.CanSustainFire || target == null || !target.IsAlive;
            if (finished) return false;
            Vector3 origin = ShotOrigin;
            if (!Weapon.HasLane(origin, target.AimPoint, target)) return false;
            Fire(target, Time.timeAsDouble, origin);
            return true;
        }

        private void Fire(Health target, double now, Vector3 origin)
        {
            if (target == null || !target.IsAlive) return;
            float spread = occupiedCover != null ? 0.6f : Stance == OperatorStance.Crouch ? 0.7f : 1f;
            if (speed >= MovementThreshold) spread *= Stance == OperatorStance.Run ? 3f : 1.5f;
            if (IsHolding && profile.Role == OperatorRole.Tech) spread *= 0.85f;
            if (!Weapon.TryFire(now, origin, target.AimPoint, target, spread) || occupiedCover == null) return;
            if (!peeking)
            {
                Vector3 shift = transform.InverseTransformDirection(occupiedCover.SidePeek);
                animator.transform.localPosition = rigRest + shift
                    + (occupiedCover.Height == CoverHeight.Low ? Vector3.up * 0.32f : Vector3.zero);
                body.center = capsuleRest + shift;
                peeking = true;
            }
            peekUntil = now + 0.6d;
        }

        private void ResetCombat()
        {
            LeaveCover();
            if (Weapon != null) Weapon.CancelReload();
            reloadRequested = false;
            threat = autoTarget = null;
        }
    }
}
