using System;
using BlackoutProtocol.Core;
using BlackoutProtocol.Presentation;
using BlackoutProtocol.Squad.CameraSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static BlackoutProtocol.Editor.Day13Builder;

namespace BlackoutProtocol.Editor
{
    internal static class Day15Media
    {
        internal const string MediaRoot = "M01_Presentation_D15";
        private const string Effects = Root + "Art/Effects/";
        private const string Audio = Root + "Art/Audio/";
        private const string GlowShader = "Blackout/MissionGlow";

        internal static AudioMixer AuthorAudioMixer()
        {
            AudioMixer mixer = Day15Mixer.LoadOrCreate();
            const string path = Root + "Prefabs/Core/GameServices.prefab";
            GameObject prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var preferences = prefab.GetComponent<AudioPreferences>();
                if (preferences == null) preferences = prefab.AddComponent<AudioPreferences>();
                Set(preferences, "mixer", mixer);
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            return mixer;
        }

        internal static void Apply(Scene systems, Scene gameplay, Scene audio, AudioMixer mixer)
        {
            Transform parent = Find(audio, "Audio_Root");
            Delete(parent.Find(MediaRoot));
            Transform entry = Child(parent, MediaRoot, Vector3.zero);
            Transform content = Child(entry, "M01 audio and effects", Vector3.zero);
            content.gameObject.SetActive(false);
            SceneSet mission = Load<SceneSet>("Settings/Mission01.asset");
            var lifetime = entry.gameObject.AddComponent<MissionMediaEntry>();
            Set(lifetime, "mission", mission);
            Set(lifetime, "content", content.gameObject);

            CreateAudio(content, mixer);
            EnableDecals();
            Material glow = EffectMaterial("ShotGlow", Shader.Find(GlowShader));
            glow.SetTexture("_MainTex", ShapeTexture("GlowMask", Mask.Radial));
            Material beamMaterial = EffectMaterial("FlashlightGlow", Shader.Find(GlowShader));
            beamMaterial.SetTexture("_MainTex", ShapeTexture("BeamMask", Mask.Beam));
            Material decal = EffectMaterial("M01 Bullet Mark", AssetDatabase.LoadAssetAtPath<Shader>(
                "Packages/com.unity.render-pipelines.universal/Shaders/Decal.shadergraph"));
            decal.SetTexture("Base_Map", ShapeTexture("BulletMark", Mask.Impact));
            decal.SetFloat("Normal_Blend", 0f);
            EditorUtility.SetDirty(glow);
            EditorUtility.SetDirty(beamMaterial);
            EditorUtility.SetDirty(decal);
            CreateEffects(content, glow, decal);
            CreateBeams(Find(gameplay, PopulationName), beamMaterial);
            CreateListener(systems);
        }

