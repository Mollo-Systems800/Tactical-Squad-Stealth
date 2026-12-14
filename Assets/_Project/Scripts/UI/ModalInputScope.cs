using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    [DisallowMultipleComponent]
    public sealed class ModalInputScope : MonoBehaviour
    {
        [SerializeField] private CanvasGroup[] background;
        [SerializeField] private Selectable initialSelection;
        private static ModalInputScope current;
        public static bool IsOpen => current != null;
        private ModalInputScope previous;
        private GameObject previousSelection;
        private bool[] previousInteractable;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCurrent() => current = null;

        private void Awake() => previousInteractable = new bool[background.Length];

        private void OnEnable()
        {
            previous = current;
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (current != null) current.RestoreBackground();
            current = this;
            BlockBackground();
            if (initialSelection != null) initialSelection.Select();
        }

        private void OnDisable()
        {
            if (current != this)
            {
                // An older dialog can close while its child dialog remains active.
                for (ModalInputScope scope = current; scope != null; scope = scope.previous)
                    if (scope.previous == this) { scope.previous = previous; break; }
                previous = null;
                return;
            }

            RestoreBackground();
            current = previous;
            previous = null;
            if (current != null) current.BlockBackground();
            var system = EventSystem.current;
            if (system == null) return;
            if (previousSelection != null && previousSelection.activeInHierarchy
                && previousSelection.TryGetComponent(out Selectable selectable) && selectable.IsInteractable())
                system.SetSelectedGameObject(previousSelection);
            else if (current != null && current.initialSelection != null) current.initialSelection.Select();
            else system.SetSelectedGameObject(null);
            previousSelection = null;
        }

        private void BlockBackground()
        {
            for (int i = 0; i < background.Length; i++)
            {
                CanvasGroup group = background[i];
                if (group == null) continue;
                previousInteractable[i] = group.interactable;
                group.interactable = false;
            }
        }

        private void RestoreBackground()
        {
            for (int i = 0; i < background.Length; i++)
                if (background[i] != null) background[i].interactable = previousInteractable[i];
        }
    }
}
