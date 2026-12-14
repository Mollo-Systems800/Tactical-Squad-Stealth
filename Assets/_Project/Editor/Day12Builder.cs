using System;
using System.IO;
using BlackoutProtocol.Stealth;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Editor
{
    public static class Day12Builder
    {
        internal const string GeometryPath = "Assets/_Project/Scenes/11_M01_Geometry.unity";
        internal const string GameplayPath = "Assets/_Project/Scenes/13_M01_Gameplay.unity";
        internal const string LightingPath = "Assets/_Project/Scenes/12_M01_Lighting.unity";
        internal const string GeometryName = "M01_Blockout_D12", AnchorsName = "M01_Anchors_D12", PoolsName = "M01_LightPlan_D12";
        private const string ArtFolder = "Assets/_Project/Art/Greybox/M01";

        [MenuItem("Tools/Blackout Protocol/Day 12/Integrate Mission Blockout")]
        public static void Generate()
        {
            WithMissionScenes((geometryScene, gameplayScene, lightScene) =>
            {
                EnsureFolder();
                Transform geometry = ReplaceOwnedChild(FindRoot(geometryScene, "Geometry_Root"), GeometryName);
                Transform anchors = ReplaceOwnedChild(FindRoot(gameplayScene, "Gameplay_Root"), AnchorsName);
                Transform lights = ReplaceOwnedChild(FindRoot(lightScene, "Lighting_Root"), PoolsName);
                var layout = new MissionBlockoutLayout(geometry, anchors, lights);
                layout.Generate();
                layout.AddRestrictedVolumes();
                Physics.SyncTransforms();
                Bake(geometry, "Operator");
                Bake(geometry, "Guard");
                MissionBlockoutValidation.GenerateBlindSpots(anchors);
                Save(geometryScene);
                Save(gameplayScene);
                Save(lightScene);
                AssetDatabase.SaveAssets();
                MissionBlockoutValidation.Validate(geometry, anchors, lights);
            });
        }

        [MenuItem("Tools/Blackout Protocol/Day 12/Validate Mission Blockout")]
        public static void Validate()
            => WithMissionScenes((geometry, gameplay, lighting) => MissionBlockoutValidation.Validate(
                RequireChild(FindRoot(geometry, "Geometry_Root"), GeometryName),
                RequireChild(FindRoot(gameplay, "Gameplay_Root"), AnchorsName),
                RequireChild(FindRoot(lighting, "Lighting_Root"), PoolsName)));

        [MenuItem("Tools/Blackout Protocol/Day 12/Open Blockout Scenes")]
        public static void OpenBlockout()
        {
            EnsureEditorScenesClean();
            OpenMissionScenes();
            SceneView sceneView = SceneView.lastActiveSceneView;
            if (sceneView != null)
            {
                sceneView.LookAt(Vector3.zero, Quaternion.Euler(90f, 0f, 0f), 100f, true);
                sceneView.Repaint();
            }
        }

        private static void WithMissionScenes(Action<Scene, Scene, Scene> action)
        {
            EnsureEditorScenesClean();
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scenes = OpenMissionScenes();
                action(scenes.geometry, scenes.gameplay, scenes.lighting);
            }
            finally { if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        private static void EnsureEditorScenesClean()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty || string.IsNullOrEmpty(scene.path))
                    throw new InvalidOperationException("Save all open scenes before loading the mission blockout.");
            }
        }

        private static (Scene geometry, Scene gameplay, Scene lighting) OpenMissionScenes()
        {
            Scene geometry = EditorSceneManager.OpenScene(GeometryPath, OpenSceneMode.Single);
            Scene gameplay = EditorSceneManager.OpenScene(GameplayPath, OpenSceneMode.Additive);
            Scene lighting = EditorSceneManager.OpenScene(LightingPath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(geometry);
            return (geometry, gameplay, lighting);
        }

        private static void Bake(Transform root, string agentName)
        {
            var surface = root.gameObject.AddComponent<NavMeshSurface>();
            surface.agentTypeID = AgentId(agentName);
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1 << 8;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.05f;
            surface.BuildNavMesh();
            if (surface.navMeshData == null) throw new InvalidOperationException("Bake failed for " + agentName);
            Day1Builder.PersistNavMesh(surface, "M01_" + agentName);
        }

        internal static int AgentId(string name)
        {
            for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
            {
                int id = NavMesh.GetSettingsByIndex(i).agentTypeID;
                if (NavMesh.GetSettingsNameFromID(id) == name) return id;
            }
            throw new InvalidOperationException("Missing NavMesh agent type " + name);
        }

        internal static Material LayoutMaterial(string name, Color color)
        {
            string path = ArtFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) throw new InvalidOperationException("The URP Unlit shader is unavailable.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Mesh PersistGrid(Mesh mesh)
        {
            const string path = ArtFolder + "/M01_Grid2m.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(mesh);
            return saved;
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(ArtFolder)) AssetDatabase.CreateFolder("Assets/_Project/Art/Greybox", "M01");
        }

        private static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + scene.path);
        }

        private static Transform FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root.transform;
            throw new InvalidOperationException("Missing scene root " + name);
        }

        private static Transform ReplaceOwnedChild(Transform parent, string name)
        {
            Transform old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            return MissionBlockoutLayout.Group(parent, name, Vector3.zero);
        }

        private static Transform RequireChild(Transform parent, string name)
            => parent.Find(name) ?? throw new InvalidOperationException("Generate the mission blockout first.");
    }
}
