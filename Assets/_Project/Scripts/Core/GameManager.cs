using UnityEngine;

namespace BlackoutProtocol.Core
{
    [DefaultExecutionOrder(-1100)]
    [DisallowMultipleComponent, RequireComponent(typeof(SceneLoader))]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public SceneLoader Scenes { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Scenes = GetComponent<SceneLoader>();
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
