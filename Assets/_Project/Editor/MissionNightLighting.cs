using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static BlackoutProtocol.Editor.Day14Builder;

namespace BlackoutProtocol.Editor
{
    internal static class MissionNightLighting
    {
        internal const string RootName = "M01_NightLighting_D14";

        internal static void Apply(Scene systems, Scene lighting)
        {
            Transform parent = Day13Builder.Find(lighting, "Lighting_Root");
            Day13Builder.Delete(parent.Find(RootName));
            Transform root = Day13Builder.Child(parent, RootName, Vector3.zero);
            foreach (Light light in parent.Find("M01_Lighting_D13").GetComponentsInChildren<Light>())
            {
                if (light.type == LightType.Directional)
                {
                    light.lightmapBakeType = LightmapBakeType.Realtime;
                    light.intensity = 1.18f;
                }
                else if (light.useColorTemperature)
                {
                    light.lightmapBakeType = LightmapBakeType.Mixed;
                    light.shadows = LightShadows.Soft;
                    light.shadowStrength = 0.8f;
                    light.intensity = 105f;
                }
                else
                {
                    light.lightmapBakeType = LightmapBakeType.Baked;
                    light.intensity = light.name == "E_ControlRoom" ? 42f : 34f;
                    light.shadows = LightShadows.Soft;
                }
            }

            AddProbes(root);
            AddReflection(root, "Container yard", new Vector3(-2f, 2.8f, -7.5f), new Vector3(50f, 10f, 26f), false);
            AddReflection(root, "Security", new Vector3(31f, 2.4f, 3f), new Vector3(10f, 5f, 9f), true);
            var volume = root.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = Profile();

            Camera camera = Day2Builder.ComponentsInScene<Camera>(systems)[0];
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.useOcclusionCulling = true;
            camera.clearFlags = CameraClearFlags.Skybox;
            EditorSceneManager.MarkSceneDirty(systems);

            SceneManager.SetActiveScene(systems);
            Lightmapping.lightingSettings = Settings();
            Material sky = Material("OvercastNight", "Skybox/Procedural");
            sky.SetFloat("_SunDisk", 0f);
            sky.SetFloat("_AtmosphereThickness", 0.82f);
            sky.SetColor("_SkyTint", new Color(0.17f, 0.24f, 0.39f));
            sky.SetColor("_GroundColor", new Color(0.08f, 0.10f, 0.14f));
            sky.SetFloat("_Exposure", 0.20f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.32f, 0.37f, 0.46f);
            RenderSettings.ambientEquatorColor = new Color(0.19f, 0.23f, 0.31f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.15f, 0.19f);
            RenderSettings.reflectionIntensity = 0.32f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.065f, 0.085f, 0.13f);
            RenderSettings.fogStartDistance = 48f;
            RenderSettings.fogEndDistance = 132f;
            EditorSceneManager.MarkSceneDirty(lighting);
            EditorSceneManager.MarkSceneDirty(systems);
        }

        private static LightingSettings Settings()
        {
            const string path = ArtFolder + "/M01Lighting.lighting";
            var data = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (data == null)
            {
                data = new LightingSettings();
                AssetDatabase.CreateAsset(data, path);
            }
            data.bakedGI = true;
            data.realtimeGI = false;
            data.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            data.mixedBakeMode = MixedLightingMode.Shadowmask;
            data.directionalityMode = LightmapsMode.CombinedDirectional;
            data.lightmapResolution = 7f;
            data.lightmapMaxSize = 1024;
            data.directSampleCount = 24;
            data.indirectSampleCount = 48;
            data.environmentSampleCount = 24;
            data.maxBounces = 2;
            data.ao = true;
            data.aoMaxDistance = 1.2f;
            data.aoExponentIndirect = 0.85f;
            data.aoExponentDirect = 0.15f;
            EditorUtility.SetDirty(data);
            return data;
        }

        private static VolumeProfile Profile()
        {
            const string path = ArtFolder + "/M01NightVolume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            Bloom bloom = Override<Bloom>(profile);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.23f);
            bloom.scatter.Override(0.59f);
            Vignette vignette = Override<Vignette>(profile);
            vignette.intensity.Override(0.25f);
            vignette.smoothness.Override(0.44f);
            vignette.color.Override(new Color(0.015f, 0.027f, 0.051f));
            ColorAdjustments grading = Override<ColorAdjustments>(profile);
            grading.postExposure.Override(0.38f);
            grading.contrast.Override(6f);
            grading.saturation.Override(-6f);
            grading.colorFilter.Override(new Color(0.91f, 0.97f, 1f));
            Override<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T Override<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>();
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(component);
            return component;
        }

