using BlackoutProtocol.Core;
using UnityEngine;

namespace BlackoutProtocol.Stealth
{
    [DisallowMultipleComponent]
    public sealed class AlertManager : MonoBehaviour
    {
        private double expiresAt;
        private float decayMultiplier = 1f;
        public void ConfigureDifficulty(DifficultyProfile profile) => decayMultiplier = profile != null ? profile.AlertDecay : 1f;
        public AlertLevel Level { get; private set; }
        public bool IsLocked { get; private set; }
        public float Remaining => Level == AlertLevel.Infiltration || IsLocked ? 0f
            : Mathf.Max(0f, (float)(expiresAt - Time.timeAsDouble));

        private void OnEnable()
        {
            EventBus.GuardStateChanged += OnGuardState;
            EventBus.GuardHeardNoise += OnHeard;
            EventBus.GuardContact += OnContact;
            EventBus.AlertStimulated += OnStimulus;
        }

        private void OnDisable()
        {
            EventBus.GuardStateChanged -= OnGuardState;
            EventBus.GuardHeardNoise -= OnHeard;
            EventBus.GuardContact -= OnContact;
            EventBus.AlertStimulated -= OnStimulus;
        }

        private void Update()
        {
            if (Time.timeScale > 0f) Advance(Time.timeAsDouble);
        }

        private void Advance(double now)
        {
            if (IsLocked || Level == AlertLevel.Infiltration || now < expiresAt) return;
            SetLevel((AlertLevel)((int)Level - 1), AlertCause.Decay, default, now);
        }

        private void OnGuardState(GuardStateChangedEvent value)
        {
            if (value.Cause == GuardTransitionCause.Evidence)
            {
                Raise(AlertLevel.Search, AlertCause.Evidence, value.Position);
                return;
            }
            if (value.Current == GuardState.Suspicion) Raise(AlertLevel.Suspicion, AlertCause.Investigation, value.Position);
            if (value.Current == GuardState.Search && value.Cause == GuardTransitionCause.RepeatedStimulus)
                Raise(AlertLevel.Search, AlertCause.Investigation, value.Position);
        }

        private void OnHeard(GuardHeardNoiseEvent value)
        {
            bool loudShot = value.Noise.Type == NoiseType.Gunshot && value.Noise.Radius >= 35f;
            Raise(loudShot ? AlertLevel.Search : AlertLevel.Suspicion,
                loudShot ? AlertCause.Gunfire : AlertCause.Noise, value.Noise.Position);
        }

        private void OnContact(GuardContactEvent value)
            => Raise(AlertLevel.Combat, AlertCause.VisualContact, value.Position);

        private void OnStimulus(AlertStimulus value)
        {
            if (Time.timeScale <= 0f) return;
            if (value.Cause == AlertCause.Alarm)
            {
                if (IsLocked) return;
                IsLocked = true;
                SetLevel(AlertLevel.Combat, AlertCause.Alarm, value.Position, Time.timeAsDouble);
            }
            else if (value.Cause == AlertCause.CameraContact || value.Cause == AlertCause.Evidence || value.Cause == AlertCause.Gunfire)
                Raise(AlertLevel.Search, value.Cause, value.Position);
        }

        private void Raise(AlertLevel level, AlertCause cause, Vector3 position)
        {
            if (IsLocked || Time.timeScale <= 0f || level < Level) return;
            double now = Time.timeAsDouble;
            if (level == Level) expiresAt = now + Duration(level) / decayMultiplier;
            else SetLevel(level, cause, position, now);
        }

        private void SetLevel(AlertLevel level, AlertCause cause, Vector3 position, double now)
        {
            AlertLevel previous = Level;
            Level = level;
            expiresAt = now + Duration(level) / decayMultiplier;
            EventBus.Publish(new AlertChangedEvent(previous, level, cause, position, IsLocked));
        }

        private static float Duration(AlertLevel level) => level switch
        {
            AlertLevel.Suspicion => 30f,
            AlertLevel.Search => 60f,
            AlertLevel.Combat => 45f,
            _ => 0f
        };
    }
}
