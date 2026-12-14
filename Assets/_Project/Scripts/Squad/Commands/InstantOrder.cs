using System;

namespace BlackoutProtocol.Squad.Commands
{
    // Planning orders update intent immediately, even while simulation time is zero.
    internal abstract class InstantOrder : ICommand
    {
        private bool rented;
        public CommandStatus Status { get; private set; }

        public bool TryPrepare()
        {
            if (rented) return false;
            rented = true;
            Status = CommandStatus.Ready;
            return true;
        }

        public void Begin()
        {
            if (!rented || Status != CommandStatus.Ready) return;
            Status = CommandStatus.Running;
            Status = Apply() ? CommandStatus.Succeeded : CommandStatus.Failed;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime > 0f && Status == CommandStatus.Ready) Begin();
        }

        public void Cancel(CommandCancelReason reason)
        {
            if (rented && (Status == CommandStatus.Ready || Status == CommandStatus.Running))
                Status = CommandStatus.Cancelled;
        }

        public void Dispose() => rented = false;
        protected abstract bool Apply();
    }

    internal sealed class HoldCommand : InstantOrder
    {
        private readonly Operator owner;
        public HoldCommand(Operator owner) => this.owner = owner;
        protected override bool Apply() => owner.ApplyHold();
    }

    internal sealed class StanceCommand : InstantOrder
    {
        private readonly Operator owner;
        public StanceCommand(Operator owner) => this.owner = owner;
        protected override bool Apply() => owner.ApplyCrouchToggle();
    }
}