        private static void AddProbes(Transform root)
        {
            var probes = new List<Vector3>(160);
            for (int z = -29; z <= 31; z += 10)
                for (int x = -40; x <= 40; x += 10)
                    AddPair(x, z);
            foreach (Vector2 point in new[]
            {
                new Vector2(-30f, 18f), new Vector2(-30f, 21f), new Vector2(-24f, 18f), new Vector2(-24f, 14f),
                new Vector2(19f, 12.7f), new Vector2(10.5f, 13f), new Vector2(-4.5f, 13.3f),
                new Vector2(29.5f, 0f), new Vector2(34.5f, 0f), new Vector2(31f, 4f),
                new Vector2(-21f, -7.5f), new Vector2(12f, -7.5f), new Vector2(24f, 30.5f)
            }) AddPair(point.x, point.y);
            Day13Builder.Child(root, "M01 baked light probes", Vector3.zero).gameObject.AddComponent<LightProbeGroup>()
                .probePositions = probes.ToArray();

            void AddPair(float x, float z)
            {
                foreach (float height in new[] { 0.65f, 2.55f })
                {
                    var point = new Vector3(x, height, z);
                    if (!Physics.CheckSphere(point, 0.23f, 1 << 8, QueryTriggerInteraction.Ignore) && !probes.Contains(point))
                        probes.Add(point);
                }
            }
        }

        private static void AddReflection(Transform root, string name, Vector3 position, Vector3 size, bool box)
        {
            var probe = Day13Builder.Child(root, name + " reflection", position).gameObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.resolution = 64;
            probe.hdr = true;
            probe.size = size;
            probe.boxProjection = box;
            probe.intensity = 0.55f;
            probe.cullingMask = (1 << 0) | (1 << 8) | (1 << 2);
            probe.blendDistance = 2f;
            probe.nearClipPlane = 0.12f;
            probe.farClipPlane = 75f;
        }

        internal static void Validate(Scene systems, Scene lighting, bool requireBakes, StringBuilder report)
        {
            Transform root = Day13Builder.Find(lighting, "Lighting_Root").Find(RootName);
            Require(root != null, "Mission night lighting is missing.");
            var reflections = root.GetComponentsInChildren<ReflectionProbe>();
            var probes = root.GetComponentInChildren<LightProbeGroup>();
            var volume = root.GetComponent<Volume>();
            Camera camera = Day2Builder.ComponentsInScene<Camera>(systems)[0];
            bool batcher = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp && urp.useSRPBatcher;
            Require(batcher && camera.useOcclusionCulling && camera.GetUniversalAdditionalCameraData().renderPostProcessing,
                "M01 camera needs URP post-processing, occlusion and the SRP Batcher.");
            Require(RenderSettings.fog && RenderSettings.skybox != null && volume.sharedProfile.components.Count == 4,
                "M01 fog, sky or grading profile is missing.");
            Require(probes.probePositions.Length >= 80 && reflections.Length == 2, "Probe coverage is incomplete.");
            int realtimeShadows = 0, mixed = 0, baked = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                foreach (Light light in Day2Builder.ComponentsInScene<Light>(SceneManager.GetSceneAt(i)))
                {
                    if (light.lightmapBakeType == LightmapBakeType.Baked) { baked++; continue; }
                    if (light.lightmapBakeType == LightmapBakeType.Mixed) mixed++;
                    if (light.shadows != LightShadows.None) realtimeShadows++;
                }
            Require(mixed == 2 && baked == 4 && realtimeShadows <= 3, "M01 light modes or dynamic shadow limit failed.");
            report.AppendLine($"URP post, fog and SRP Batcher enabled. Mixed: {mixed}, baked: {baked}, shadow-capable dynamic lights: {realtimeShadows}.");
            report.AppendLine($"Configured light probes: {probes.probePositions.Length}. Reflection probes: {reflections.Length}.");
            if (!requireBakes) return;
            Require(LightmapSettings.lightmaps.Length > 0 && LightmapSettings.lightProbes != null
                && LightmapSettings.lightProbes.count == probes.probePositions.Length, "Baked lightmaps or light probes are missing.");
            foreach (ReflectionProbe reflection in reflections)
                Require(reflection.bakedTexture != null, "Missing baked reflection: " + reflection.name);
            report.AppendLine($"Lightmaps: {LightmapSettings.lightmaps.Length}. Baked light probes: {LightmapSettings.lightProbes.count}.");
        }
    }
}
