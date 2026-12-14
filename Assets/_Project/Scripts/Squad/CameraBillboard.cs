using UnityEngine;

namespace BlackoutProtocol.Squad
{
    public sealed class CameraBillboard : MonoBehaviour
    {
        private Transform view;
        private void Start() { Camera camera = Camera.main; if (camera != null) view=camera.transform; }
        private void LateUpdate() { if (view != null) transform.rotation=view.rotation; }
    }
}
