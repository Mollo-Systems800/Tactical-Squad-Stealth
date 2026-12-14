using System.Collections.Generic;
using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Stealth;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Squad;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlackoutProtocol.UI
{
    [DisallowMultipleComponent]
    public sealed class MissionBootstrap : MonoBehaviour
    {
        [SerializeField] private SceneSet sceneSet;
        [SerializeField] private string gameplayPath;
        [SerializeField] private GameObject systems;
        [SerializeField] private SandboxObjectives objectives;
        [SerializeField] private MissionManager mission;
        [SerializeField] private ObjectivesHud objectivesHud;
        [SerializeField] private CombatHud combatHud;
        [SerializeField] private ThreatEdgeHud edgeHud;
        [SerializeField] private VisionOverlayController visionHud;
        [SerializeField] private DifficultyProfile normalDifficulty, hardDifficulty;
        private readonly List<GameObject> roots = new List<GameObject>(8);
        private Object[] acousticReferences;

        private void OnEnable() => EventBus.SceneTransitioned += OnTransition;
        private void OnDisable() => EventBus.SceneTransitioned -= OnTransition;

        private void OnTransition(SceneTransitionEvent value)
        {
            if (value.Destination != sceneSet || value.Phase != SceneTransitionPhase.Completed || systems.activeSelf) return;
            Scene gameplay = SceneManager.GetSceneByPath(gameplayPath);
            gameplay.GetRootGameObjects(roots);
            foreach (GameObject root in roots)
            {
                if (!root.TryGetComponent(out MissionGameplayBindings bindings)) continue;
                DifficultyProfile profile = GamePreferences.Difficulty == DifficultyLevel.Hard ? hardDifficulty : normalDifficulty;
                if (profile != null && !profile.IsValid) throw new System.InvalidOperationException("Invalid mission difficulty profile.");
                bindings.ConfigureDifficulty(profile);
                foreach (Health health in systems.GetComponentsInChildren<Health>(true))
                    if (health.GetComponent<Operator>() != null) health.ConfigureDifficulty(profile);
                foreach (AlertManager alert in systems.GetComponentsInChildren<AlertManager>(true)) alert.ConfigureDifficulty(profile);
                foreach (PlaytestRecorder recorder in systems.GetComponentsInChildren<PlaytestRecorder>(true)) recorder.ConfigureDifficulty(profile);
                bindings.Bind(objectives, mission, objectivesHud, combatHud, edgeHud, visionHud);
                if (LightmapSettings.lightProbes != null && LightmapSettings.lightProbes.count > 0)
                    LightProbes.Tetrahedralize();
                root.SetActive(true);
                systems.SetActive(true);
                Physics.SyncTransforms();
                WarmAcousticReferences();
                roots.Clear();
                return;
            }
            Debug.LogError("M01 gameplay scene is missing its population bindings.", this);
        }

        private void WarmAcousticReferences()
        {
            // Retain Unity's managed wrappers before the first hearing raycast touches these objects.
            Collider[] colliders = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include);
            Rigidbody[] bodies = Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include);
            acousticReferences = new Object[colliders.Length * 5 + bodies.Length];
            System.Array.Copy(bodies, 0, acousticReferences, colliders.Length * 5, bodies.Length);
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider collider = colliders[i];
                int slot = i * 5;
                acousticReferences[slot] = collider;
                acousticReferences[slot + 1] = collider.gameObject;
                acousticReferences[slot + 2] = collider.transform;
                acousticReferences[slot + 3] = collider.attachedRigidbody;
                acousticReferences[slot + 4] = collider.GetComponentInParent<AcousticObstacle>();
            }
        }
    }
}
