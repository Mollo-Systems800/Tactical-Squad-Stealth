using BlackoutProtocol.Core;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BlackoutProtocol.Presentation
{
    [DisallowMultipleComponent]
    public sealed class MissionEffects : MonoBehaviour
    {
        private static readonly ProfilerMarker ClockMarker = new ProfilerMarker("Blackout.Presentation.ExpireEffects");
        [SerializeField] private ParticleSystem muzzle, sparks, debris;
        [SerializeField] private DecalProjector[] decals;
        private Transform[] decalPoses;
        private double[] decalDeadlines;
        private int decalSlot;
        public int ActiveDecals { get; private set; }
        public int RenderedShots { get; private set; }

        private void Awake()
        {
            decalPoses = new Transform[decals.Length];
            decalDeadlines = new double[decals.Length];
            for (int i = 0; i < decals.Length; i++) decalPoses[i] = decals[i].transform;
        }

        private void OnEnable() => EventBus.ShotFeedback += OnShot;

        private void OnDisable()
        {
            EventBus.ShotFeedback -= OnShot;
            for (int i = 0; i < decals.Length; i++) decals[i].enabled = false;
            ActiveDecals = 0;
            muzzle.Clear(true);
            sparks.Clear(true);
            debris.Clear(true);
        }

        private void Update()
        {
            if (ActiveDecals == 0 || Time.timeScale <= 0f) return;
            using var sample = ClockMarker.Auto();
            double now = Time.timeAsDouble;
            for (int i = 0; i < decals.Length; i++)
            {
                if (!decals[i].enabled || now < decalDeadlines[i]) continue;
                decals[i].enabled = false;
                ActiveDecals--;
            }
        }

        private void OnShot(ShotFeedbackEvent value)
        {
            if (Time.timeScale <= 0f) return;
            RenderedShots++;
            Vector3 muzzleOffset = value.Origin + value.Direction * 0.36f - Vector3.up * 0.14f;
            var flash = new ParticleSystem.EmitParams
            {
                position = muzzleOffset,
                velocity = value.Direction * 1.6f,
                startSize = value.NoiseRadius <= 14f ? 0.23f : 0.57f,
                startLifetime = 0.09f,
                startColor = new Color32(255, 203, 113, 255)
            };
            muzzle.Emit(flash, 1);
            if (!value.Contact) return;

            var particle = new ParticleSystem.EmitParams
            {
                position = value.Point + value.Normal * 0.04f,
                startSize = 0.08f,
                startLifetime = 0.25f,
                startColor = value.SolidSurface ? new Color32(255, 187, 92, 255) : new Color32(253, 155, 129, 210)
            };
            Vector3 tangent = Vector3.Cross(value.Normal, Vector3.up).normalized;
            if (tangent.sqrMagnitude < 0.01f) tangent = Vector3.right;
            for (int i = -2; i <= 2; i++)
            {
                particle.velocity = (value.Normal * 2.5f + tangent * i * 1.0f + Vector3.up * 1.25f);
                sparks.Emit(particle, 1);
            }
            if (!value.SolidSurface) return;
            particle.startSize = 0.13f;
            particle.startLifetime = 0.42f;
            particle.startColor = new Color32(148, 151, 152, 142);
            particle.velocity = value.Normal * 0.45f + Vector3.up * 0.6f;
            debris.Emit(particle, 2);

            if (decals.Length == 0) return;
            DecalProjector decal = decals[decalSlot];
            decalPoses[decalSlot].SetPositionAndRotation(value.Point, Quaternion.LookRotation(-value.Normal));
            decalDeadlines[decalSlot] = Time.timeAsDouble + 18d;
            if (!decal.enabled) { decal.enabled = true; ActiveDecals++; }
            decalSlot = (decalSlot + 1) % decals.Length;
        }
    }
}
