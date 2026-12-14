using UnityEngine;

namespace BlackoutProtocol.Squad
{
    public sealed class SelectionVisual : MonoBehaviour
    {
        [SerializeField] private Renderer[] outlineRenderers;
        [SerializeField] private LineRenderer ring;
        public bool IsSelected { get; private set; }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            for (int i = 0; i < outlineRenderers.Length; i++) if (outlineRenderers[i] != null) outlineRenderers[i].enabled = selected;
            if (ring != null) ring.enabled = selected;
        }
    }
}
