using System;
using BlackoutProtocol.AI;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using BlackoutProtocol.UI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using TMPro;
using Object = UnityEngine.Object;
using static BlackoutProtocol.Editor.Day13Builder;

namespace BlackoutProtocol.Editor
{
    internal static class Day13Population
    {
        private static readonly string[] PatrolLanes = { "B_West", "B_East", "C_Hall", "D_Corridor", "F_Gate" };

        internal static void Generate(Scene scene, Transform layout)
        {
            Delete(FindOptional(scene, PopulationName));
            var population = new GameObject(PopulationName);
            SceneManager.MoveGameObjectToScene(population, scene);
            population.SetActive(false);
            Transform root = population.transform;
            Transform guardRoot = Child(root, "Guards", Vector3.zero);
            var prefab = Load<GameObject>("Prefabs/AI/Guard.prefab");
            var guards = new GuardController[10];
            for (int i = 0; i < PatrolLanes.Length; i++)
            {
                Transform lane = layout.Find("PatrolLaneProbes/" + PatrolLanes[i]);
                Vector3 first = lane.position;
                Vector3 end = lane.Find("End").position;
                if (i == PatrolLanes.Length - 1)
                {
                    first += Vector3.right * 0.85f;
                    end = first + new Vector3(0.7f, 0f, -8.4f);
                }
                float yaw = Quaternion.LookRotation(end - first).eulerAngles.y;
                guards[i] = Day8Builder.AddPatrol(scene, guardRoot, prefab, PatrolLanes[i] + "_Patrol", i,
                    first, Vector3.Lerp(first, end, 0.5f), end, yaw);
                ConfigureRoute(guards[i], yaw, i);
            }

            guards[5] = Stationary(scene, guardRoot, prefab, "C_West_Sentry", 5, new Vector3(-3.6f, 0f, 13f), 62f);
            guards[6] = Stationary(scene, guardRoot, prefab, "D_Dispatch_Sentry", 6, new Vector3(-23.4f, 0f, 21.4f), 305f);
            guards[7] = Stationary(scene, guardRoot, prefab, "E_Control_Sentry", 7, new Vector3(32f, 0f, 4f), 225f);
            guards[8] = Stationary(scene, guardRoot, prefab, "F_Booth_Sentry", 8, new Vector3(30.2f, 0f, 24.1f), 150f);
            guards[9] = Stationary(scene, guardRoot, prefab, "C_East_Heavy", 9, new Vector3(20.7f, 0f, 18.3f), 140f);
            Set(guards[9].GetComponent<WeaponController>(), "data", Load<WeaponData>("Data/Weapons/Carbine556.asset"));
            var heavy = new SerializedObject(guards[9]);
            heavy.FindProperty("heavyArmor").boolValue = true;
            heavy.ApplyModifiedPropertiesWithoutUndo();

            SecurityCamera[] cameras = CreateCameras(root, layout.Find("CameraSockets"), prefab);
            CreateEntries(root);
            Transform sockets = layout.Find("ObjectiveSockets");
            var primaries = new[]
            {
                Primary(root, sockets.Find("P1_Manifest"), TrainingObjective.Manifest, Vector3.forward * 0.65f),
                Primary(root, sockets.Find("P2_Beacon_C17"), TrainingObjective.Beacon, Vector3.left * 0.65f)
            };
            Transform security = Child(root, "Security", Vector3.zero);
            SecurityTerminal hack = Terminal(security, sockets.Find("CameraTerminal"), "HACKEAR CÁMARAS");
            Day2RigFactory.SetObjects(hack, "network", cameras);
            Set(hack, "campaignTechTerminal", true);
            SecurityTerminal panel = Terminal(security, sockets.Find("S1_Alarm"), "BONO · APAGAR ALARMA");
            var alarm = panel.gameObject.AddComponent<AlarmDevice>();
            Set(alarm, "approach", panel.transform.Find("Approach"));
            Set(panel, "alarm", alarm);
            AccessCard card = CreateCard(security, sockets.Find("S3_Keycard"));
            Bind(population, guards, cameras, primaries, alarm, card);
        }

