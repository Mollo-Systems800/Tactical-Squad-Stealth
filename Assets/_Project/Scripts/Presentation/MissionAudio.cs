using BlackoutProtocol.Core;
using UnityEngine;

namespace BlackoutProtocol.Presentation
{
    [DisallowMultipleComponent]
    public sealed class MissionAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource[] voices, beds;
        [SerializeField] private AudioSource stinger;
        [SerializeField] private AudioClip[] steps, alerts, gunshots;
        [SerializeField] private AudioClip quietDoor, fastDoor, breach, body, impact;
        private Transform[] voicePositions;
        private float[] importance;
        private bool paused;
        private int stepVariation;
        public int SoundsPlayed { get; private set; }

        private void Awake()
        {
            voicePositions = new Transform[voices.Length];
            importance = new float[voices.Length];
            for (int i = 0; i < voices.Length; i++) voicePositions[i] = voices[i].transform;
        }

        private void OnEnable()
        {
            EventBus.StepSound += OnStep;
            EventBus.NoiseEmitted += OnNoise;
            EventBus.ShotFeedback += OnShot;
            EventBus.AlertChanged += OnAlert;
            EventBus.TacticalPauseChanged += OnPause;
            for (int i = 0; i < beds.Length; i++) beds[i].Play();
        }

        private void OnDisable()
        {
            EventBus.StepSound -= OnStep;
            EventBus.NoiseEmitted -= OnNoise;
            EventBus.ShotFeedback -= OnShot;
            EventBus.AlertChanged -= OnAlert;
            EventBus.TacticalPauseChanged -= OnPause;
            foreach (AudioSource source in beds) source.Stop();
            foreach (AudioSource source in voices) source.Stop();
            stinger.Stop();
            paused = false;
        }

        private void OnStep(StepSoundEvent value)
        {
            int index = (int)value.Surface * 3 + stepVariation;
            stepVariation = (stepVariation + 1) % 3;
            float gain = value.Stance switch
            {
                OperatorStance.Crouch => 0.24f,
                OperatorStance.Run => 0.70f,
                _ => 0.48f
            };
            Play(steps[index], value.Position, gain, 20f, 1f);
        }

        private void OnNoise(NoiseEvent value)
        {
            switch (value.Type)
            {
                case NoiseType.Door:
                    Play(value.Radius > 3f ? fastDoor : quietDoor, value.Position, 0.60f, 32f, 2f);
                    break;
                case NoiseType.Breach:
                    Play(breach, value.Position, 0.86f, 65f, 4f);
                    break;
                case NoiseType.Body:
                    Play(body, value.Position, 0.52f, 28f, 2f);
                    break;
            }
        }

        private void OnShot(ShotFeedbackEvent value)
        {
            int gun = value.NoiseRadius <= 14f ? 0 : value.NoiseRadius <= 35f ? 1 : 2;
            Play(gunshots[gun], value.Origin, gun == 0 ? 0.52f : 0.78f, gun == 0 ? 36f : 67f, 3f);
            if (value.Contact) Play(impact, value.Point, 0.36f, 29f, 1.5f);
        }

        private void OnAlert(AlertChangedEvent value)
        {
            if ((value.Current <= value.Previous && !value.Locked) || value.Current == AlertLevel.Infiltration) return;
            stinger.clip = alerts[(int)value.Current - 1];
            stinger.Play();
        }

        private void OnPause(TacticalPauseEvent value)
        {
            paused = value.Paused;
            foreach (AudioSource source in voices)
            {
                if (paused) source.Pause();
                else source.UnPause();
            }
        }

        private void Play(AudioClip clip, Vector3 point, float volume, float range, float rank)
        {
            if (paused || Time.timeScale <= 0f || clip == null) return;
            int slot = -1;
            float worst = float.PositiveInfinity;
            for (int i = 0; i < voices.Length; i++)
            {
                if (!voices[i].isPlaying) { slot = i; break; }
                if (importance[i] >= worst) continue;
                worst = importance[i];
                slot = i;
            }
            if (slot < 0 || worst > rank && voices[slot].isPlaying) return;
            AudioSource voice = voices[slot];
            voicePositions[slot].position = point;
            voice.volume = volume;
            voice.maxDistance = range;
            voice.clip = clip;
            voice.Play();
            importance[slot] = rank;
            SoundsPlayed++;
        }
    }
}
