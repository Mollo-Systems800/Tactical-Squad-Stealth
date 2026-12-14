using UnityEngine;

namespace BlackoutProtocol.Squad
{
    // Followers target points on the leader's traversed trail, not offsets through walls.
    internal sealed class SquadColumn
    {
        private const float Spacing = 1.65f, SampleDistance = 0.20f, RetargetInterval = 0.20f;
        private readonly Operator[] roster;
        private readonly Vector3[] trail = new Vector3[128];
        private readonly Vector3[] previousTargets = new Vector3[3];
        private int newest, samples, targetsSet;
        private float untilRetarget;
        public int Leader { get; private set; } = -1;
        public int Members { get; private set; }

        public SquadColumn(Operator[] roster) => this.roster = roster;
        public bool Contains(int slot) => (Members & (1 << slot)) != 0;

        public void Start(int leader, int members)
        {
            if (Leader == leader && Members == members) return;
            Stop();
            Leader = leader;
            Members = members;
            newest = 0;
            samples = 1;
            targetsSet = 0;
            untilRetarget = 0f;
            trail[0] = roster[leader].transform.position;
            // Establish trailing slots for short moves when there is walkable ground behind
            // the departure direction. If a wall blocks that ground, use actual travel only.
            int rank = 0;
            for (int slot = 0; slot < roster.Length; slot++)
            {
                if (slot == leader || !Contains(slot)) continue;
                if (!roster[leader].TryGetColumnSeed(++rank * Spacing + 0.10f, out Vector3 seed)) break;
                trail[trail.Length - samples++] = seed;
            }
            for (int slot = 0; slot < roster.Length; slot++)
                if (slot != Leader && Contains(slot) && roster[slot] != null)
                    roster[slot].BeginColumnFollow(roster[leader].Stance);
        }

        public void Stop()
        {
            int members = Members, leader = Leader;
            Leader = -1;
            Members = 0;
            for (int slot = 0; slot < roster.Length; slot++)
                if (slot != leader && (members & (1 << slot)) != 0 && roster[slot] != null)
                    roster[slot].EndColumnFollow();
        }

        public void Tick(float dt)
        {
            if (Leader < 0) return;
            Operator leader = roster[Leader];
            if (leader == null || !leader.CanReceiveOrders || leader.IsHolding) { Stop(); return; }
            for (int slot = 0; slot < roster.Length; slot++)
                if (slot != Leader && Contains(slot) && (roster[slot] == null || !roster[slot].CanReceiveOrders || !roster[slot].IsFollowingColumn))
                { Stop(); return; }

            Vector3 current = leader.transform.position;
            float displacement = (trail[newest] - current).sqrMagnitude;
            // Discard trail across a warp rather than leading the squad across a discontinuity.
            float maximumDisplacement = Mathf.Max(1.5f, leader.Agent.speed * dt + 0.5f);
            if (displacement > maximumDisplacement * maximumDisplacement)
            { Stop(); return; }
            if (displacement >= SampleDistance * SampleDistance)
            {
                newest = (newest + 1) % trail.Length;
                trail[newest] = current;
                samples = Mathf.Min(samples + 1, trail.Length);
            }

            untilRetarget -= dt;
            if (untilRetarget > 0f) return;
            untilRetarget = RetargetInterval;
            int rank = 0;
            for (int slot = 0; slot < roster.Length; slot++)
            {
                if (slot == Leader || !Contains(slot)) continue;
                Operator follower = roster[slot];
                if (!TryGetTarget(current, ++rank * Spacing, out Vector3 target)) continue;
                int bit = 1 << slot;
                bool changed = (targetsSet & bit) == 0 || (previousTargets[slot] - target).sqrMagnitude > 0.11f * 0.11f;
                follower.SetColumnTarget(target, leader.Stance, changed);
                targetsSet |= bit;
                previousTargets[slot] = changed ? target : previousTargets[slot];
            }
        }

        private bool TryGetTarget(Vector3 current, float distance, out Vector3 target)
        {
            Vector3 newer = current;
            for (int i = 0; i < samples; i++)
            {
                Vector3 older = trail[(newest - i + trail.Length) % trail.Length];
                float segment = Vector3.Distance(newer, older);
                if (segment >= distance)
                {
                    target = Vector3.LerpUnclamped(newer, older, distance / segment);
                    return true;
                }
                distance -= segment;
                newer = older;
            }
            target = default;
            return false;
        }
    }
}
