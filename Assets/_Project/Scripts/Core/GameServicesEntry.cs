using UnityEngine;

namespace BlackoutProtocol.Core
{
    // Supports both Bootstrap and opening a standalone development scene directly.
    [DefaultExecutionOrder(-1000)]
    public sealed class GameServicesEntry : MonoBehaviour
    {
        [SerializeField] private GameManager servicesPrefab;
        [SerializeField] private SceneSet initialDestination;

        private void Awake()
        {
            if (GameManager.Instance == null)
            {
                if (servicesPrefab == null) { Debug.LogError("Missing game services prefab.", this); enabled = false; return; }
                Instantiate(servicesPrefab);
            }
        }

        private void Start()
        {
            if (initialDestination != null) GameManager.Instance.Scenes.TryLoad(initialDestination);
        }
    }
}
