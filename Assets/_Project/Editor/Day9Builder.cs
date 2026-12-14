using System;
using System.IO;
using BlackoutProtocol.AI;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Squad;
using BlackoutProtocol.UI;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Editor
{
    public static class Day9Builder
    {
        private const string GuardPath = "Assets/_Project/Prefabs/AI/Guard.prefab";
        private const string RootName = "D9_Interactions";
        private const string BayName = "D9_ServiceBay";
        private static readonly Vector3 West = new Vector3(-8f, 0f, -6f);
        private static readonly Vector3 Service = new Vector3(-16f, 0f, 13f);

        [MenuItem("Tools/Blackout Protocol/Day 9/Integrate Interactions")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before authoring.");
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            if (scene.isLoaded && scene.isDirty) throw new InvalidOperationException("Save the sandbox before integration.");
            Day2Builder.ConfigureInput();
            AddTakedownToPrefab();
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                GameObject geometry = FindRoot(scene, "Geometry_40x40");
                Material wall = geometry.transform.Find("Door_Left").GetComponent<Renderer>().sharedMaterial;
                Material accent = geometry.transform.Find("Door_Lintel_2.2m").GetComponent<Renderer>().sharedMaterial;
                GameObject old = FindRoot(scene, RootName);
                if (old != null) Object.DestroyImmediate(old);
                Transform oldBay = geometry.transform.Find(BayName) ?? geometry.transform.Find("D9_EastBay");
                if (oldBay != null) Object.DestroyImmediate(oldBay.gameObject);
                CreateBay(geometry.transform, wall, accent);
                Physics.SyncTransforms();
                foreach (NavMeshSurface surface in geometry.GetComponents<NavMeshSurface>())
                    Day1Builder.RebakeSurface(surface, "Sandbox_" + NavMesh.GetSettingsNameFromID(surface.agentTypeID));

                var group = new GameObject(RootName);
                SceneManager.MoveGameObjectToScene(group, scene);
                CreateDoor(group.transform, "Door_West", West, DoorState.Closed, accent);
                CreateDoor(group.transform, "Door_Service", Service, DoorState.Locked, accent);
                CreateCard(group.transform, accent);
                foreach (GuardController guard in Day2Builder.ComponentsInScene<GuardController>(scene))
                    if (!guard.TryGetComponent(out TakedownTarget _)) guard.gameObject.AddComponent<TakedownTarget>();
                CreateProgressBars(Day2Builder.ComponentsInScene<SquadHud>(scene)[0]);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the Day 9 sandbox.");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Tools/Blackout Protocol/Day 9/Validate Interactions")]
        public static void Validate()
        {
            Day8Builder.Validate();
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                Door[] doors = Day2Builder.ComponentsInScene<Door>(scene);
                if (doors.Length != 2 || Day2Builder.ComponentsInScene<AccessCard>(scene).Length != 1
                    || Day2Builder.ComponentsInScene<TakedownTarget>(scene).Length != 3)
                    throw new InvalidOperationException("Day 9 requires two doors, one access card and three takedown targets.");
                foreach (Door door in doors)
                {
                    var fields = new SerializedObject(door);
                    bool locked = fields.FindProperty("initialState").intValue == (int)DoorState.Locked;
                    var obstacle = door.GetComponent<NavMeshObstacle>();
                    if (obstacle.enabled != locked || !obstacle.carving
                        || fields.FindProperty("front").objectReferenceValue == null
                        || fields.FindProperty("back").objectReferenceValue == null)
                        throw new InvalidOperationException("Door approach or locked carving is invalid.");
                }

                GameObject geometry = FindRoot(scene, "Geometry_40x40");
                foreach (NavMeshSurface surface in geometry.GetComponents<NavMeshSurface>())
                {
                    var filter = new NavMeshQueryFilter { agentTypeID = surface.agentTypeID, areaMask = NavMesh.AllAreas };
                    foreach (Vector3 center in new[] { West, Service })
                        foreach (float side in new[] { -1.2f, 1.2f })
                            if (!NavMesh.SamplePosition(center + Vector3.forward * side, out _, 0.2f, filter))
                                throw new InvalidOperationException("A door approach is outside a baked NavMesh.");
                }

                var hud = new SerializedObject(Day2Builder.ComponentsInScene<SquadHud>(scene)[0]);
                if (hud.FindProperty("interactionBars").arraySize != 3)
                    throw new InvalidOperationException("Three interaction progress bars are required.");
                Directory.CreateDirectory("Logs/Day9");
                File.WriteAllText("Logs/Day9/Validation.txt",
                    "PASS: closed and locked doors, both NavMesh approaches, keycard, three takedown targets and HUD.");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void AddTakedownToPrefab()
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(GuardPath);
            try
            {
                if (prefab.TryGetComponent(out TakedownTarget _)) return;
                prefab.AddComponent<TakedownTarget>();
                PrefabUtility.SaveAsPrefabAsset(prefab, GuardPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }

        private static void CreateBay(Transform geometry, Material wall, Material accent)
        {
            Transform bay = Child(geometry, BayName, Service);
            Cube(bay, "West_Jamb", new Vector3(-1.9f, 1.3f, 0f), new Vector3(2.7f, 2.6f, 0.4f), wall, 8);
            Cube(bay, "East_Jamb", new Vector3(2.1f, 1.3f, 0f), new Vector3(3.1f, 2.6f, 0.4f), wall, 8);
            Cube(bay, "Lintel", new Vector3(0f, 2.4f, 0f), new Vector3(1.1f, 0.4f, 0.4f), accent, 8);
            Transform area = Child(bay, "Area_Door", Vector3.up);
            area.gameObject.layer = 8;
            var volume = area.gameObject.AddComponent<NavMeshModifierVolume>();
            volume.area = NavMesh.GetAreaFromName("Door");
            volume.size = new Vector3(1.1f, 3f, 1f);
        }

        internal static Door CreateDoor(Transform group, string name, Vector3 position, DoorState initial, Material material,
            float yaw = 0f, float width = 1.1f, string label = null, bool loudGate = false)
        {
            Transform root = Child(group, name, position);
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            root.gameObject.layer = 10;
            var body = root.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var obstacle = root.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = Vector3.up;
            obstacle.size = new Vector3(width + 0.02f, 2f, 0.45f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            obstacle.enabled = initial == DoorState.Locked || loudGate;

            Transform hinge = Child(root, "Hinge", new Vector3(-width * 0.5f, 0f, 0f));
            BoxCollider leaf = Cube(hinge, "Leaf", new Vector3(width * 0.5f, 1.08f, 0f),
                new Vector3(width - 0.02f, 2.16f, 0.16f), material, 10).GetComponent<BoxCollider>();
            var sensor = root.gameObject.AddComponent<BoxCollider>();
            sensor.center = Vector3.up * 0.85f;
            sensor.size = new Vector3(width + 0.5f, 1.7f, 3.6f);
            sensor.isTrigger = true;
            Transform front = Child(root, "Approach_Front", Vector3.forward * 1.2f);
            Transform back = Child(root, "Approach_Back", Vector3.back * 1.2f);

            var door = root.gameObject.AddComponent<Door>();
            var data = new SerializedObject(door);
            data.FindProperty("initialState").intValue = (int)initial;
            data.FindProperty("halfWidth").floatValue = width * 0.5f;
            data.FindProperty("loudGate").boolValue = loudGate;
            data.FindProperty("hinge").objectReferenceValue = hinge;
            data.FindProperty("leaf").objectReferenceValue = leaf;
            data.FindProperty("front").objectReferenceValue = front;
            data.FindProperty("back").objectReferenceValue = back;
            data.ApplyModifiedPropertiesWithoutUndo();
            AddLabel(root, label ?? (initial == DoorState.Locked ? "ACCESO SERVICIO" : "ACCESO OESTE"), 2.55f);
            return door;
        }

        private static void CreateCard(Transform group, Material material)
        {
            Transform root = Child(group, "Keycard_D9", new Vector3(2f, 0f, -10f));
            Cube(root, "AccessCard", new Vector3(0f, 0.38f, 0f), new Vector3(0.55f, 0.16f, 0.4f), material, 10);
            Transform approach = Child(root, "Approach", Vector3.back * 0.55f);
            Day2RigFactory.SetObject(root.gameObject.AddComponent<AccessCard>(), "approachPoint", approach);
            AddLabel(root, "TARJETA", 0.95f);
        }

        private static void AddLabel(Transform root, string label, float height)
        {
            Transform marker = Child(root, "Label", Vector3.up * height);
            var text = marker.gameObject.AddComponent<TextMeshPro>();
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/ThirdParty/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            text.text = label;
            text.fontSize = 3.4f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.83f, 0.97f, 0.88f);
            text.gameObject.AddComponent<CameraBillboard>();
        }

        private static void CreateProgressBars(SquadHud hud)
        {
            var settings = new SerializedObject(hud);
            SerializedProperty cards = settings.FindProperty("operatorButtons");
            var bars = new Image[cards.arraySize];
            for (int i = 0; i < bars.Length; i++)
            {
                var card = (Button)cards.GetArrayElementAtIndex(i).objectReferenceValue;
                Transform old = card.transform.Find("InteractionProgress_D9");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Image track = ImageChild(card.transform, "InteractionProgress_D9", new Color(0.05f, 0.10f, 0.13f, 1f));
                track.rectTransform.anchorMin = new Vector2(0.04f, 0.03f);
                track.rectTransform.anchorMax = new Vector2(0.96f, 0.12f);
                track.rectTransform.offsetMin = track.rectTransform.offsetMax = Vector2.zero;
                Image fill = ImageChild(track.transform, "Fill", new Color(0.36f, 0.94f, 0.70f, 1f));
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(0f, 1f);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                track.gameObject.SetActive(false);
                bars[i] = fill;
            }
            Day2RigFactory.SetObjects(hud, "interactionBars", bars);
        }

        private static Image ImageChild(Transform parent, string name, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Transform Child(Transform parent, string name, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 size, Material material, int layer)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = size;
            cube.layer = layer;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            return cube;
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root;
            return null;
        }
    }
}
