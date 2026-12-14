using BlackoutProtocol.Core;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlackoutProtocol.Stealth
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class VisionConeOverlay : MonoBehaviour
    {
        private const int CenterSegments = 14, SideSegments = 7;
        private const int VertexCount = CenterSegments + 2 * SideSegments + 6;
        private static readonly ProfilerMarker DrawMarker = new ProfilerMarker("Blackout.Vision.Overlay");
        private readonly Color32[] colors = new Color32[VertexCount];
        private IGuardStateSource guard;
        private DetectionMeter meter;
        private int usedVertices;
        private int colorState = -1;
        [SerializeField] private VisionSensor sensor;
        [SerializeField] private Renderer[] blindSpots;
        private readonly Vector3[] vertices = new Vector3[VertexCount];
        private readonly Vector3[] directions = new Vector3[VertexCount];
        private Mesh mesh;
        private MeshRenderer meshRenderer;
        private int renderedSample;
        private bool requestedVisible;
        private float renderedRange;

        public bool IsVisible => meshRenderer != null && meshRenderer.enabled;

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.enabled = false;
            if (sensor == null)
            {
                Debug.LogError("VisionConeOverlay requires a sensor.", this);
                enabled = false;
                return;
            }

            guard = sensor.GetComponent<IGuardStateSource>();
            meter = sensor.GetComponent<DetectionMeter>();
            bool camera = sensor.IsSecurityCamera;
            var indices = new int[(camera ? CenterSegments : CenterSegments + 2 * SideSegments) * 3];
            int vertex = 0, triangle = 0;
            if (camera) AddFan(-30f, 30f, VisionSensor.CameraRange, CenterSegments, indices, ref vertex, ref triangle);
            else
            {
                AddFan(-70f, -35f, VisionSensor.PeripheralRange, SideSegments, indices, ref vertex, ref triangle);
                AddFan(-35f, 35f, VisionSensor.FovealRange, CenterSegments, indices, ref vertex, ref triangle);
                AddFan(35f, 70f, VisionSensor.PeripheralRange, SideSegments, indices, ref vertex, ref triangle);
            }
            usedVertices = vertex;

            mesh = new Mesh { name = "Guard Vision Overlay" };
            mesh.MarkDynamic();
            mesh.SetVertices(vertices);
            RefreshColor();
            mesh.SetTriangles(indices, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(41f, 2f, 41f));
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private void AddFan(float start, float end, float range, int segments, int[] indices, ref int vertex, ref int triangle)
        {
            int center = vertex;
            vertex++;
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(start, end, i / (float)segments) * Mathf.Deg2Rad;
                directions[vertex] = new Vector3(Mathf.Sin(angle) * range, 0f, Mathf.Cos(angle) * range);
                vertex++;
                if (i == 0) continue;
                indices[triangle++] = center;
                indices[triangle++] = vertex - 2;
                indices[triangle++] = vertex - 1;
            }
        }

        public void SetVisible(bool visible)
        {
            requestedVisible = visible;
            if (mesh == null) return;
            SetRenderersVisible(visible && isActiveAndEnabled && sensor.isActiveAndEnabled);
            if (meshRenderer.enabled) Rebuild();
        }

        private void OnEnable() => SetVisible(requestedVisible);

        private void LateUpdate()
        {
            if (!requestedVisible) return;
            if (!sensor.isActiveAndEnabled)
            {
                if (meshRenderer.enabled) SetRenderersVisible(false);
                return;
            }
            if (!meshRenderer.enabled || renderedSample != sensor.SampleCount || renderedRange != sensor.EffectiveRangeMultiplier) Rebuild();
            RefreshColor();
            if (!meshRenderer.enabled) SetRenderersVisible(true);
        }

        private void OnDisable()
        {
            if (meshRenderer != null) SetRenderersVisible(false);
        }

        private void SetRenderersVisible(bool visible)
        {
            meshRenderer.enabled = visible;
            if (blindSpots == null) return;
            foreach (Renderer marker in blindSpots)
                if (marker != null) marker.enabled = visible;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        private void RefreshColor()
        {
            int state = guard != null ? (int)guard.State : 4 + (int)(meter?.Presentation.Stage ?? DetectionStage.Hidden);
            if (colorState == state) return;
            colorState = state;
            Color32 color = state switch
            {
                0 => new Color32(70, 226, 136, 105),
                1 => new Color32(255, 214, 72, 115),
                2 => new Color32(255, 143, 57, 125),
                3 => new Color32(255, 68, 68, 137),
                6 => new Color32(255, 214, 72, 115),
                7 => new Color32(255, 143, 57, 125),
                _ => new Color32(65, 198, 236, 100)
            };
            for (int i = 0; i < usedVertices; i++)
            {
                bool peripheral = !sensor.IsSecurityCamera && (i < SideSegments + 2 || i >= SideSegments + CenterSegments + 4);
                colors[i] = peripheral ? new Color32(color.r, color.g, color.b, (byte)(color.a * 0.60f)) : color;
            }
            mesh.SetColors(colors);
        }

        private void Rebuild()
        {
            using (DrawMarker.Auto())
            {
                Vector3 eye = sensor.EyePosition;
                Quaternion rotation = transform.rotation;
                float rangeMultiplier = sensor.EffectiveRangeMultiplier;
                for (int i = 0; i < usedVertices; i++)
                {
                    Vector3 offset = directions[i] * rangeMultiplier;
                    float range = offset.magnitude;
                    if (range > 0f)
                    {
                        float visible = sensor.ClipRay(eye, rotation * (offset / range), range);
                        offset *= visible / range;
                    }
                    vertices[i] = offset + Vector3.up * 0.07f;
                }
                mesh.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
                if (renderedRange != rangeMultiplier)
                {
                    float extent = 2f * VisionSensor.FovealRange * rangeMultiplier + 1f;
                    mesh.bounds = new Bounds(Vector3.zero, new Vector3(extent, 2f, extent));
                }
                renderedRange = rangeMultiplier;
                renderedSample = sensor.SampleCount;
            }
        }
    }
}
