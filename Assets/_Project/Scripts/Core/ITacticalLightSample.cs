namespace BlackoutProtocol.Core
{
    public interface ITacticalLightSample
    {
        bool HasSample { get; }
        float Level { get; }
        bool IsDirect { get; }
    }

    // Optional extension. IDetectable's normalized light level remains unchanged.
    public interface IDirectLightDetectable
    {
        bool IsInDirectTacticalLight { get; }
    }
}
