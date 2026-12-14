using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BlackoutProtocol.Editor
{
    public static class Day14Builder
    {
        internal const string ArtFolder = "Assets/_Project/Art/M01";
        internal const string LogFolder = "Logs/Day14";
        private static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/10_M01_Systems.unity", Day12Builder.GeometryPath,
            Day12Builder.LightingPath, Day12Builder.GameplayPath, "Assets/_Project/Scenes/14_M01_Audio.unity"
        };
        private static SceneSetup[] bakeSetup;
        private static bool waitingForOcclusion;

        [MenuItem("Tools/Blackout Protocol/Day 14/Integrate Art and Lighting")]
        public static void Generate()
        {
            WorkInMission(() =>
            {
                EnsureArtFolder();
                MissionArtPass.Apply(SceneManager.GetSceneAt(1), SceneManager.GetSceneAt(3));
                MissionNightLighting.Apply(SceneManager.GetSceneAt(0), SceneManager.GetSceneAt(2));
                ValidateOpenMission(false);
                SaveMission();
            });
        }

        [MenuItem("Tools/Blackout Protocol/Day 14/Bake Lightmaps and Occlusion")]
        public static void Bake()
        {
            CheckEditor();
            bakeSetup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                OpenMission();
                Directory.CreateDirectory(LogFolder);
                WriteBakeStatus("Lighting started.");
                waitingForOcclusion = false;
                Lightmapping.bakeCompleted += FinishLighting;
                Lightmapping.bakeCancelled += CancelLighting;
                if (!Lightmapping.BakeAsync()) throw new InvalidOperationException("Unity did not start the light bake.");
            }
            catch (Exception error)
            {
                EndBake("FAIL: " + error.Message);
                throw;
            }
        }

        [MenuItem("Tools/Blackout Protocol/Day 14/Validate Art and Bakes")]
        public static void Validate() => WorkInMission(() => ValidateOpenMission(true));

        private static void CancelLighting() => EndBake("Cancelled lighting bake.");

        private static void FinishLighting()
        {
            Lightmapping.bakeCompleted -= FinishLighting;
            Lightmapping.bakeCancelled -= CancelLighting;
            try
            {
                if (LightmapSettings.lightmaps.Length == 0 || LightmapSettings.lightProbes == null
                    || LightmapSettings.lightProbes.count == 0)
                    throw new InvalidOperationException("The light bake produced no lightmaps or probes.");
                SaveMission();
                WriteBakeStatus("Lighting saved. Occlusion started.");
                if (!StaticOcclusionCulling.GenerateInBackground())
                    throw new InvalidOperationException("Unity did not start the occlusion bake.");
                waitingForOcclusion = true;
                EditorApplication.update += FinishOcclusion;
            }
            catch (Exception error)
            {
                EndBake("FAIL: " + error.Message);
                Debug.LogException(error);
            }
        }

        private static void FinishOcclusion()
        {
            if (!waitingForOcclusion || StaticOcclusionCulling.isRunning) return;
            try
            {
                SaveMission();
                ValidateOpenMission(true);
                EndBake("PASS: baked lightmaps, light probes, reflection probes and shared M01 occlusion.");
            }
            catch (Exception error)
            {
                EndBake("FAIL: " + error.Message);
                Debug.LogException(error);
            }
        }

        private static void EndBake(string status)
        {
            Lightmapping.bakeCompleted -= FinishLighting;
            Lightmapping.bakeCancelled -= CancelLighting;
            EditorApplication.update -= FinishOcclusion;
            waitingForOcclusion = false;
            SceneSetup[] previous = bakeSetup;
            bakeSetup = null;
            WriteBakeStatus(status);
            if (previous?.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
        }

        private static void ValidateOpenMission(bool requireBakes)
        {
            Scene systems = SceneManager.GetSceneAt(0), geometry = SceneManager.GetSceneAt(1);
            Scene lighting = SceneManager.GetSceneAt(2), gameplay = SceneManager.GetSceneAt(3);
            var report = new StringBuilder();
            MissionArtPass.Validate(geometry, gameplay, report);
            MissionNightLighting.Validate(systems, lighting, requireBakes, report);
            if (requireBakes)
            {
                const string occlusionPath = "Assets/_Project/Scenes/10_M01_Systems/OcclusionCullingData.asset";
                Require(AssetDatabase.LoadMainAssetAtPath(occlusionPath) != null, "Shared occlusion asset is missing.");
                foreach (string scene in Scenes)
                    Require(Array.IndexOf(AssetDatabase.GetDependencies(scene, false), occlusionPath) >= 0,
                        "Shared occlusion is not serialized in " + scene);
                report.AppendLine($"Shared occlusion asset: {new FileInfo(occlusionPath).Length} bytes, referenced by all five scenes.");
            }
            report.AppendLine("PASS");
            Directory.CreateDirectory(LogFolder);
            File.WriteAllText(LogFolder + (requireBakes ? "/Validation.txt" : "/Setup.txt"), report.ToString());
        }

        private static void WorkInMission(Action work)
        {
            CheckEditor();
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            try { OpenMission(); work(); }
            finally { if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous); }
        }

        private static void CheckEditor()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && bakeSetup == null && !Lightmapping.isRunning
                && !StaticOcclusionCulling.isRunning, "Wait for Play Mode and pending bakes to finish.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                Require(!scene.isDirty && !string.IsNullOrEmpty(scene.path), "Save open scenes first.");
            }
        }

        private static void OpenMission()
        {
            Scene active = EditorSceneManager.OpenScene(Scenes[0], OpenSceneMode.Single);
            for (int i = 1; i < Scenes.Length; i++)
                EditorSceneManager.OpenScene(Scenes[i], OpenSceneMode.Additive);
            SceneManager.SetActiveScene(active);
        }

        private static void SaveMission()
        {
            if (!EditorSceneManager.SaveOpenScenes()) throw new IOException("Unity could not save the M01 scenes.");
            AssetDatabase.SaveAssets();
        }

        private static void WriteBakeStatus(string status)
        {
            Directory.CreateDirectory(LogFolder);
            File.WriteAllText(LogFolder + "/BakeStatus.txt", status + Environment.NewLine);
        }

        private static void EnsureArtFolder()
        {
            if (!AssetDatabase.IsValidFolder(ArtFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Art", "M01");
        }

        internal static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        internal static Material Material(string name, string shader)
        {
            string path = ArtFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader source = Shader.Find(shader);
            Require(source != null, "Shader missing: " + shader);
            material = new Material(source);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal static void SetGI(MeshRenderer renderer, bool lightmap, bool occluder = false)
        {
            GameObject obj = renderer.gameObject;
            GameObjectUtility.SetStaticEditorFlags(obj, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic
                | (occluder ? StaticEditorFlags.OccluderStatic : 0) | (lightmap ? StaticEditorFlags.ContributeGI : 0));
            renderer.receiveGI = lightmap ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes;
        }
    }
}
