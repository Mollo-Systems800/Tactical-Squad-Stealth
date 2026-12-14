using System;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.Shapes;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Editor
{
    internal sealed class MissionBlockoutLayout
    {
        internal const float FenceSouth = -18f, FenceEast = 36f, FenceNorth = 26f;
        internal const float DoorWidth = 1.1f, DoorHeight = 2.2f, OfficeHallWidth = 2.5f;
        internal static readonly Vector3 Extraction = Point(24f, 30.5f);
        internal static readonly Vector3[] EntryThresholds = { Point(-30f, FenceSouth), Point(FenceEast, 0f), Point(26f, FenceSouth) };
        internal static readonly Vector3[] EntryNormals = { Vector3.forward, Vector3.left, Vector3.forward };
        internal static readonly string[] EntryNames = { "E1_FenceSW", "E2_ServiceEast", "E3_VehicleSE" };

        private readonly Transform geometry, anchors, lights;
        private readonly Material concrete, wall, low, amber, grass, metal, grid;
        private Transform exteriorCover;

        internal MissionBlockoutLayout(Transform geometry, Transform anchors, Transform lights)
        {
            this.geometry = geometry;
            this.anchors = anchors;
            this.lights = lights;
            concrete = MaterialAt("TrainingFloor");
            wall = MaterialAt("Concrete");
            low = MaterialAt("LowCover");
            amber = MaterialAt("SafetyAmber");
            grass = Day12Builder.LayoutMaterial("Grass", new Color(0.13f, 0.23f, 0.18f));
            metal = Day12Builder.LayoutMaterial("WarehouseMetal", new Color(0.20f, 0.31f, 0.37f));
            grid = Day12Builder.LayoutMaterial("Grid", new Color(0.19f, 0.28f, 0.32f));
        }

        internal void Generate()
        {
            CreateGround();
            CreateGrid();
            exteriorCover = Group(geometry, "ExteriorCover", Vector3.zero);
            CreateFence();
            CreateInsertion();
            CreateYard();
            CreateOffices();
            CreateWarehouse();
            CreateSecurity();
            CreateExtraction();
            CreateAnchors();
        }

        private void CreateGround()
        {
            Transform ground = Group(geometry, "Ground_90x70", Vector3.zero);
            Floor(ground, "SouthGrass", -45f, 20f, -35f, -18f, grass, FootstepSurface.Grass);
            Floor(ground, "SouthAccess", 20f, 45f, -35f, -18f, concrete);
            Floor(ground, "WestShadow", -45f, -28f, -18f, 35f, grass, FootstepSurface.Grass);
            Floor(ground, "CentralConcrete", -28f, 45f, -18f, 35f, concrete);
        }

        private void CreateGrid()
        {
            var vertices = new Vector3[2 * (45 + 35)];
            var indices = new int[vertices.Length];
            int count = 0;
            for (int x = -44; x <= 44; x += 2)
            {
                vertices[count++] = new Vector3(x, 0.008f, -35f);
                vertices[count++] = new Vector3(x, 0.008f, 35f);
            }
            for (int z = -34; z <= 34; z += 2)
            {
                vertices[count++] = new Vector3(-45f, 0.008f, z);
                vertices[count++] = new Vector3(45f, 0.008f, z);
            }
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            var mesh = new Mesh { name = "M01_Grid2m" };
            mesh.vertices = vertices;
            mesh.SetIndices(indices, MeshTopology.Lines, 0);
            var obj = Group(geometry, "ModularGrid_2m", Vector3.zero).gameObject;
            obj.layer = 2;
            obj.AddComponent<MeshFilter>().sharedMesh = Day12Builder.PersistGrid(mesh);
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = grid;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void CreateFence()
        {
            Transform fence = Group(geometry, "PerimeterFencing", Vector3.zero);
            Wall(fence, "SouthFence", true, FenceSouth, -36f, 36f, 2.6f, metal,
                new Gap(-30f, DoorWidth, "FenceCutSocket"), new Gap(26f, 4.4f, "VehicleGate"));
            Wall(fence, "EastFence", false, FenceEast, FenceSouth, FenceNorth, 2.6f, metal,
                new Gap(0f, DoorWidth, "ServiceDoor"));
            Wall(fence, "WestFence", false, -36f, FenceSouth, FenceNorth, 2.6f, metal);
            Wall(fence, "NorthFence", true, FenceNorth, -45f, 45f, 2.6f, metal,
                new Gap(24f, 4.4f, "NorthGate"));

            Transform limits = Group(geometry, "LevelBoundary", Vector3.zero);
            Solid(limits, "South", Point(0f, -35.2f), 90.8f, 0.4f, 2.5f, wall);
            Solid(limits, "North", Point(0f, 35.2f), 90.8f, 0.4f, 2.5f, wall);
            Solid(limits, "West", Point(-45.2f, 0f), 0.4f, 70f, 2.5f, wall);
            Solid(limits, "East", Point(45.2f, 0f), 0.4f, 70f, 2.5f, wall);
        }

        private void CreateInsertion()
        {
            Transform zone = Group(geometry, "A_Insertion", Vector3.zero);
            for (int x = -40; x <= 40; x += 8)
            {
                OutsideCover("SouthBerm", Point(x, -31f), 2.2f, 0.9f, x % 16 == 0, false);
                if (Mathf.Abs(x - 26f) > 3f && Mathf.Abs(x + 30f) > 3f)
                    OutsideCover("TreesAndDrainage", Point(x + 1f, x == -40 ? -21.4f : -22f), 2.4f, 0.8f, x % 16 != 0, false);
            }
            OutsideCover("InsertionBaffleWest", Point(-21f, -27f), 1.3f, 3.2f, true, false);
            OutsideCover("InsertionBaffleEast", Point(21f, -27f), 1.3f, 3.2f, true, false);
            OutsideCover("InsertionSightBreakWest", Point(-20f, -23.6f), 2.8f, 1.4f, true, false);
            OutsideCover("InsertionSightBreakEast", Point(15f, -23.5f), 2f, 1.2f, true, false);
            OutsideCover("WestApproachBaffle", Point(-30f, 2f), 1.6f, 1.05f, true, false);
            Solid(zone, "DrainageEdge", Point(-10f, -33.2f), 12f, 0.4f, 0.22f, wall);
            Solid(zone, "DrainageEdge", Point(10f, -33.2f), 12f, 0.4f, 0.22f, wall);
            for (int z = -14; z <= 26; z += 6)
            {
                OutsideCover("WestPerimeter", Point(-41.2f, z), 1.1f, 2.7f, z % 12 != 0, false);
                OutsideCover("EastPerimeter", Point(42f, z + 1f), 1.1f, 2.6f, z % 12 != 0, false);
            }
            for (int z = -14; z <= 6; z += 5)
                OutsideCover("WestShadow_" + z, Point(-33.5f, z), 1f, 2.0f, z % 2 == 0, true);
            for (int x = -39; x <= 18; x += 6)
                OutsideCover("NorthPerimeter", Point(x, 31.8f), 2.2f, 1f, x % 12 != 0, false);
        }

        private void CreateYard()
        {
            Transform yard = Group(geometry, "B_ContainerYard", Vector3.zero);
            for (int column = 0; column < 7; column++)
            {
                float x = -24f + 7f * column;
                OutsideCover("ContainerSouth_" + column, Point(x, -12f), 4f, 6f, true, column % 2 == 0);
                OutsideCover("ContainerNorth_" + column, Point(x, -3f), 4f, 6f, true, column % 2 != 0);
                if (column == 1 || column == 4 || column == 6)
                    Solid(yard, "StackedContainer_" + column, Point(x, -12f), 3.8f, 5.8f, 1.5f, metal, 2f);
                if (column % 2 == 0)
                    OutsideCover("ConcreteBollards_" + column, Point(x, 2.5f), 2.2f, 0.9f, false, true);
            }

            OutsideCover("YardChicaneW", Point(-13.5f, -7.55f), 1.6f, 1.25f, true, false);
            OutsideCover("YardChicaneE", Point(7.5f, -7.75f), 1.6f, 1.25f, true, false);
            for (int z = -15; z <= 20; z += 5)
            {
                float x = z < -7 ? 29.3f : z < 8 ? 23.1f : 26.3f;
                OutsideCover("EastApproachCover", Point(x, z), 0.9f, 1.6f, z % 2 != 0, false);
            }
            for (int z = 2; z <= 26; z += 5)
            {
                OutsideCover("WestCentralCover_" + z, Point(-12.5f, z), 2.2f, 1.2f, z % 2 == 0, true);
                OutsideCover("WarehouseBypassCover", Point(-9f, z + 1.5f), 1f, 1.9f, z % 2 != 0, false);
            }
            for (int x = -16; x <= 20; x += 5)
            {
                bool sightBreak = (x + 16) % 15 == 0;
                OutsideCover("NorthLinkCover", Point(x, sightBreak ? 29.4f : 28.3f), 1.7f, 0.85f,
                    sightBreak || x % 2 == 0, false);
            }
        }

        private void CreateOffices()
        {
            Transform offices = Group(geometry, "D_Offices_4Rooms", Vector3.zero);
            Wall(offices, "South", true, 10f, -34f, -20f, 3f, wall, new Gap(-30f, DoorWidth, "OfficeSouth"));
            Wall(offices, "North", true, 24f, -34f, -20f, 3f, wall);
            Wall(offices, "West", false, -34f, 10f, 24f, 3f, wall, new Gap(18f, DoorWidth, "OfficeWest"));
            Wall(offices, "East", false, -20f, 10f, 24f, 3f, wall, new Gap(18f, DoorWidth, "OfficeEast"));
            Wall(offices, "CorridorSouth", true, 18f - OfficeHallWidth * 0.5f - 0.125f,
                -34f, -20f, 3f, wall, new Gap(-30f, DoorWidth, "OfficeD1"), new Gap(-23f, DoorWidth, "OfficeD2"));
            Wall(offices, "CorridorNorth", true, 18f + OfficeHallWidth * 0.5f + 0.125f,
                -34f, -20f, 3f, wall, new Gap(-30f, DoorWidth, "OfficeD3"), new Gap(-23f, DoorWidth, "OfficeD4"));
            Wall(offices, "RoomDividerSouth", false, -27f, 10f, 16.75f, 3f, wall);
            Wall(offices, "RoomDividerNorth", false, -27f, 19.25f, 24f, 3f, wall);

            IndoorCover(offices, "ReceptionDesk", Point(-32f, 13f), 1.8f, 0.9f, false, true);
            IndoorCover(offices, "RecordsCabinet", Point(-25.2f, 14f), 1.25f, 1f, true, true);
            IndoorCover(offices, "ManagerDesk", Point(-30.5f, 22.45f), 1.8f, 0.8f, false, true);
            IndoorCover(offices, "DispatchShelves", Point(-24.8f, 22.1f), 1.3f, 1f, true, true);
        }

        private void CreateWarehouse()
        {
            Transform warehouse = Group(geometry, "C_Warehouse_2Halls", Vector3.zero);
            Wall(warehouse, "LoadingFace", true, 6f, -6f, 22f, 3.6f, metal,
                new Gap(-2f, DoorWidth, "WarehouseWestDoor"), new Gap(15f, 4.4f, "LoadingShutter"));
            Wall(warehouse, "NorthWall", true, 24f, -6f, 22f, 3.6f, metal, new Gap(19.5f, DoorWidth, "WarehouseNorth"));
            Wall(warehouse, "WestWall", false, -6f, 6f, 24f, 3.6f, metal, new Gap(12.5f, DoorWidth, "WarehouseSide"));
            Wall(warehouse, "EastWall", false, 22f, 6f, 24f, 3.6f, metal);
            Wall(warehouse, "HallDivider", false, 8f, 6f, 24f, 3.6f, metal,
                new Gap(12.5f, DoorWidth, "HallLinkSouth"), new Gap(19f, DoorWidth, "HallLinkNorth"));
            IndoorCover(warehouse, "WestRack01", Point(-1.1f, 10f), 7.8f, 1.05f, true, true);
            IndoorCover(warehouse, "WestRack02", Point(3.25f, 16f), 7.4f, 1.05f, true, true);
            IndoorCover(warehouse, "WestRack03", Point(-2.05f, 21f), 6.1f, 1.05f, true, true);
            IndoorCover(warehouse, "EastRack01", Point(14.1f, 10f), 7.5f, 1.05f, true, true);
            IndoorCover(warehouse, "EastRack02", Point(17.4f, 16f), 7.1f, 1.05f, true, true);
            IndoorCover(warehouse, "EastRack03", Point(12.6f, 21f), 6.8f, 1.05f, true, true);
            IndoorCover(warehouse, "Container_C17", Point(19.6f, 13.9f), 2.3f, 1.1f, true, true);
            IndoorCover(warehouse, "Forklift", Point(-4.2f, 17.9f), 1.35f, 1.9f, false, false);
        }

        private void CreateSecurity()
        {
            Transform security = Group(geometry, "E_Security", Vector3.zero);
            Wall(security, "South", true, -7f, 26f, 36f, 3f, wall);
            Wall(security, "North", true, 7f, 26f, 36f, 3f, wall);
            Wall(security, "West", false, 26f, -7f, 7f, 3f, wall, new Gap(0f, DoorWidth, "SecurityInterior"));
            Wall(security, "CorridorNorth", true, 1.325f, 26f, 36f, 3f, wall, new Gap(30f, DoorWidth, "SecurityControlRoom"));
            Wall(security, "CorridorSouth", true, -1.325f, 26f, 36f, 3f, wall, new Gap(33f, DoorWidth, "SecurityUtilityRoom"));
            IndoorCover(security, "MonitorDesk", Point(28.3f, 4.75f), 1.5f, 0.8f, false, true);
            IndoorCover(security, "ServerCabinet", Point(33.4f, 4.75f), 1.15f, 1.2f, true, false);
            IndoorCover(security, "UtilityCabinet", Point(29f, -4.3f), 1.25f, 1.2f, true, false);
        }

        private void CreateExtraction()
        {
            Transform zone = Group(geometry, "F_Extraction", Vector3.zero);
            Solid(zone, "SecurityBooth", Point(32.2f, 24.2f), 2.6f, 2.6f, 2.65f, wall);
            Solid(zone, "ExtractionVan", Point(31.7f, 31.3f), 2.3f, 4.4f, 2.1f, metal);
            OutsideCover("NorthGateCover", Point(27.75f, 23.6f), 0.95f, 1.7f, false, true);
            OutsideCover("NorthRoadCover", Point(18.2f, 30.8f), 1.2f, 2.4f, true, true);
            OutsideCover("EastBypassCover", Point(34f, 16.3f), 1.1f, 2.4f, true, true);
            OutsideCover("EastBypassLowCover", Point(30f, 11.8f), 2.1f, 1f, false, false);
        }

        private void CreateAnchors()
        {
            Transform spawn = Group(anchors, "OperatorSpawns", Vector3.zero);
            Marker(spawn, "Alpha", Point(-1.8f, -27f), MissionMarkerKind.Spawn);
            Marker(spawn, "Bravo", Point(0f, -27f), MissionMarkerKind.Spawn);
            Marker(spawn, "Charlie", Point(1.8f, -27f), MissionMarkerKind.Spawn);

            Transform entries = Group(anchors, "Entries", Vector3.zero);
            for (int i = 0; i < EntryNames.Length; i++)
            {
                Transform entry = Marker(entries, EntryNames[i], EntryThresholds[i], MissionMarkerKind.Entry);
                entry.rotation = Quaternion.LookRotation(EntryNormals[i]);
                Group(entry, "Outside", EntryThresholds[i] - EntryNormals[i] * 1.45f);
                Group(entry, "Inside", EntryThresholds[i] + EntryNormals[i] * 1.45f);
            }

            Transform objectives = Group(anchors, "ObjectiveSockets", Vector3.zero);
            Marker(objectives, "P1_Manifest", Point(-30.2f, 21.0f), MissionMarkerKind.Objective);
            Marker(objectives, "P2_Beacon_C17", Point(19.3f, 12.8f), MissionMarkerKind.Objective);
            Marker(objectives, "S1_Alarm", Point(34.3f, 2.6f), MissionMarkerKind.Objective);
            Marker(objectives, "S3_Keycard", Point(31.6f, 3.8f), MissionMarkerKind.Objective);
            Marker(objectives, "CameraTerminal", Point(28.5f, 3.6f), MissionMarkerKind.Objective);
            Marker(anchors, "F_Extraction", Extraction, MissionMarkerKind.Extraction, 4f);

            Transform cameras = Group(anchors, "CameraSockets", Vector3.zero);
            CameraMarker(cameras, "B_CameraWest", new Vector3(-29f, 2.05f, -15.9f), Vector3.forward);
            CameraMarker(cameras, "B_CameraEast", new Vector3(18f, 2.05f, -16.1f), Vector3.forward);
            CameraMarker(cameras, "E_Camera", new Vector3(33.8f, 2.05f, -5.7f), Vector3.forward);
            CameraMarker(cameras, "F_Camera", new Vector3(24.7f, 2.05f, 25.7f), Vector3.back);

            Transform patrols = Group(anchors, "PatrolLaneProbes", Vector3.zero);
            Lane(patrols, "B_West", Point(-31f, -7.5f), Point(-18f, -7.5f), Point(-29.5f, -7.5f));
            Lane(patrols, "B_East", Point(12.7f, -7.5f), Point(21.8f, -7.5f), Point(19f, -7.5f));
            Lane(patrols, "C_Hall", Point(10f, 13f), Point(17.2f, 13f), Point(15.5f, 13f));
            Lane(patrols, "D_Corridor", Point(-32.6f, 18f), Point(-21.5f, 18f), Point(-30f, 18f));
            Lane(patrols, "F_Gate", Point(24f, 24.3f), Point(24f, 32.8f), Point(24f, 29f));

            Marker(lights, "B_LightPool_West", Point(-21f, -7.5f), MissionMarkerKind.LightPool, 5f);
            Marker(lights, "B_LightPool_East", Point(12f, -7.5f), MissionMarkerKind.LightPool, 5f);
        }

        private static void Lane(Transform parent, string name, Vector3 start, Vector3 end, Vector3 crossing)
        {
            Transform lane = Marker(parent, name, start, MissionMarkerKind.Patrol);
            Group(lane, "End", end);
            Group(lane, "SquadCrossing", crossing);
        }

        private static void CameraMarker(Transform parent, string name, Vector3 position, Vector3 forward)
        {
            Transform anchor = Marker(parent, name, position, MissionMarkerKind.Camera);
            anchor.rotation = Quaternion.LookRotation(forward);
        }

        private void OutsideCover(string name, Vector3 position, float width, float depth, bool high, bool slot)
        {
            Solid(exteriorCover, name, position, width, depth, high ? 2f : 1f, high ? metal : low);
            if (slot) AddCoverPoint(name, position, width, depth, high);
        }

        private void IndoorCover(Transform parent, string name, Vector3 position, float width, float depth, bool high, bool slot)
        {
            Solid(parent, name, position, width, depth, high ? 2f : 1f, high ? metal : low);
            if (slot) AddCoverPoint(name, position, width, depth, high);
        }

        private void AddCoverPoint(string name, Vector3 center, float width, float depth, bool high)
        {
            Transform parent = anchors.Find("CoverPoints");
            if (parent == null) parent = Group(anchors, "CoverPoints", Vector3.zero);
            Vector3 offset = Vector3.back * (depth * 0.5f + 0.58f);
            if (high) offset += Vector3.right * Mathf.Max(0f, width * 0.5f - 0.38f);
            Transform node = Group(parent, name, center + offset);
            var point = node.gameObject.AddComponent<CoverPoint>();
            var data = new SerializedObject(point);
            data.FindProperty("height").intValue = (int)(high ? CoverHeight.High : CoverHeight.Low);
            data.FindProperty("sidePeek").vector3Value = high ? Vector3.right * 0.92f : Vector3.zero;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private readonly struct Gap
        {
            public readonly float Center, Width;
            public readonly string Name;
            public Gap(float center, float width, string name) { Center = center; Width = width; Name = name; }
        }

        private void Wall(Transform parent, string name, bool horizontal, float constant, float start, float end,
            float height, Material material, params Gap[] gaps)
        {
            const float thickness = 0.25f;
            float cursor = start;
            foreach (Gap gap in gaps)
            {
                float min = gap.Center - gap.Width * 0.5f, max = gap.Center + gap.Width * 0.5f;
                if (min < cursor || max > end) throw new InvalidOperationException("Invalid door opening " + gap.Name);
                Segment(cursor, min);
                Vector3 point = At(gap.Center);
                Solid(parent, gap.Name + "_Lintel", point, horizontal ? gap.Width : thickness,
                    horizontal ? thickness : gap.Width, height - DoorHeight, amber, DoorHeight);
                Area(gap.Name, "Door", point, new Vector3(horizontal ? gap.Width : 1.3f, 3f, horizontal ? 1.3f : gap.Width));
                Transform sockets = anchors.Find("DoorSockets");
                if (sockets == null) sockets = Group(anchors, "DoorSockets", Vector3.zero);
                Group(sockets, gap.Name, point).rotation = Quaternion.LookRotation(horizontal ? Vector3.forward : Vector3.right);
                cursor = max;
            }
            Segment(cursor, end);

            Vector3 At(float along) => horizontal ? Point(along, constant) : Point(constant, along);
            void Segment(float min, float max)
            {
                if (max <= min) return;
                float span = max - min;
                Solid(parent, name, At((min + max) * 0.5f), horizontal ? span : thickness,
                    horizontal ? thickness : span, height, material);
            }
        }

        internal void AddRestrictedVolumes()
        {
            Area("Patio_Light_W", "Restricted", Point(-21f, -7.5f), new Vector3(4f, 3f, 3f));
            Area("Patio_Light_E", "Restricted", Point(12f, -7.5f), new Vector3(4f, 3f, 3f));
            Area("CentralServiceRoad", "Restricted", Point(26.5f, -10.5f), new Vector3(3f, 3f, 5f));
        }

        private void Area(string name, string area, Vector3 point, Vector3 size)
        {
            Transform areas = geometry.Find("NavAreas");
            if (areas == null) areas = Group(geometry, "NavAreas", Vector3.zero);
            var volume = Group(areas, area + "_" + name, point + Vector3.up).gameObject.AddComponent<NavMeshModifierVolume>();
            volume.gameObject.layer = 8;
            volume.center = Vector3.zero;
            volume.area = NavMesh.GetAreaFromName(area);
            volume.size = size;
        }

        private static void Floor(Transform parent, string name, float x0, float x1, float z0, float z1,
            Material material, FootstepSurface footstep = FootstepSurface.Concrete)
        {
            var block = Solid(parent, name, Point((x0 + x1) * 0.5f, (z0 + z1) * 0.5f), x1 - x0, z1 - z0, 0.5f, material, -0.5f);
            if (footstep == FootstepSurface.Concrete) return;
            var data = new SerializedObject(block.AddComponent<NoiseSurface>());
            data.FindProperty("surface").intValue = (int)footstep;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject Solid(Transform parent, string name, Vector3 floor, float width, float depth, float height,
            Material material, float elevation = 0f)
        {
            Vector3 size = new Vector3(width, height, depth);
            ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            GameObject obj = mesh.gameObject;
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.position = floor + Vector3.up * (elevation + height * 0.5f);
            obj.layer = 8;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            foreach (Collider previous in obj.GetComponents<Collider>()) Object.DestroyImmediate(previous);
            obj.AddComponent<BoxCollider>().size = size;
            GameObjectUtility.SetStaticEditorFlags(obj, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return obj;
        }

        internal static Transform Marker(Transform parent, string name, Vector3 point, MissionMarkerKind kind, float radius = 0f)
        {
            Transform transform = Group(parent, name, point);
            var marker = new SerializedObject(transform.gameObject.AddComponent<MissionLayoutMarker>());
            marker.FindProperty("kind").intValue = (int)kind;
            marker.FindProperty("radius").floatValue = radius;
            marker.ApplyModifiedPropertiesWithoutUndo();
            return transform;
        }

        internal static Transform Group(Transform parent, string name, Vector3 point)
        {
            var transform = new GameObject(name).transform;
            transform.SetParent(parent, false);
            transform.position = point;
            return transform;
        }

        internal static Vector3 Point(float x, float z) => new Vector3(x, 0f, z);
        private static Material MaterialAt(string name)
            => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Greybox/" + name + ".mat");
    }
}
