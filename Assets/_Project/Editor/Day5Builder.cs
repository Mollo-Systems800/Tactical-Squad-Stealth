using System;
using System.IO;
using BlackoutProtocol.AI;
using BlackoutProtocol.Stealth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Editor
{
    public static class Day5Builder
    {
        private const int GuardLayer = 11;
        private const string GuardFolder = "Assets/_Project/Prefabs/AI";
        private const string GuardPrefab = GuardFolder + "/Guard.prefab";
        private const string SandboxRoot = "GuardPatrol_Day5";
        private const string InputPath = "Assets/_Project/Settings/BlackoutInput.inputactions";
        private const string LogFolder = "Logs/Day5";

        [MenuItem("Tools/Blackout Protocol/Day 5/Integrate guard patrol")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before authoring.");
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            if (scene.isLoaded && scene.isDirty) throw new InvalidOperationException("Save the sandbox before integration.");
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layer = tags.FindProperty("layers").GetArrayElementAtIndex(GuardLayer);
            if (!string.IsNullOrEmpty(layer.stringValue) && layer.stringValue != "Guards")
                throw new InvalidOperationException("Layer 11 is occupied.");
            layer.stringValue = "Guards";
            tags.ApplyModifiedPropertiesWithoutUndo();
            Day2Builder.ConfigureInput();
            if (!AssetDatabase.IsValidFolder(GuardFolder)) AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "AI");

            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                GameObject prefab = SaveGuardPrefab(scene);
                foreach (GameObject root in scene.GetRootGameObjects())
                    if (root.name == SandboxRoot) Object.DestroyImmediate(root);

                var group = new GameObject(SandboxRoot);
                SceneManager.MoveGameObjectToScene(group, scene);
                PatrolRoute route = CreateRoute(group.transform);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.SetParent(group.transform, false);
                Transform first = route.GetWaypoint(0).Marker;
                instance.transform.SetPositionAndRotation(first.position, first.rotation);
                var guard = instance.GetComponent<GuardController>();
                Day2RigFactory.SetObject(guard, "route", route);
                var sensor = new SerializedObject(instance.GetComponent<VisionSensor>());
                sensor.FindProperty("sensorId").intValue = 2;
                sensor.ApplyModifiedPropertiesWithoutUndo();

                var overlayController = group.AddComponent<VisionOverlayController>();
                Day2RigFactory.SetObjects(overlayController, "overlays",
                    new[] { instance.GetComponentInChildren<VisionConeOverlay>() });
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the guard patrol.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Tools/Blackout Protocol/Day 5/Validate patrol and vision")]
        public static void Validate()
        {
            Day4Builder.Validate();
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                GuardController[] guards = Day2Builder.ComponentsInScene<GuardController>(scene);
                if (guards.Length == 0 || Day2Builder.ComponentsInScene<VisionOverlayController>(scene).Length != 1)
                    throw new InvalidOperationException("The Day 5 sandbox must have a patrol and one overlay controller.");
                foreach (GuardController guard in guards)
                {
                    var agent = guard.GetComponent<NavMeshAgent>();
                    var sensor = new SerializedObject(guard.GetComponent<VisionSensor>());
                    if (agent.agentTypeID != Day1Builder.FindAgent("Guard") || !Mathf.Approximately(agent.speed, GuardController.PatrolSpeed)
                        || !Mathf.Approximately(agent.radius, 0.35f) || !Mathf.Approximately(agent.height, 1.8f)
                        || guard.gameObject.layer != GuardLayer || sensor.FindProperty("eye").objectReferenceValue == null
                        || sensor.FindProperty("targetMask").intValue != (1 << 9)
                        || sensor.FindProperty("occlusionMask").intValue != ((1 << 8) | (1 << 10))
                        || guard.GetComponentInChildren<VisionConeOverlay>() == null)
                        throw new InvalidOperationException("Guard navigation or vision settings are invalid.");
                    if (guard.Route == null || guard.Route.Count < 2) throw new InvalidOperationException("Patrol route is incomplete.");
                    var path = new NavMeshPath();
                    var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                    for (int i = 0; i < guard.Route.Count; i++)
                    {
                        Transform from = guard.Route.GetWaypoint(i).Marker;
                        Transform to = guard.Route.GetWaypoint((i + 1) % guard.Route.Count).Marker;
                        if (from == null || to == null
                            || !NavMesh.SamplePosition(from.position, out NavMeshHit start, 0.3f, filter)
                            || !NavMesh.SamplePosition(to.position, out NavMeshHit end, 0.3f, filter)
                            || !NavMesh.CalculatePath(start.position, end.position, filter, path) || path.status != NavMeshPathStatus.PathComplete)
                            throw new InvalidOperationException("A patrol leg is off the Guard NavMesh.");
                    }
                }
                var input = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(InputPath);
                var toggle = input.FindAction("Gameplay/VisionOverlay");
                bool hasBinding = false;
                if (toggle != null)
                    foreach (var binding in toggle.bindings) hasBinding |= binding.path == "<Keyboard>/v";
                if (!hasBinding) throw new InvalidOperationException("Missing V binding for the vision overlay.");
                Directory.CreateDirectory(LogFolder);
                File.WriteAllText(LogFolder + "/Validation.txt", "PASS: Guard prefab, three reachable patrol legs, vision layers and V overlay binding.\n");
                Debug.Log("Day 5 patrol and vision integration passed asset validation.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        private static GameObject SaveGuardPrefab(Scene scene)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Squad/Operator.prefab");
            Transform sourceVisual = source != null ? source.transform.Find("Visual") : null;
            var line = AssetDatabase.LoadAssetAtPath<Material>(Day2RigFactory.Art + "SquadLine.mat");
            var amber = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Greybox/SafetyAmber.mat");
            if (sourceVisual == null || line == null || amber == null)
                throw new InvalidOperationException("Missing development rig or sandbox materials.");
            var root = new GameObject("Guard");
            SceneManager.MoveGameObjectToScene(root, scene);
            try
            {
                root.layer = GuardLayer;
                var agent = root.AddComponent<NavMeshAgent>();
                agent.agentTypeID = Day1Builder.FindAgent("Guard");
                agent.radius = 0.35f;
                agent.height = 1.8f;
                agent.speed = GuardController.PatrolSpeed;
                agent.acceleration = 7f;
                agent.angularSpeed = 360f;
                agent.stoppingDistance = 0.15f;
                agent.avoidancePriority = 62;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                agent.autoRepath = false;
                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.radius = 0.35f;
                capsule.height = 1.8f;
                capsule.center = Vector3.up * 0.9f;

                GameObject visual = Object.Instantiate(sourceVisual.gameObject, root.transform, false);
                visual.name = "Visual";
                foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (renderer.name == "Outline") Object.DestroyImmediate(renderer.gameObject);
                    else if (renderer.name == "Helmet" || renderer.name == "Torso") renderer.sharedMaterial = amber;
                }
                foreach (Transform bone in visual.GetComponentsInChildren<Transform>(true))
                    if (bone.name.StartsWith("Sample_", StringComparison.Ordinal)) Object.DestroyImmediate(bone.gameObject);

                var eye = new GameObject("Eye").transform;
                eye.SetParent(root.transform, false);
                eye.localPosition = Vector3.up * 1.65f;
                var sensor = root.AddComponent<VisionSensor>();
                Day2RigFactory.SetObject(sensor, "eye", eye);
                var guard = root.AddComponent<GuardController>();
                Day2RigFactory.SetObject(guard, "animator", visual.GetComponent<Animator>());

                var cone = new GameObject("VisionCone");
                cone.transform.SetParent(root.transform, false);
                var overlay = cone.AddComponent<VisionConeOverlay>();
                Day2RigFactory.SetObject(overlay, "sensor", sensor);
                var mesh = cone.GetComponent<MeshRenderer>();
                mesh.sharedMaterial = line;
                mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mesh.receiveShadows = false;
                mesh.enabled = false;
                Day6Builder.ConfigureGuard(root);
                Day7Builder.ConfigureGuard(root);
                Day8Builder.ConfigureGuard(root);
                return PrefabUtility.SaveAsPrefabAsset(root, GuardPrefab);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static PatrolRoute CreateRoute(Transform parent)
        {
            var route = new GameObject("WestPatrolRoute").AddComponent<PatrolRoute>();
            route.transform.SetParent(parent, false);
            var points = new[] { new Vector3(-16f, 0f, 3f), new Vector3(-12.7f, 0f, 5.8f), new Vector3(-16f, 0f, 8.3f) };
            var headings = new[] { 90f, 120f, 175f };
            var serialized = new SerializedObject(route);
            var waypoints = serialized.FindProperty("waypoints");
            waypoints.arraySize = points.Length;
            for (int i = 0; i < points.Length; i++)
            {
                var marker = new GameObject("Waypoint " + (i + 1)).transform;
                marker.SetParent(route.transform, false);
                marker.SetPositionAndRotation(points[i], Quaternion.Euler(0f, headings[i], 0f));
                var element = waypoints.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("marker").objectReferenceValue = marker;
                element.FindPropertyRelative("waitSeconds").floatValue = 2f + i;
                element.FindPropertyRelative("sweepHalfAngle").floatValue = 45f;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return route;
        }
    }
}