        internal static AudioClip Clip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + name + ".wav");
            if (clip == null) throw new InvalidOperationException("Missing M01 audio clip " + name);
            return clip;
        }

        private static void CreateAudio(Transform root, AudioMixer mixer)
        {
            Transform audio = Child(root, "Spatial audio", Vector3.zero);
            var system = audio.gameObject.AddComponent<MissionAudio>();
            AudioMixerGroup sfx = Day15Mixer.Group(mixer, "SFX");
            AudioMixerGroup music = Day15Mixer.Group(mixer, "Music");
            AudioMixerGroup ui = Day15Mixer.Group(mixer, "UI");
            var voices = new AudioSource[20];
            for (int i = 0; i < voices.Length; i++)
                voices[i] = Source(Child(audio, "Voice " + (i + 1), Vector3.zero), sfx, true);
            var beds = new[]
            {
                Bed("Harbor wind", "HarborWind", new Vector3(-9f, 1f, -25f), sfx, 0.33f, 70f),
                Bed("East generator", "Generator", new Vector3(32f, 1.1f, 5f), sfx, 0.39f, 26f),
                Bed("Warehouse ventilation", "WarehouseHum", new Vector3(6f, 2f, 16f), sfx, 0.34f, 30f),
                Bed("Infiltration drone", "InfiltrationDrone", Vector3.zero, music, 0.45f, 0f)
            };
            var stinger = Source(Child(audio, "Alert stinger", Vector3.zero), ui, false);
            stinger.volume = 0.82f;
            var footsteps = new AudioClip[9];
            string[] family = { "StepConcrete", "StepGrass", "StepMetal" };
            for (int i = 0; i < footsteps.Length; i++) footsteps[i] = Clip(family[i / 3] + (i % 3 + 1));
            Day2RigFactory.SetObjects(system, "voices", voices);
            Day2RigFactory.SetObjects(system, "beds", beds);
            Day2RigFactory.SetObjects(system, "steps", footsteps);
            Day2RigFactory.SetObjects(system, "alerts", new[] { Clip("Alert1"), Clip("Alert2"), Clip("Alert3") });
            Day2RigFactory.SetObjects(system, "gunshots", new[] { Clip("GunSuppressed"), Clip("GunSMG"), Clip("GunCarbine") });
            Set(system, "stinger", stinger);
            Set(system, "quietDoor", Clip("DoorQuiet"));
            Set(system, "fastDoor", Clip("DoorFast"));
            Set(system, "breach", Clip("Breach"));
            Set(system, "impact", Clip("Impact"));
            Set(system, "body", Clip("Body"));

            AudioSource Bed(string name, string clip, Vector3 point, AudioMixerGroup group, float gain, float range)
            {
                AudioSource source = Source(Child(audio, name, point), group, range > 0f);
                source.clip = Clip(clip);
                source.loop = true;
                source.volume = gain;
                if (range > 0f) source.maxDistance = range;
                return source;
            }
        }

        internal static AudioSource Source(Transform root, AudioMixerGroup mixer, bool spatial)
        {
            var source = root.gameObject.AddComponent<AudioSource>();
            source.outputAudioMixerGroup = mixer;
            source.playOnAwake = false;
            source.spatialBlend = spatial ? 1f : 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 5f;
            source.maxDistance = 38f;
            source.dopplerLevel = 0f;
            source.reverbZoneMix = 0f;
            return source;
        }

        private static void CreateEffects(Transform root, Material glow, Material material)
        {
            Transform owner = Child(root, "Shot feedback", Vector3.zero);
            var effects = owner.gameObject.AddComponent<MissionEffects>();
            Set(effects, "muzzle", Particles(owner, "Muzzle flashes", glow, 64));
            Set(effects, "sparks", Particles(owner, "Impact sparks", glow, 160));
            Set(effects, "debris", Particles(owner, "Impact debris", glow, 80));
            var decals = new DecalProjector[18];
            for (int i = 0; i < decals.Length; i++)
            {
                var decal = Child(owner, "Impact decal " + (i + 1), Vector3.zero).gameObject.AddComponent<DecalProjector>();
                decal.material = material;
                decal.drawDistance = 75f;
                decal.fadeScale = 0.8f;
                decal.size = new Vector3(0.35f, 0.35f, 0.18f);
                decal.pivot = new Vector3(0f, 0f, 0.035f);
                decal.enabled = false;
                decals[i] = decal;
            }
            Day2RigFactory.SetObjects(effects, "decals", decals);

            foreach (Vector3 center in new[] { new Vector3(-20f, 1.8f, -7f), new Vector3(12f, 2.1f, -7f),
                new Vector3(5f, 2.1f, 15f), new Vector3(24f, 1.5f, 27f) })
            {
                ParticleSystem dust = Particles(Child(root, "Ambient dust", center), "Dust motes", glow, 36);
                var main = dust.main;
                main.playOnAwake = true;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(3.1f, 5.6f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.069f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.20f);
                main.startColor = new Color(0.686f, 0.769f, 0.824f, 0.294f);
                var shape = dust.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(7.5f, 2f, 7.5f);
                var emission = dust.emission;
                emission.rateOverTime = 5f;
            }
        }

        private static ParticleSystem Particles(Transform parent, string name, Material material, int capacity)
        {
            var particles = Child(parent, name, Vector3.zero).gameObject.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = capacity;
            var emission = particles.emission;
            emission.rateOverTime = 0f;
            var shape = particles.shape;
            shape.enabled = false;
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            return particles;
        }

        private static void CreateBeams(Transform population, Material material)
        {
            foreach (Light lamp in population.GetComponentsInChildren<Light>(true))
            {
                if (lamp.name != "Flashlight") continue;
                var beam = lamp.GetComponent<LineRenderer>();
                if (beam == null) beam = lamp.gameObject.AddComponent<LineRenderer>();
                beam.sharedMaterial = material;
                beam.useWorldSpace = false;
                beam.positionCount = 2;
                beam.SetPosition(0, Vector3.forward * 0.18f);
                beam.SetPosition(1, Vector3.forward);
                beam.startWidth = 0.08f;
                beam.endWidth = 3.1f;
                // The line's U coordinate spans the beam. Fade both sides of the ribbon in its texture.
                beam.startColor = new Color32(191, 222, 255, 57);
                beam.endColor = new Color32(191, 222, 255, 0);
                beam.shadowCastingMode = ShadowCastingMode.Off;
                beam.enabled = false;
                if (lamp.GetComponent<FlashlightBeam>() == null) lamp.gameObject.AddComponent<FlashlightBeam>();
            }
        }

        private static void CreateListener(Scene systems)
        {
            var squad = Day2Builder.ComponentsInScene<BlackoutProtocol.Squad.SquadManager>(systems)[0];
            var camera = Day2Builder.ComponentsInScene<TacticalCameraController>(systems)[0];
            Transform root = squad.transform.root;
            Delete(squad.transform.parent.Find("Tactical listener"));
            foreach (var old in root.GetComponentsInChildren<AudioListener>(true)) UnityEngine.Object.DestroyImmediate(old);
            Transform listener = Child(squad.transform.parent, "Tactical listener", Vector3.zero);
            var driver = listener.gameObject.AddComponent<TacticalAudioListener>();
            Set(driver, "cameraRig", camera);
        }

        private static void EnableDecals()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            foreach (ScriptableRendererFeature existing in renderer.rendererFeatures)
                if (existing is DecalRendererFeature) return;
            var feature = ScriptableObject.CreateInstance<DecalRendererFeature>();
            feature.name = "M01 Impact Decals";
            AssetDatabase.AddObjectToAsset(feature, renderer);
            var data = new SerializedObject(feature);
            var settings = data.FindProperty("m_Settings");
            settings.FindPropertyRelative("technique").intValue = 2;
            settings.FindPropertyRelative("maxDrawDistance").floatValue = 75f;
            data.ApplyModifiedPropertiesWithoutUndo();
            renderer.rendererFeatures.Add(feature);
            var rendererData = new SerializedObject(renderer);
            var map = rendererData.FindProperty("m_RendererFeatureMap");
            int slot = renderer.rendererFeatures.Count - 1;
            if (map.arraySize <= slot) map.arraySize = slot + 1;
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long fileId);
            map.GetArrayElementAtIndex(slot).longValue = fileId;
            rendererData.ApplyModifiedPropertiesWithoutUndo();
            feature.SetActive(true);
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);
        }

        private static Material EffectMaterial(string name, Shader shader)
        {
            string path = Effects + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            if (shader == null) throw new InvalidOperationException("Shader unavailable for " + name);
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private enum Mask { Radial, Beam, Impact }

        private static Texture2D ShapeTexture(string name, Mask mode)
        {
            string path = Effects + name + ".asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null) return texture;
            const int width = 64;
            texture = new Texture2D(width, width, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[width * width];
            for (int y = 0; y < width; y++)
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)(width - 1), v = y / (float)(width - 1);
                float radius = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
                float opacity = mode switch
                {
                    Mask.Beam => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v - 0.5f) * 2f), 1.9f) * (1f - u),
                    Mask.Impact => Mathf.Clamp01((0.76f - radius) * 3f) * (0.7f + 0.3f * Mathf.PerlinNoise(x * 0.42f, y * 0.42f)),
                    _ => Mathf.Pow(Mathf.Clamp01(1f - radius), 1.55f)
                };
                byte color = mode == Mask.Impact ? (byte)Mathf.Lerp(25f, 84f, radius) : (byte)255;
                pixels[y * width + x] = new Color32(color, color, color, (byte)(opacity * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(true);
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }
    }
}