        private static void ConfigureRoute(GuardController guard, float yaw, int index)
        {
            var route = new SerializedObject(guard.Route);
            var points = route.FindProperty("waypoints");
            for (int i = 0; i < points.arraySize; i++)
            {
                SerializedProperty point = points.GetArrayElementAtIndex(i);
                var marker = (Transform)point.FindPropertyRelative("marker").objectReferenceValue;
                marker.rotation = Quaternion.Euler(0f, yaw + (i == points.arraySize - 1 ? 180f : 0f), 0f);
                float wait = i == 0 ? 2f + index * 0.3f : 2f;
                if (index == PatrolLanes.Length - 1 && i == 1) wait = 5.5f;
                point.FindPropertyRelative("waitSeconds").floatValue = wait;
                point.FindPropertyRelative("sweepHalfAngle").floatValue = 35f;
            }
            route.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GuardController Stationary(Scene scene, Transform parent, GameObject prefab, string name,
            int id, Vector3 point, float yaw)
        {
            var guard = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            guard.name = name;
            guard.transform.SetParent(parent, false);
            guard.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, yaw, 0f));
            var sensor = new SerializedObject(guard.GetComponent<VisionSensor>());
            sensor.FindProperty("sensorId").intValue = id;
            sensor.ApplyModifiedPropertiesWithoutUndo();
            return guard.GetComponent<GuardController>();
        }

        private static SecurityCamera[] CreateCameras(Transform root, Transform sockets, GameObject prefab)
        {
            Material coneMaterial = prefab.GetComponentInChildren<VisionConeOverlay>(true).GetComponent<MeshRenderer>().sharedMaterial;
            var cameras = new SecurityCamera[sockets.childCount];
            Transform parent = Child(root, "Cameras", Vector3.zero);
            Transform blindSpots = Child(root, "CameraBlindSpots", Vector3.zero);
            for (int i = 0; i < cameras.Length; i++)
            {
                Transform socket = sockets.GetChild(i);
                Vector3 ground = new Vector3(socket.position.x, 0f, socket.position.z);
                SecurityCamera camera = Day10Builder.AddCamera(parent, Accent, socket.name, ground, socket.rotation, 10 + i,
                    Vector3.up * socket.position.y);
                Day6Builder.ConfigureGuard(camera.gameObject);
                camera.GetComponentInChildren<DetectionIndicator>(true).transform.localPosition = Vector3.up * 2.98f;
                var cone = new GameObject("CameraCone", typeof(MeshFilter), typeof(MeshRenderer), typeof(VisionConeOverlay));
                cone.transform.SetParent(camera.transform, false);
                var renderer = cone.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = coneMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                var overlay = cone.GetComponent<VisionConeOverlay>();
                Set(overlay, "sensor", camera.GetComponent<VisionSensor>());
                var rings = new Renderer[socket.childCount];
                for (int spot = 0; spot < rings.Length; spot++)
                {
                    Transform marker = socket.GetChild(spot);
                    Transform circle = Child(blindSpots, socket.name + "_" + marker.name, marker.position);
                    rings[spot] = AddRing(circle, marker.GetComponent<MissionLayoutMarker>().Radius,
                        0.08f, 24, new Color32(201, 145, 255, 220));
                }
                Day2RigFactory.SetObjects(overlay, "blindSpots", rings);
                cameras[i] = camera;
            }
            return cameras;
        }

