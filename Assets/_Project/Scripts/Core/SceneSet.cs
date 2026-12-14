using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlackoutProtocol.Core
{
    [CreateAssetMenu(menuName = "Blackout Protocol/Core/Scene Set")]
    public sealed class SceneSet : ScriptableObject
    {
        [SerializeField] private LoadSceneMode loadMode;
        [SerializeField] private string[] scenePaths;

        public LoadSceneMode LoadMode => loadMode;
        public int Count => scenePaths == null ? 0 : scenePaths.Length;
        public string this[int index] => scenePaths[index];

        public bool Validate(out string error)
        {
            if (Count == 0 || Count > SceneLoader.MaxScenesPerSet)
            {
                error = "A scene set needs between 1 and 8 scenes.";
                return false;
            }
            if (loadMode == LoadSceneMode.Single && Count != 1)
            {
                error = "Single scene sets must contain exactly one scene.";
                return false;
            }
            for (int i = 0; i < Count; i++)
            {
                if (string.IsNullOrWhiteSpace(scenePaths[i]) || !Application.CanStreamedLevelBeLoaded(scenePaths[i]))
                {
                    error = "Scene is absent from the enabled build list: " + scenePaths[i];
                    return false;
                }
                for (int j = 0; j < i; j++)
                {
                    if (scenePaths[i] == scenePaths[j])
                    {
                        error = "A scene occurs twice in a scene set: " + scenePaths[i];
                        return false;
                    }
                }
            }
            error = null;
            return true;
        }
    }
}
