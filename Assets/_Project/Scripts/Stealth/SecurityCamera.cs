using BlackoutProtocol.Core;
using UnityEngine;

namespace BlackoutProtocol.Stealth
{
    [DefaultExecutionOrder(-10), DisallowMultipleComponent, RequireComponent(typeof(VisionSensor), typeof(DetectionMeter))]
    public sealed class SecurityCamera : MonoBehaviour
    {
        public const float SweepHalfAngle = 45f, SweepPeriod = 6f;
        private VisionSensor vision;
        private DetectionMeter meter;
        private Transform pivot;
        private Quaternion facing;
        private double sweepStarted;
        public bool IsShutdown { get; private set; }
        public Vector3 LastContact { get; private set; }

        private void Awake()
        {
            vision = GetComponent<VisionSensor>();
            meter = GetComponent<DetectionMeter>();
            pivot = transform;
            facing = pivot.localRotation;
        }

        private void OnEnable()
        {
            sweepStarted = Time.timeAsDouble;
            EventBus.DetectionChanged += OnDetection;
        }

        private void OnDisable() => EventBus.DetectionChanged -= OnDetection;

        private void Update()
        {
            if (IsShutdown || Time.timeScale <= 0f) return;
            float phase = (float)((Time.timeAsDouble - sweepStarted) % SweepPeriod) / SweepPeriod;
            pivot.localRotation = facing * Quaternion.Euler(0f, SweepHalfAngle * Mathf.Sin(phase * Mathf.PI * 2f), 0f);
        }

        private void OnDetection(DetectionChangedEvent value)
        {
            if (IsShutdown || !isActiveAndEnabled || Time.timeScale <= 0f || value.Observer != gameObject
                || !value.Visible || value.Stage != DetectionStage.Confirmed || value.PreviousStage == DetectionStage.Confirmed
                || value.Target == null) return;
            LastContact = value.Target.transform.position;
            EventBus.Publish(new AlertStimulus(AlertCause.CameraContact, LastContact));
        }

        public void Shutdown()
        {
            if (IsShutdown) return;
            IsShutdown = true;
            vision.enabled = false;
            meter.enabled = false;
            enabled = false;
        }
    }
}
