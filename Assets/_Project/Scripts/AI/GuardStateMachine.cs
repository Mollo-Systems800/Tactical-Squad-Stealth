using BlackoutProtocol.Core;

namespace BlackoutProtocol.AI
{
    internal struct GuardStateMachine
    {
        public GuardState Current { get; private set; }

        public bool TryChange(GuardState next, GuardTransitionCause cause, out GuardState previous)
        {
            previous = Current;
            bool allowed = previous switch
            {
                GuardState.Patrol => next == GuardState.Suspicion || next == GuardState.Search || next == GuardState.Combat,
                GuardState.Suspicion => next == GuardState.Patrol || next == GuardState.Search || next == GuardState.Combat,
                GuardState.Search => next == GuardState.Patrol || next == GuardState.Combat
                    || (next == GuardState.Suspicion && cause == GuardTransitionCause.Breached),
                GuardState.Combat => next == GuardState.Search,
                _ => false
            };
            if (!allowed) return false;
            Current = next;
            return true;
        }
    }
}
