using BlackoutProtocol.Core;
using UnityEngine;

namespace BlackoutProtocol.Stealth
{
    [DisallowMultipleComponent]
    public sealed class VisionOverlayController : MonoBehaviour
    {
        [SerializeField] private VisionConeOverlay[] overlays;
        public bool IsVisible { get; private set; }
        public void BindOverlays(VisionConeOverlay[] value) => overlays = value;

        private void OnEnable() => EventBus.VisionOverlayToggleRequested += OnToggleRequested;

        private void OnDisable()
        {
            EventBus.VisionOverlayToggleRequested -= OnToggleRequested;
            SetVisible(false);
        }

        private void OnToggleRequested() => SetVisible(!IsVisible);

        private void SetVisible(bool visible)
        {
            IsVisible = visible;
            if (overlays == null) return;
            foreach (VisionConeOverlay overlay in overlays)
                if (overlay != null) overlay.SetVisible(visible);
        }
    }
}
