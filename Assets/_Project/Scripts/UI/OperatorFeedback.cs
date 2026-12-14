using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    public sealed class OperatorFeedback : MonoBehaviour
    {
        [SerializeField] private Operator owner;
        [SerializeField] private LineRenderer noiseRing;
        [SerializeField] private Canvas worldCanvas;
        [SerializeField] private TMP_Text lightIcon, damageLabel;
        [SerializeField] private Image healthFill;
        [SerializeField] private GameObject progressGroup;
        [SerializeField] private Image progressFill;
        [SerializeField] private Button cancelButton;
        private const int Segments = 64;
        private readonly Vector3[] circle = new Vector3[Segments];
        private readonly Vector3[] positions = new Vector3[Segments];
        private double noiseUntil, damageUntil, nextLightCheck;
        private int lastLight = -1;
        public bool IsShowingNoise => noiseRing.enabled;
        public bool IsShowingDamage => damageLabel.alpha > 0f;
        public bool IsShowingProgress => progressGroup.activeSelf;

        private void Awake()
        {
            for (int i = 0; i < circle.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / circle.Length;
                circle[i] = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            }
            noiseRing.positionCount = circle.Length;
            noiseRing.loop = true;
            damageLabel.gameObject.SetActive(true);
            damageLabel.SetText("-{0:0} PV", 99999f);
            damageLabel.ForceMeshUpdate(ignoreActiveState: true);
            damageLabel.alpha = 0f;
        }

        private void OnEnable()
        {
            EventBus.NoiseEmitted += OnNoise;
            EventBus.DamageApplied += OnDamage;
            EventBus.OperatorInteracted += OnInteraction;
            cancelButton.onClick.AddListener(Cancel);
        }

        private void Start()
        {
            worldCanvas.worldCamera = Camera.main;
            RefreshHealth();
        }

        private void OnDisable()
        {
            EventBus.NoiseEmitted -= OnNoise;
            EventBus.DamageApplied -= OnDamage;
            EventBus.OperatorInteracted -= OnInteraction;
            if (cancelButton != null) cancelButton.onClick.RemoveListener(Cancel);
            if (noiseRing != null) noiseRing.enabled = false;
            if (damageLabel != null) damageLabel.alpha = 0f;
            if (progressGroup != null) progressGroup.SetActive(false);
        }

        private void Update()
        {
            if (owner == null || noiseRing == null || damageLabel == null || lightIcon == null)
            {
                enabled = false;
                return;
            }
            double now = Time.timeAsDouble;
            if (noiseRing.enabled && (now >= noiseUntil || !owner.isActiveAndEnabled)) noiseRing.enabled = false;
            if (IsShowingDamage && Time.unscaledTimeAsDouble >= damageUntil)
                damageLabel.alpha = 0f;
            if (now < nextLightCheck) return;
            nextLightCheck = now + 0.2d;
            int light = !owner.isActiveAndEnabled ? 0 : owner.IsInDirectTacticalLight ? 4
                : owner.CurrentLightLevel < 0.25f ? 1 : owner.CurrentLightLevel < 0.6f ? 2 : 3;
            if (lastLight == light) return;
            lastLight = light;
            lightIcon.text = light switch { 1 => "SOMBRA", 2 => "PENUMBRA", 3 => "LUZ", 4 => "!  FOCO", _ => "" };
        }

        private void OnNoise(NoiseEvent value)
        {
            if (owner == null || noiseRing == null || value.Source != owner.gameObject
                || !owner.isActiveAndEnabled || value.Radius <= 0f) return;
            for (int i = 0; i < positions.Length; i++) positions[i] = circle[i] * value.Radius;
            noiseRing.SetPositions(positions);
            noiseUntil = Time.timeAsDouble + 0.75d;
            noiseRing.enabled = true;
        }

        private void OnDamage(DamageEvent value)
        {
            if (owner == null || damageLabel == null || value.Target != owner.gameObject) return;
            RefreshHealth();
            damageLabel.SetText("-{0:0} PV", value.Applied);
            damageUntil = Time.unscaledTimeAsDouble + 0.85d;
            damageLabel.alpha = 1f;
        }

        private void RefreshHealth()
        {
            if (owner == null || healthFill == null || owner.Vitality == null) return;
            healthFill.rectTransform.anchorMax = new Vector2(owner.Vitality.Remaining / owner.Vitality.Maximum, 1f);
        }

        private void OnInteraction(OperatorInteractionEvent value)
        {
            if (owner == null || progressGroup == null || progressFill == null
                || value.OperatorId != owner.Profile.Id || value.Phase == InteractionPhase.Queued
                || value.Phase == InteractionPhase.Rejected) return;
            bool visible = value.Phase == InteractionPhase.Started || value.Phase == InteractionPhase.Progress;
            progressGroup.SetActive(visible);
            progressFill.rectTransform.anchorMax = new Vector2(value.Progress * 0.8f, 1f);
        }

        private void Cancel() { if (owner != null) owner.HoldPosition(); }
    }
}
