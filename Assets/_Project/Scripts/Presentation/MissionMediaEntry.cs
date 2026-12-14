using BlackoutProtocol.Core;
using UnityEngine;

namespace BlackoutProtocol.Presentation
{
    [DisallowMultipleComponent]
    public sealed class MissionMediaEntry : MonoBehaviour
    {
        [SerializeField] private SceneSet mission;
        [SerializeField] private GameObject content;

        private void OnEnable() => EventBus.SceneTransitioned += OnTransition;
        private void OnDisable() => EventBus.SceneTransitioned -= OnTransition;

        private void OnTransition(SceneTransitionEvent value)
        {
            if (value.Destination == mission && value.Phase == SceneTransitionPhase.Completed)
                content.SetActive(true);
        }
    }
}
