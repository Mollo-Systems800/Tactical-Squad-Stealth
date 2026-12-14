using BlackoutProtocol.Combat;

namespace BlackoutProtocol.Squad.Commands
{
    internal sealed class FocusOrder : ICommand
    {
        private readonly Operator owner;
        private Health target;
        private float blocked;
        private bool rented;
        public CommandStatus Status { get; private set; }

        public FocusOrder(Operator owner) => this.owner = owner;

        public bool TryPrepare(Health requested)
        {
            if (rented) return false;
            rented = true;
            target = requested;
            blocked = 0f;
            Status = CommandStatus.Ready;
            return true;
        }

        public void Begin() => Status = CommandStatus.Running;

        public void Tick(float deltaTime)
        {
            bool clear = owner.TickFocusedFire(target, out bool finished);
            if (finished) { Status = CommandStatus.Succeeded; return; }
            blocked = clear ? 0f : blocked + deltaTime;
            if (blocked >= 2f) Status = CommandStatus.Failed;
        }

        public void Cancel(CommandCancelReason reason) => Status = CommandStatus.Cancelled;
        public void Dispose() { target = null; rented = false; owner.InvalidatePreview(); }
    }
}
