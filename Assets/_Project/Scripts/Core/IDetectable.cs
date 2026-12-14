using UnityEngine;

namespace BlackoutProtocol.Core
{
    public interface IDetectable
    {
        Transform[] SamplePoints { get; }
        float[] SampleWeights { get; }
        float PostureMotionFactor { get; }
        float CurrentLightLevel { get; }
    }
}
