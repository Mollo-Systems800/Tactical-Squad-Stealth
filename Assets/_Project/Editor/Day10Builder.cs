using System;
using System.IO;
using BlackoutProtocol.AI;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using BlackoutProtocol.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Editor
{
    public static class Day10Builder
    {
        private const string RootName = "D10_Security";
        private const string WeaponFolder = "Assets/_Project/Data/Weapons/";

        [MenuItem("Tools/Blackout Protocol/Day 10/Integrate Combat and Security")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            if (scene.isLoaded && scene.isDirty) throw new InvalidOperationException("Save the sandbox first.");
            Day2Builder.ConfigureInput();
            WeaponData smg = SaveWeapon("SMG9", 22, 800, 30, 120, 2.2f, 30, 35, 0.7f);
            WeaponData pistol = SaveWeapon("Suppressed9", 30, 400, 15, 45, 1.5f, 25, 12, 0.55f);
            WeaponData carbine = SaveWeapon("Carbine556", 36, 650, 30, 90, 2.4f, 55, 45, 0.45f);
            WeaponData[] weapons = { smg, pistol, carbine };
            EquipPrefab("Squad/Operator", smg);
            EquipPrefab("Squad/Operator_Alpha", smg);
            EquipPrefab("Squad/Operator_Bravo", pistol);
            EquipPrefab("Squad/Operator_Charlie", carbine);
            EquipPrefab("AI/Guard", smg);

            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                foreach (GameObject old in scene.GetRootGameObjects())
                    if (old.name == RootName) Object.DestroyImmediate(old);
                var root = new GameObject(RootName);
                SceneManager.MoveGameObjectToScene(root, scene);
                foreach (Operator op in Day2Builder.ComponentsInScene<Operator>(scene)) Equip(op.gameObject, weapons[op.Profile.Id]);
                foreach (GuardController guard in Day2Builder.ComponentsInScene<GuardController>(scene))
                {
                    bool heavy = guard.name == "Guard_North";
                    Equip(guard.gameObject, heavy ? carbine : smg);
                    Set(guard, "heavyArmor", heavy);
                }
                Transform geometry = FindRoot(scene, "Geometry_40x40");
                Material accent = geometry.Find("Door_Lintel_2.2m").GetComponent<Renderer>().sharedMaterial;
                foreach (CoverPoint point in Day2Builder.ComponentsInScene<CoverPoint>(scene)) MarkCover(point, accent);
                AddHighCover(root.transform, new Vector3(10.25f, 0f, 12.85f), Vector3.left * 0.85f, accent);
                AddHighCover(root.transform, new Vector3(13.75f, 0f, 15.15f), Vector3.right * 0.85f, accent);

                SecurityCamera camera = AddCamera(root.transform, accent);
                var hack = AddTerminal(root.transform, "CameraTerminal", "RED DE CÁMARAS", new Vector3(-3f, 0f, 11f), accent);
                Day2RigFactory.SetObjects(hack, "network", new[] { camera });
                var panel = AddTerminal(root.transform, "AlarmPanel", "ALARMA", new Vector3(-3f, 0f, -3f), accent);
                var alarm = panel.gameObject.AddComponent<AlarmDevice>();
                Day2RigFactory.SetObject(alarm, "approach", panel.transform.Find("Approach"));
                Day2RigFactory.SetObject(panel, "alarm", alarm);
                AddAmmoHud(Day2Builder.ComponentsInScene<CombatHud>(scene)[0]);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the Day 10 sandbox.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Tools/Blackout Protocol/Day 10/Validate Combat and Security")]
        public static void Validate()
        {
            Day9Builder.Validate();
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                WeaponController[] weapons = Day2Builder.ComponentsInScene<WeaponController>(scene);
                if (weapons.Length != 6 || Array.Exists(weapons, weapon => weapon.Data == null))
                    throw new InvalidOperationException("All six actors need a weapon asset.");
                var cameras = Day2Builder.ComponentsInScene<SecurityCamera>(scene);
                var alarms = Day2Builder.ComponentsInScene<AlarmDevice>(scene);
                var terminals = Day2Builder.ComponentsInScene<SecurityTerminal>(scene);
                var covers = Day2Builder.ComponentsInScene<CoverPoint>(scene);
                var hud = new SerializedObject(Day2Builder.ComponentsInScene<CombatHud>(scene)[0]);
                if (cameras.Length != 1 || alarms.Length != 1 || terminals.Length != 2
                    || Array.FindAll(covers, cover => cover.Height == CoverHeight.High).Length != 2
                    || hud.FindProperty("ammoValues").arraySize != 3)
                    throw new InvalidOperationException("Security, cover or ammo HUD is incomplete.");
                foreach (Operator op in Day2Builder.ComponentsInScene<Operator>(scene))
                {
                    var filter = new NavMeshQueryFilter { agentTypeID = op.GetComponent<NavMeshAgent>().agentTypeID, areaMask = NavMesh.AllAreas };
                    foreach (CoverPoint cover in covers)
                        if (!NavMesh.SamplePosition(cover.Position, out _, 0.25f, filter))
                            throw new InvalidOperationException("Cover is outside the operator NavMesh: " + cover.name);
                }
                Directory.CreateDirectory("Logs/Day10");
                File.WriteAllText("Logs/Day10/Validation.txt", "PASS: weapons, ammo HUD, low/high cover, security camera, hack terminal and alarm panel.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        private static WeaponData SaveWeapon(string name, int damage, int rpm, int magazine, int reserve,
            float reload, float range, float noise, float spread)
        {
            string path = WeaponFolder + name + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<WeaponData>();
                AssetDatabase.CreateAsset(data, path);
            }
            data.Damage = damage;
            data.RoundsPerMinute = rpm;
            data.MagazineSize = magazine;
            data.StartingReserve = reserve;
            data.ReloadSeconds = reload;
            data.EffectiveRange = range;
            data.NoiseRadius = noise;
            data.BaseSpread = spread;
            EditorUtility.SetDirty(data);
            return data;
        }

        private static void EquipPrefab(string name, WeaponData data)
        {
            string path = "Assets/_Project/Prefabs/" + name + ".prefab";
            GameObject prefab = PrefabUtility.LoadPrefabContents(path);
            try { Equip(prefab, data); PrefabUtility.SaveAsPrefabAsset(prefab, path); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }

        private static void Equip(GameObject actor, WeaponData data)
        {
            if (!actor.TryGetComponent(out WeaponController weapon)) weapon = actor.AddComponent<WeaponController>();
            Day2RigFactory.SetObject(weapon, "data", data);
        }

        private static SecurityCamera AddCamera(Transform parent, Material accent)
            => AddCamera(parent, accent, "SecurityCamera", new Vector3(1f, 0f, 15.8f), Quaternion.Euler(0f, 90f, 0f), 4,
                new Vector3(0f, 2.1f, 0.26f));

        internal static SecurityCamera AddCamera(Transform parent, Material accent, string name, Vector3 position,
            Quaternion rotation, int sensorId, Vector3 eyeOffset)
        {
            Transform camera = Child(parent, name, position);
            camera.localRotation = rotation;
            Transform eye = Child(camera, "Eye", eyeOffset);
            Cube(camera, "Housing", Vector3.up * 2.1f, new Vector3(0.42f, 0.24f, 0.45f), accent, 2, false);
            Cube(camera, "Mount", Vector3.up, new Vector3(0.09f, 2f, 0.09f), accent, 2, false);
            var controller = camera.gameObject.AddComponent<SecurityCamera>();
            var vision = camera.GetComponent<VisionSensor>();
            Day2RigFactory.SetObject(vision, "eye", eye);
            Set(vision, "securityCamera", true);
            var props = new SerializedObject(vision);
            props.FindProperty("sensorId").intValue = sensorId;
            props.ApplyModifiedPropertiesWithoutUndo();
            Label(camera, "CÁMARA", 2.45f);
            return controller;
        }

        internal static SecurityTerminal AddTerminal(Transform parent, string name, string label, Vector3 position, Material accent)
        {
            Transform panel = Child(parent, name, position);
            Cube(panel, "Console", Vector3.up * 0.63f, new Vector3(0.65f, 1.26f, 0.47f), accent, 10, true);
            Transform approach = Child(panel, "Approach", Vector3.back * 0.82f);
            var target = panel.gameObject.AddComponent<SecurityTerminal>();
            Day2RigFactory.SetObject(target, "approachPoint", approach);
            Label(panel, label, 1.65f);
            return target;
        }

        private static void AddHighCover(Transform parent, Vector3 position, Vector3 peek, Material accent)
        {
            var point = Child(parent, "HighCover", position).gameObject.AddComponent<CoverPoint>();
            var data = new SerializedObject(point);
            data.FindProperty("height").intValue = (int)CoverHeight.High;
            data.FindProperty("sidePeek").vector3Value = peek;
            data.ApplyModifiedPropertiesWithoutUndo();
            MarkCover(point, accent);
        }

        internal static void MarkCover(CoverPoint point, Material accent)
        {
            if (point.TryGetComponent<BoxCollider>(out _)) return;
            point.gameObject.layer = 2;
            var clickTarget = point.gameObject.AddComponent<BoxCollider>();
            clickTarget.center = Vector3.up * 0.07f;
            clickTarget.size = new Vector3(0.55f, 0.15f, 0.55f);
            Cube(point.transform, "CoverMarker", Vector3.up * 0.06f, new Vector3(0.5f, 0.04f, 0.5f), accent, 2, false);
            Label(point.transform, point.Height == CoverHeight.Low ? "BAJA" : "ALTA", 0.38f);
        }

        private static void AddAmmoHud(CombatHud hud)
        {
            Transform old = hud.transform.Find("Ammo_D10");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            TMP_FontAsset font = hud.GetComponentInChildren<TMP_Text>(true).font;
            var root = (RectTransform)new GameObject("Ammo_D10", typeof(RectTransform)).transform;
            root.SetParent(hud.transform, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var labels = new TMP_Text[3];
            for (int i = 0; i < labels.Length; i++)
                labels[i] = Day8Builder.Text("Ammo", root, font, new Vector2(0.021f + 0.16f * i, 0.242f),
                    new Vector2(0.178f + 0.16f * i, 0.269f), "", 14f);
            Day2RigFactory.SetObjects(hud, "ammoValues", labels);
        }

        private static void Label(Transform parent, string value, float height)
        {
            var label = Child(parent, "Label", Vector3.up * height).gameObject.AddComponent<TextMeshPro>();
            label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/ThirdParty/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            label.text = value;
            label.fontSize = 3.1f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.82f, 0.95f, 1f);
            label.gameObject.AddComponent<CameraBillboard>();
        }

        private static void Set(Component component, string field, bool value)
        {
            var data = new SerializedObject(component);
            data.FindProperty(field).boolValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform Child(Transform parent, string name, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static void Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material, int layer, bool solid)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = scale;
            cube.layer = layer;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(cube.GetComponent<Collider>());
        }

        private static Transform FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root.transform;
            throw new InvalidOperationException("Missing scene root " + name);
        }
    }
}
