using BlackoutProtocol.Squad;
using TMPro;
using UnityEngine;

namespace BlackoutProtocol.UI
{
    public sealed class ThreatEdgeHud : MonoBehaviour
    {
        [SerializeField] private SquadManager squad;
        [SerializeField] private DetectionIndicator[] observers;
        [SerializeField] private TMP_Text[] arrows;

        public void BindObservers(DetectionIndicator[] value) => observers = value;

        private void LateUpdate()
        {
            Camera view = squad.ViewCamera;
            for (int i = 0; i < observers.Length; i++)
            {
                var observer = observers[i];
                TMP_Text arrow = arrows[i];
                if (observer == null || !observer.HasThreat) { SetVisible(arrow, false); continue; }
                Vector3 screen = view.WorldToViewportPoint(observer.transform.position);
                if (screen.z > 0f && screen.x >= 0f && screen.x <= 1f && screen.y >= 0f && screen.y <= 1f)
                { SetVisible(arrow, false); continue; }
                Vector2 delta = new Vector2(screen.x - 0.5f, screen.y - 0.5f);
                if (screen.z < 0f) delta = -delta;
                float longest = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
                if (longest < 0.001f) { SetVisible(arrow, false); continue; }
                Vector2 anchor = Vector2.one * 0.5f + delta * (0.455f / longest);
                RectTransform rect = arrow.rectTransform;
                rect.anchorMin = rect.anchorMax = anchor;
                rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                arrow.color = observer.ThreatColor;
                SetVisible(arrow, true);
            }
        }

        private static void SetVisible(TMP_Text text, bool visible)
        {
            if (text.gameObject.activeSelf != visible) text.gameObject.SetActive(visible);
        }
    }
}