        private static void CreateEntries(Transform root)
        {
            Transform parent = Child(root, "Access", Vector3.zero);
            Material accent = Accent;
            Vector3[] gates = MissionBlockoutLayout.EntryThresholds;
            Transform fence = Child(parent, "E1_FenceSW", gates[0]);
            GameObject wire = Prop(fence, "Wire", new Vector3(0f, 1.05f, 0f), new Vector3(1.1f, 2.1f, 0.16f),
                Load<Material>("Art/Greybox/M01/WarehouseMetal.mat"));
            var carve = fence.gameObject.AddComponent<NavMeshObstacle>();
            carve.shape = NavMeshObstacleShape.Box;
            carve.center = Vector3.up;
            carve.size = new Vector3(1.12f, 2f, 0.45f);
            carve.carving = true;
            carve.carveOnlyStationary = false;
            var cut = fence.gameObject.AddComponent<FenceCut>();
            Set(cut, "obstacle", carve);
            Set(cut, "wire", wire);
            Set(cut, "approachPoint", Child(fence, "Approach", Vector3.back * 1.2f));
            Day11Builder.WorldText(fence, "Access label", "E1  CORTAR VALLA", Vector3.up * 2.6f, 3.6f);
            Door alphaAssignmentDoor = Day9Builder.CreateDoor(parent, "E2_ServiceEast", gates[1], DoorState.Locked, accent, -90f, label: "E2  SERVICIO");
            Set(alphaAssignmentDoor, "campaignAssignmentDoor", true);
            TMP_Text alphaDoorLabel = alphaAssignmentDoor.GetComponentInChildren<TMP_Text>(true);
            if (alphaDoorLabel != null) alphaDoorLabel.text = "ALPHA · ABRIR A LA FUERZA";
            Day9Builder.CreateDoor(parent, "E3_VehicleSE", gates[2], DoorState.Closed, accent, width: 4.4f, label: "E3  PORTÓN", loudGate: true);
            Day9Builder.CreateDoor(parent, "D_OfficeWest", new Vector3(-34f, 0f, 18f), DoorState.Closed, accent, 90f, label: "OFICINAS");
            Day9Builder.CreateDoor(parent, "D_OfficeEast", new Vector3(-20f, 0f, 18f), DoorState.Closed, accent, -90f, label: "OFICINAS");
            Day9Builder.CreateDoor(parent, "D_OfficeD1", new Vector3(-30f, 0f, 16.625f), DoorState.Closed, accent, label: "D1");
            Day9Builder.CreateDoor(parent, "D_OfficeD2", new Vector3(-23f, 0f, 16.625f), DoorState.Closed, accent, label: "D2");
            Day9Builder.CreateDoor(parent, "D_OfficeD3", new Vector3(-30f, 0f, 19.375f), DoorState.Locked, accent, label: "D3  GERENCIA");
            Day9Builder.CreateDoor(parent, "D_OfficeD4", new Vector3(-23f, 0f, 19.375f), DoorState.Closed, accent, label: "D4");
            Day9Builder.CreateDoor(parent, "C_LoadingShutter", new Vector3(15f, 0f, 6f), DoorState.Closed, accent,
                width: 4.4f, label: "C  CARGA");
        }

        internal static TrainingObjectiveTarget Primary(Transform parent, Transform socket, TrainingObjective id, Vector3 offset)
        {
            Transform root = Child(parent, socket.name, socket.position + offset);
            var target = root.gameObject.AddComponent<TrainingObjectiveTarget>();
            Prop(root, "Objective prop", Vector3.up * 0.49f, new Vector3(0.5f, 0.98f, 0.48f), Accent);
            Set(target, "approachPoint", Child(root, "Approach", -offset));
            var fields = new SerializedObject(target);
            fields.FindProperty("objective").intValue = (int)id;
            fields.ApplyModifiedPropertiesWithoutUndo();
            Day11Builder.WorldText(root, "Objective label", id == TrainingObjective.Manifest ? "P1 · DOCUMENTO DE CARGA" : "P2 · BALIZA DE RESCATE",
                Vector3.up * 1.36f, 3.6f);
            return target;
        }

        internal static SecurityTerminal Terminal(Transform parent, Transform socket, string label)
            => Day10Builder.AddTerminal(parent, socket.name, label, socket.position + Vector3.forward * 0.82f, Accent);

        internal static AccessCard CreateCard(Transform parent, Transform socket)
        {
            Transform root = Child(parent, socket.name, socket.position + Vector3.left * 0.55f);
            Prop(root, "Keycard", Vector3.up * 0.36f, new Vector3(0.32f, 0.13f, 0.38f), Accent);
            var card = root.gameObject.AddComponent<AccessCard>();
            Set(card, "approachPoint", Child(root, "Approach", Vector3.right * 0.55f));
            var fields = new SerializedObject(card);
            fields.FindProperty("duration").floatValue = 0.5f;
            fields.ApplyModifiedPropertiesWithoutUndo();
            Day11Builder.WorldText(root, "Keycard label", "BONO  ·  TARJETA", Vector3.up * 0.88f, 3.6f);
            return card;
        }

