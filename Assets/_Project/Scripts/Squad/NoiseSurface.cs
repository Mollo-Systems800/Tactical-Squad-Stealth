using UnityEngine;

namespace BlackoutProtocol.Squad
{
    public enum FootstepSurface : byte { Concrete, Grass, MetalOrGravel }

    [DisallowMultipleComponent]
    public sealed class NoiseSurface : MonoBehaviour
    {
        [SerializeField] private FootstepSurface surface;
        public FootstepSurface Surface => surface;
        public float Multiplier => surface == FootstepSurface.Grass ? 0.7f
            : surface == FootstepSurface.MetalOrGravel ? 1.4f : 1f;
    }
}
