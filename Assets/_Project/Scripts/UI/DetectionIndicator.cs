using BlackoutProtocol.Core;
using BlackoutProtocol.Stealth;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    [DisallowMultipleComponent]
    public sealed class DetectionIndicator : MonoBehaviour
    {
        [SerializeField] private DetectionMeter meter;
        [SerializeField] private GameObject content;
        [SerializeField] private TMP_Text symbol;
        [SerializeField] private Image fill;
        private static readonly Color TrackingColor = new Color32(238, 222, 167, 255);
        private static readonly Color SuspicionColor = new Color32(255, 179, 64, 255);
        private static readonly Color ConfirmedColor = new Color32(255, 90, 72, 255);
        private Camera viewCamera;
        private IGuardStateSource guard;
        private GuardState guardState;
        private bool neutralized;
        private DetectionStage shownStage;
        private CanvasGroup visibility;
        private RectTransform fillTransform;
        public bool HasThreat { get; private set; }
        public Color ThreatColor => symbol != null ? symbol.color : Color.white;

        private void Awake()
        {
            if (meter == null || content == null || symbol == null || fill == null)
            {
                Debug.LogError("DetectionIndicator requires its meter, symbol and fill.", this);
                enabled = false;
                return;
            }

            visibility = content.GetComponent<CanvasGroup>();
            if (visibility == null) visibility = content.AddComponent<CanvasGroup>();
            visibility.alpha = 0f;
            visibility.blocksRaycasts = visibility.interactable = false;
            fillTransform = fill.rectTransform;
            content.SetActive(true);
        }

        private void OnEnable()
        {
            shownStage = DetectionStage.Hidden;
            guard = meter.GetComponent<IGuardStateSource>();
            guardState = guard?.State ?? GuardState.Patrol;
            neutralized = guard?.IsNeutralized ?? false;
            EventBus.ObserverDetectionChanged += OnDetection;
            EventBus.GuardStateChanged += OnGuardState;
            EventBus.GuardNeutralized += OnNeutralized;
            Apply(meter.Presentation);
        }

        private void OnDisable()
        {
            EventBus.ObserverDetectionChanged -= OnDetection;
            EventBus.GuardStateChanged -= OnGuardState;
            EventBus.GuardNeutralized -= OnNeutralized;
            HasThreat = false;
            if (visibility != null) visibility.alpha = 0f;
        }

        private void OnDetection(ObserverDetectionEvent status)
        {
            if (meter != null && status.Observer == meter.gameObject) Apply(status);
        }

        private void OnGuardState(GuardStateChangedEvent status)
        {
            if (meter == null || status.Guard != meter.gameObject) return;
            guardState = status.Current;
            Apply(meter.Presentation);
        }

        private void OnNeutralized(GuardNeutralizedEvent status)
        {
            if (meter == null || status.Guard != meter.gameObject) return;
            neutralized = true;
            Apply(meter.Presentation);
        }

        private void Apply(ObserverDetectionEvent status)
        {
            DetectionStage stage = status.Stage;
            if (guardState == GuardState.Combat) stage = DetectionStage.Confirmed;
            else if ((guardState == GuardState.Suspicion || guardState == GuardState.Search) && stage < DetectionStage.Suspicious)
                stage = DetectionStage.Suspicious;
            bool visible = !neutralized && stage != DetectionStage.Hidden;
            if (HasThreat != visible)
            {
                HasThreat = visible;
                visibility.alpha = visible ? 1f : 0f;
            }
            if (!visible)
            {
                shownStage = DetectionStage.Hidden;
                return;
            }
            if (shownStage != stage)
            {
                shownStage = stage;
                symbol.text = shownStage == DetectionStage.Confirmed ? "!" : "?";
                Color color = shownStage == DetectionStage.Confirmed ? ConfirmedColor
                    : shownStage == DetectionStage.Suspicious ? SuspicionColor : TrackingColor;
                symbol.color = fill.color = color;
            }
            fillTransform.localScale = new Vector3(status.Value / DetectionMath.ConfirmationThreshold, 1f, 1f);
        }

        private void LateUpdate()
        {
            if (!HasThreat) return;
            if (viewCamera == null || !viewCamera.isActiveAndEnabled) viewCamera = Camera.main;
            if (viewCamera != null) transform.rotation = viewCamera.transform.rotation;
        }
    }
}