        private static GameObject Prop(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject prop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            prop.name = name;
            prop.layer = 10;
            prop.transform.SetParent(parent, false);
            prop.transform.localPosition = position;
            prop.transform.localScale = scale;
            prop.GetComponent<MeshRenderer>().sharedMaterial = material;
            return prop;
        }

        internal static void Bind(GameObject root, GuardController[] guards, SecurityCamera[] cameras,
            TrainingObjectiveTarget[] primaries, AlarmDevice alarm, AccessCard card)
        {
            var meters = new DetectionMeter[guards.Length];
            var indicators = new DetectionIndicator[guards.Length + cameras.Length];
            var cones = new VisionConeOverlay[indicators.Length];
            for (int i = 0; i < indicators.Length; i++)
            {
                Component observer = i < guards.Length ? (Component)guards[i] : cameras[i - guards.Length];
                if (i < guards.Length) meters[i] = observer.GetComponent<DetectionMeter>();
                indicators[i] = observer.GetComponentInChildren<DetectionIndicator>(true);
                cones[i] = observer.GetComponentInChildren<VisionConeOverlay>(true);
            }
            var binding = root.AddComponent<MissionGameplayBindings>();
            Day2RigFactory.SetObjects(binding, "primaries", primaries);
            Day2RigFactory.SetObjects(binding, "doors", root.GetComponentsInChildren<Door>(true));
            Day2RigFactory.SetObjects(binding, "terminals", root.GetComponentsInChildren<SecurityTerminal>(true));
            Day2RigFactory.SetObjects(binding, "guardMeters", meters);
            Day2RigFactory.SetObjects(binding, "indicators", indicators);
            Day2RigFactory.SetObjects(binding, "overlays", cones);
            Set(binding, "alarm", alarm);
            Set(binding, "card", card);
        }

        internal static void Validate(Scene geometry, Scene gameplay)
        {
            Transform population = Find(gameplay, PopulationName);
            var guards = population.GetComponentsInChildren<GuardController>(true);
            var cameras = population.GetComponentsInChildren<SecurityCamera>(true);
            if (guards.Length != 10 || cameras.Length != 4 || population.Find("CameraBlindSpots").childCount != 8 || population.GetComponentsInChildren<TrainingObjectiveTarget>(true).Length != 2
                || population.GetComponentsInChildren<SecurityTerminal>(true).Length != 2 || population.GetComponentsInChildren<AccessCard>(true).Length != 1
                || population.GetComponentsInChildren<AlarmDevice>(true).Length != 1 || population.GetComponentsInChildren<FenceCut>(true).Length != 1)
                throw new InvalidOperationException("Incorrect M01 population or security network.");
            foreach (NavMeshSurface surface in Day2Builder.ComponentsInScene<NavMeshSurface>(geometry)) surface.AddData();
            try
            {
                var filter = new NavMeshQueryFilter { agentTypeID = Day12Builder.AgentId("Guard"), areaMask = NavMesh.AllAreas };
                var path = new NavMeshPath();
                int patrols = 0, armor = 0;
                foreach (GuardController guard in guards)
                {
                    if (!NavMesh.SamplePosition(guard.transform.position, out _, 0.36f, filter))
                        throw new InvalidOperationException("Guard not on NavMesh: " + guard.name);
                    if (new SerializedObject(guard).FindProperty("heavyArmor").boolValue) armor++;
                    if (guard.Route == null) continue;
                    patrols++;
                    var points = new SerializedObject(guard.Route).FindProperty("waypoints");
                    Vector3 start = guard.transform.position;
                    for (int i = 0; i < points.arraySize; i++)
                    {
                        var point = (Transform)points.GetArrayElementAtIndex(i).FindPropertyRelative("marker").objectReferenceValue;
                        if (!NavMesh.CalculatePath(start, point.position, filter, path) || path.status != NavMeshPathStatus.PathComplete)
                            throw new InvalidOperationException("Incomplete patrol: " + guard.name);
                        start = point.position;
                    }
                }
                if (patrols != 5 || armor != 1) throw new InvalidOperationException("Expected five patrols and one heavy guard.");
            }
            finally
            {
                foreach (NavMeshSurface surface in Day2Builder.ComponentsInScene<NavMeshSurface>(geometry)) surface.RemoveData();
            }
        }

        private static Transform FindOptional(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root.transform;
            return null;
        }
    }
}
