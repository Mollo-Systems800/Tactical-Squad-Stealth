using System;
using System.Collections.Generic;
using BlackoutProtocol.Core;
using Unity.Profiling;
using UnityEngine;

namespace BlackoutProtocol.Stealth
{
    [DefaultExecutionOrder(-10), DisallowMultipleComponent]
    public sealed class LightingSampler : MonoBehaviour, ITacticalLightSample
    {
        public const double SamplePeriod = 0.2;
        internal static readonly List<LightZone> Zones = new List<LightZone>(32);
        internal static readonly List<TacticalLight> Lights = new List<TacticalLight>(16);
        private static readonly ProfilerMarker SampleMarker = new ProfilerMarker("Blackout.Lighting.Sample");

        [SerializeField, Range(0f, 1f)] private float ambientOutsideZones = 0.12f;
        private IDetectable target;
        private double nextSample;
        public bool HasSample { get; private set; }
        public float Level { get; private set; }
        public bool IsDirect { get; private set; }
        public int SampleCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            Zones.Clear();
            Lights.Clear();
        }

        private void Awake() => TryGetComponent(out target);
        private void OnEnable() => nextSample = Time.timeAsDouble;
        private void OnDisable() { HasSample = false; IsDirect = false; }

        private void Update()
        {
            double now = Time.timeAsDouble;
            if (Time.timeScale <= 0f || now < nextSample) return;
            nextSample += (Math.Floor((now - nextSample) / SamplePeriod) + 1d) * SamplePeriod;
            Capture();
        }

        internal void Capture()
        {
            using (SampleMarker.Auto())
            {
                Vector3 position = transform.position;
                float maximum = 0f;
                bool insideZone = false;
                for (int i = 0; i < Zones.Count; i++)
                {
                    LightZone zone = Zones[i];
                    if (!zone.Contains(position)) continue;
                    insideZone = true;
                    maximum = Mathf.Max(maximum, zone.Level);
                }
                if (!insideZone) maximum = ambientOutsideZones;

                Transform[] points = target?.SamplePoints;
                Vector3 litPoint = points != null && points.Length > 1 && points[1] != null
                    ? points[1].position : position;
                bool direct = false;
                for (int i = 0; i < Lights.Count; i++)
                {
                    maximum = Mathf.Max(maximum, Lights[i].SampleAt(litPoint, out bool inBeam));
                    direct |= inBeam;
                }

                Level = Mathf.Clamp01(maximum);
                IsDirect = direct;
                HasSample = true;
                SampleCount++;
            }
        }
    }
}
