namespace BlackoutProtocol.Squad
{
    // Owned by Squad because the public GDD contract depends on the concrete Operator.
    // Interaction implementations may reference Squad; Squad never references Interaction.
    public interface IInteractable
    {
        bool CanInteract(Operator op);
        float GetDuration(Operator op);
        void Begin(Operator op);
        void Complete(Operator op);
        void Cancel(Operator op);
    }
}
