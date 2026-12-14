using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Stealth;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using static BlackoutProtocol.Editor.MissionBlockoutLayout;

namespace BlackoutProtocol.Editor
{
    internal static class MissionBlockoutValidation
    {
        private const int GeometryLayer = 1 << 8;
        private static readonly Vector3[] SampleOffsets = { Vector3.up * 1.7f, Vector3.up * 1.2f, Vector3.up * 0.3f };

        internal static void GenerateBlindSpots(Transform anchors)
        {
            var filter = Filter("Operator");
            foreach (Transform camera in anchors.Find("CameraSockets"))
            {
                var spots = new List<Vector3>(2);
                Vector3 origin = camera.position;
                Vector3 ground = new Vector3(origin.x, 0f, origin.z);
                for (float depth = 4f; depth <= 16f && spots.Count < 2; depth += 1f)
                {
                    for (int side = -6; side <= 6 && spots.Count < 2; side++)
                    {
                        Vector3 requested = ground + camera.forward * depth + camera.right * (side * 0.75f);
                        if (!NavMesh.SamplePosition(requested, out NavMeshHit hit, 0.22f, filter)
                            || Mathf.Abs(hit.position.y) > 0.15f || !IsBlind(camera, hit.position)) continue;
                        if (spots.Count > 0 && (spots[0] - hit.position).sqrMagnitude < 2.5f * 2.5f) continue;
                        spots.Add(hit.position);
                    }
                }

                if (spots.Count != 2) throw new InvalidOperationException("Missing two occluded NavMesh positions at " + camera.name);
                for (int i = 0; i < spots.Count; i++)
                    Marker(camera, "Blind_" + (i + 1), spots[i], MissionMarkerKind.BlindSpot, 0.55f);
            }
        }

        internal static void Validate(Transform geometry, Transform anchors, Transform lights)
        {
            var report = new StringBuilder();
            Directory.CreateDirectory("Logs/Day12");
            try
            {
                Physics.SyncTransforms();
                var surfaces = geometry.GetComponents<NavMeshSurface>();
                Check(surfaces.Length == 2 && Array.TrueForAll(surfaces, surface => surface.navMeshData != null), "Two baked surfaces are required.");
                Check(NavMesh.GetAreaCost(NavMesh.GetAreaFromName("Door")) == 2f, "Door area cost");
                Check(NavMesh.GetAreaCost(NavMesh.GetAreaFromName("Restricted")) == 3f, "Restricted area cost");

                var floor = geometry.Find("Ground_90x70").GetComponentsInChildren<BoxCollider>();
                Bounds bounds = floor[0].bounds;
                foreach (BoxCollider tile in floor) bounds.Encapsulate(tile.bounds);
                Check(Mathf.Abs(bounds.size.x - 90f) < 0.01f && Mathf.Abs(bounds.size.z - 70f) < 0.01f, "Playable ground dimensions");
                var grid = geometry.Find("ModularGrid_2m").GetComponent<MeshFilter>().sharedMesh;
                Vector3[] gridVertices = grid.vertices;
                Check(grid.vertexCount == 160 && Mathf.Abs(gridVertices[2].x - gridVertices[0].x - 2f) < 0.001f, "Modular 2 m grid");
                var doors = anchors.Find("DoorSockets");
                int standardDoors = 0;
                foreach (Transform socket in doors)
                {
                    BoxCollider lintel = FindBox(geometry, socket.name + "_Lintel");
                    float span = Mathf.Max(lintel.size.x, lintel.size.z);
                    if (span > 2f) continue;
                    Check(Mathf.Abs(span - DoorWidth) < 0.001f && Mathf.Abs(lintel.bounds.min.y - DoorHeight) < 0.001f, socket.name + " door opening");
                    standardDoors++;
                }
                Check(standardDoors >= 12, "Pedestrian door count");
                report.AppendLine($"Geometry: {bounds.size.x:F0} x {bounds.size.z:F0} m, 2 m grid, {standardDoors} pedestrian openings at 1.1 x 2.2 m.");
                Check(anchors.Find("F_Extraction").GetComponent<MissionLayoutMarker>().Radius == 4f, "Extraction radius");

                var covers = anchors.Find("CoverPoints").GetComponentsInChildren<CoverPoint>();
                int low = 0, high = 0;
                foreach (CoverPoint cover in covers)
                {
                    BoxCollider block = FindBox(geometry, cover.name);
                    Check(Mathf.Abs(block.bounds.size.y - (cover.Height == CoverHeight.Low ? 1f : 2f)) < 0.001f,
                        "Cover height: " + cover.name);
                    if (cover.Height == CoverHeight.Low) low++;
                    else high++;
                }
                Check(low > 0 && high > 0, "Both cover profiles are required");
                report.AppendLine($"CoverPoint assets: {low} low and {high} high.");

                foreach (string agent in new[] { "Operator", "Guard" })
                {
                    NavMeshQueryFilter filter = Filter(agent);
                    var settings = NavMesh.GetSettingsByID(filter.agentTypeID);
                    Check(Mathf.Approximately(settings.agentRadius, 0.35f) && Mathf.Approximately(settings.agentHeight, 1.8f)
                        && Mathf.Approximately(settings.agentClimb, 0.4f) && Mathf.Approximately(settings.agentSlope, 40f),
                        "Agent settings: " + agent);
                    ValidateRoutes(report, geometry, anchors, covers, filter, agent);
                }
                ValidateExteriorCoverGaps(report, geometry.Find("ExteriorCover"));
                ValidateInteriorWidths(report);
                ValidateSightlines(report);
                ValidateCameraSpots(report, anchors);
                ValidatePools(report, lights);
                report.AppendLine("PASS");
            }
            catch (Exception error)
            {
                report.AppendLine("FAIL: " + error.Message);
                throw;
            }
            finally
            {
                File.WriteAllText("Logs/Day12/Validation.txt", report.ToString());
            }
        }

        private static void ValidateRoutes(StringBuilder report, Transform geometry, Transform anchors, CoverPoint[] covers, NavMeshQueryFilter filter, string agent)
        {
            int doorMask = 1 << NavMesh.GetAreaFromName("Door");
            int restricted = 1 << NavMesh.GetAreaFromName("Restricted");
            Check((Sample(Point(26.5f, -10.5f), filter, "Restricted road").mask & restricted) != 0, "Restricted road area: " + agent);
            foreach (Transform spawn in anchors.Find("OperatorSpawns")) Sample(spawn.position, filter, "Spawn " + spawn.name);
            foreach (Transform objective in anchors.Find("ObjectiveSockets")) Sample(objective.position, filter, objective.name);
            foreach (CoverPoint cover in covers) Sample(cover.Position, filter, "Cover " + cover.name);
            foreach (Transform door in anchors.Find("DoorSockets"))
            {
                Vector3 center = Sample(door.position, filter, door.name).position;
                Check((Sample(center, filter, door.name).mask & doorMask) != 0, "Door area: " + agent + "/" + door.name);
            }

            foreach (Transform entry in anchors.Find("Entries"))
            {
                var from = Sample(entry.Find("Outside").position, filter, entry.name);
                var to = Sample(entry.Find("Inside").position, filter, entry.name);
                Check(!NavMesh.Raycast(from.position, to.position, out _, filter), agent + " cannot directly cross " + entry.name);
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 direction = Quaternion.AngleAxis(45f * i, Vector3.up) * Vector3.forward;
                Sample(Extraction + direction * 4f, filter, "Extraction rim " + i);
            }

            Transform entries = anchors.Find("Entries");
            Vector3 spawnPoint = anchors.Find("OperatorSpawns/Bravo").position;
            Vector3 p1 = anchors.Find("ObjectiveSockets/P1_Manifest").position;
            Vector3 p2 = anchors.Find("ObjectiveSockets/P2_Beacon_C17").position;
            Vector3 security = anchors.Find("ObjectiveSockets/CameraTerminal").position;
            Vector3 Outside(int entry) => entries.Find(EntryNames[entry] + "/Outside").position;
            Vector3 Inside(int entry) => entries.Find(EntryNames[entry] + "/Inside").position;

            float west = PathLength(filter, spawnPoint, Outside(0), Inside(0), Point(-29.5f, -7.5f), Point(-30f, 8.6f),
                Point(-30f, 18f), p1, Point(-20f, 18f), Point(-6f, 12.5f), Point(15.5f, 13f), p2,
                Point(19.5f, 24f), Point(24f, 29f), Extraction);
            float east = PathLength(filter, spawnPoint, Point(40f, -20.5f), Outside(1), Inside(1), security,
                Point(26f, 0f), p1, p2, Point(24f, 29f), Extraction);
            float south = PathLength(filter, spawnPoint, Outside(2), Inside(2), Point(19f, -7.5f), Point(15f, 4.8f),
                p2, p1, Point(24f, 29f), Extraction);
            report.AppendLine($"{agent}: E1 {west:F1} m, E2 {east:F1} m, E3 {south:F1} m. All complete via objectives and extraction.");
            ValidatePatrolLanes(report, anchors.Find("PatrolLaneProbes"), filter, agent);
            if (agent == "Operator") ValidateCoverSpacing(report, geometry, filter);
        }

        private static void ValidatePatrolLanes(StringBuilder report, Transform parent, NavMeshQueryFilter filter, string agent)
        {
            foreach (Transform lane in parent)
            {
                Vector3 from = Sample(lane.position, filter, lane.name).position;
                Vector3 to = Sample(lane.Find("End").position, filter, lane.name).position;
                Vector3 cross = Sample(lane.Find("SquadCrossing").position, filter, lane.name).position;
                Check(!NavMesh.Raycast(from, to, out _, filter), "Patrol lane blocked: " + agent + "/" + lane.name);
                Vector3 side = Vector3.Cross(Vector3.up, (to - from).normalized);
                float minWidth = float.PositiveInfinity;
                int steps = Mathf.CeilToInt(Vector3.Distance(from, to) / 0.65f);
                for (int i = 0; i <= steps; i++)
                {
                    Vector3 point = Vector3.Lerp(from, to, i / (float)steps) + Vector3.up;
                    minWidth = Mathf.Min(minWidth, Clearance(point, side) + Clearance(point, -side));
                }
                Check(minWidth >= 2.49f, $"Patrol width {agent}/{lane.name}: {minWidth:F2} m");
                Vector3 line = (to - from).normalized;
                Check(Vector3.Cross(line, cross - from).sqrMagnitude < 0.06f && Vector3.Dot(line, cross - from) >= 0f
                    && Vector3.Dot(line, to - cross) >= 0f, "Patrol/route crossing: " + lane.name);
                report.AppendLine($"{agent} patrol {lane.name}: min. clearance {minWidth:F2} m, squad crossing on lane.");
            }
        }

        private static float Clearance(Vector3 point, Vector3 side)
            => Physics.Raycast(point, side, out RaycastHit hit, 3f, GeometryLayer, QueryTriggerInteraction.Ignore) ? hit.distance : 3f;

        private static void ValidateCoverSpacing(StringBuilder report, Transform geometry, NavMeshQueryFilter filter)
        {
            var outdoorCover = geometry.Find("ExteriorCover").GetComponentsInChildren<BoxCollider>();
            Check(outdoorCover.Length > 0, "Exterior cover geometry");
            var lanes = new[]
            {
                (Point(-26f, -27.5f), Point(26f, -27.5f)),
                (Point(39.1f, -17f), Point(39.1f, 0f)),
                (Point(-30f, -16.55f), Point(-30f, 8.6f)),
                (Point(-30f, -7.5f), Point(22.7f, -7.5f)),
                (Point(-10.5f, 5f), Point(-10.5f, 23f)),
                (Point(24.3f, 8.7f), Point(24f, 25f)),
                (Point(24f, 27.1f), Point(24f, 34f))
            };
            float worst = 0f;
            Vector3 farthest = default;
            foreach (var lane in lanes)
            {
                var path = new NavMeshPath();
                Check(NavMesh.CalculatePath(Sample(lane.Item1, filter, "Cover lane").position,
                    Sample(lane.Item2, filter, "Cover lane").position, filter, path)
                    && path.status == NavMeshPathStatus.PathComplete, "Exterior cover lane path");
                Vector3[] corners = path.corners;
                for (int i = 1; i < corners.Length; i++)
                {
                    float span = Vector3.Distance(corners[i - 1], corners[i]);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(span / 0.5f));
                    for (int step = 0; step <= steps; step++)
                    {
                        Vector3 point = Vector3.Lerp(corners[i - 1], corners[i], step / (float)steps);
                        float closest = float.PositiveInfinity;
                        foreach (BoxCollider obstacle in outdoorCover)
                        {
                            Bounds bounds = obstacle.bounds;
                            float dx = Mathf.Max(0f, Mathf.Abs(point.x - bounds.center.x) - bounds.extents.x);
                            float dz = Mathf.Max(0f, Mathf.Abs(point.z - bounds.center.z) - bounds.extents.z);
                            closest = Mathf.Min(closest, dx * dx + dz * dz);
                        }
                        if (closest <= worst * worst) continue;
                        worst = Mathf.Sqrt(closest);
                        farthest = point;
                    }
                }
            }
            Check(worst <= 6f, $"Outdoor cover gap {worst:F2} m at {farthest}");
            report.AppendLine($"Exterior: 7 NavMesh transects sampled every 0.5 m. Worst distance to physical cover: {worst:F2} m.");
        }

        private static void ValidateExteriorCoverGaps(StringBuilder report, Transform group)
        {
            BoxCollider[] cover = group.GetComponentsInChildren<BoxCollider>();
            float worst = 0f;
            for (int i = 0; i < cover.Length; i++)
            {
                Bounds current = cover[i].bounds;
                float nearest = float.PositiveInfinity;
                for (int j = 0; j < cover.Length; j++)
                {
                    if (i == j) continue;
                    Bounds other = cover[j].bounds;
                    float dx = Mathf.Max(0f, Mathf.Max(current.min.x - other.max.x, other.min.x - current.max.x));
                    float dz = Mathf.Max(0f, Mathf.Max(current.min.z - other.max.z, other.min.z - current.max.z));
                    nearest = Mathf.Min(nearest, dx * dx + dz * dz);
                }
                Check(nearest <= 36.01f, "Exterior cover gap: " + cover[i].name);
                worst = Mathf.Max(worst, nearest);
            }
            report.AppendLine($"Exterior cover edges: worst nearest gap {Mathf.Sqrt(worst):F2} m across {cover.Length} colliders.");
        }

        private static void ValidateInteriorWidths(StringBuilder report)
        {
            Measure("D office corridor", Point(-27f, 18f));
            Measure("E security corridor", Point(31.5f, 0f));

            void Measure(string label, Vector3 center)
            {
                Vector3 eye = center + Vector3.up;
                bool northWall = Physics.Raycast(eye, Vector3.forward, out RaycastHit north, 2f, GeometryLayer, QueryTriggerInteraction.Ignore);
                bool southWall = Physics.Raycast(eye, Vector3.back, out RaycastHit south, 2f, GeometryLayer, QueryTriggerInteraction.Ignore);
                float width = north.distance + south.distance;
                Check(northWall && southWall && width >= 1.99f && width <= 2.51f, label + " width");
                report.AppendLine($"{label}: {width:F2} m (2.0 to 2.5 m).");
            }
        }

        private static void ValidateSightlines(StringBuilder report)
        {
            Probe("D corridor", Point(-26f, 18.65f), Vector3.right, 15f);
            Probe("D manager room", Point(-32f, 21f), Vector3.right, 15f);
            Probe("C west hall", Point(5f, 8f), Vector3.forward, 15f);
            Probe("C east hall", Point(20f, 8f), Vector3.forward, 15f);
            Probe("E corridor", Point(29f, 0.65f), Vector3.right, 15f);
            Probe("A approach", Point(0f, -27f), Vector3.right, 30f);
            Probe("A diagonal", Point(0f, -27f), Quaternion.Euler(0f, -13f, 0f) * Vector3.right, 30f);
            Probe("Southwest perimeter diagonal", Point(-40f, -20f), Quaternion.Euler(0f, 10f, 0f) * Vector3.right, 30f);
            Probe("B west aisle diagonal", Point(-30f, -7.5f), Quaternion.Euler(0f, 2f, 0f) * Vector3.right, 30f);
            Probe("North perimeter walkway", Point(-30f, 29.4f), Vector3.right, 30f);
            Probe("B west crossing", Point(-31f, -7.5f), Vector3.right, 30f);
            Probe("B east crossing", Point(22f, -7.5f), Vector3.left, 30f);
            Probe("West shadow", Point(-30f, -17f), Vector3.forward, 30f);
            Probe("E service road", Point(26.6f, -15f), Vector3.forward, 30f);
            Probe("F north road", Point(24.7f, 22f), Vector3.forward, 30f);
            void Probe(string label, Vector3 from, Vector3 direction, float max)
            {
                Check(Physics.Raycast(from + Vector3.up * 1.65f, direction, out RaycastHit hit, max,
                    GeometryLayer, QueryTriggerInteraction.Ignore), "Sightline exceeds " + max + " m: " + label);
                report.AppendLine($"LOS {label}: {hit.distance:F2} m (limit {max:F0}).");
            }
        }

        private static void ValidateCameraSpots(StringBuilder report, Transform anchors)
        {
            Transform cameras = anchors.Find("CameraSockets");
            Check(cameras.childCount == 4, "Four planned camera positions");
            foreach (Transform camera in cameras)
            {
                Check(camera.childCount == 2, "Two blind spots: " + camera.name);
                foreach (Transform spot in camera)
                    Check(IsBlind(camera, Sample(spot.position, Filter("Operator"), spot.name).position),
                        camera.name + " spot lacks physical occlusion");
                Check(Vector3.Distance(camera.GetChild(0).position, camera.GetChild(1).position) >= 2.5f, camera.name + " spot separation");
                report.AppendLine($"{camera.name}: 2 NavMesh points inside the sweep blocked at head, torso and feet.");
            }
        }

        private static void ValidatePools(StringBuilder report, Transform lights)
        {
            Check(lights.childCount == 2, "Two planned light pools");
            foreach (Transform light in lights)
            {
                float radius = light.GetComponent<MissionLayoutMarker>().Radius;
                Check(radius >= 4f && radius <= 6f, "Light pool diameter");
                report.AppendLine($"{light.name}: planned diameter {radius * 2f:F1} m.");
            }
            Check(Vector3.Distance(lights.GetChild(0).position, lights.GetChild(1).position) > 12f, "Light pools need a shadow gap");
        }

        private static bool IsBlind(Transform camera, Vector3 point)
        {
            Vector3 origin = camera.position;
            Vector3 horizontal = point - origin;
            horizontal.y = 0f;
            if (horizontal.sqrMagnitude > VisionSensor.CameraRange * VisionSensor.CameraRange
                || Vector3.Dot(camera.forward, horizontal.normalized) < 0.8660254f) return false;
            foreach (Vector3 offset in SampleOffsets)
                if (!Physics.Linecast(origin, point + offset, GeometryLayer, QueryTriggerInteraction.Ignore)) return false;
            return true;
        }

        private static float PathLength(NavMeshQueryFilter filter, params Vector3[] checkpoints)
        {
            float total = 0f;
            var path = new NavMeshPath();
            for (int i = 1; i < checkpoints.Length; i++)
            {
                Vector3 start = Sample(checkpoints[i - 1], filter, "Route checkpoint").position;
                Vector3 end = Sample(checkpoints[i], filter, "Route checkpoint").position;
                Check(NavMesh.CalculatePath(start, end, filter, path) && path.status == NavMeshPathStatus.PathComplete,
                    $"Disconnected route {start} to {end}");
                Vector3[] corners = path.corners;
                for (int j = 1; j < corners.Length; j++) total += Vector3.Distance(corners[j - 1], corners[j]);
            }
            return total;
        }

        private static BoxCollider FindBox(Transform geometry, string name)
        {
            foreach (BoxCollider collider in geometry.GetComponentsInChildren<BoxCollider>())
                if (collider.name == name) return collider;
            throw new InvalidOperationException("Missing geometry " + name);
        }

        private static NavMeshHit Sample(Vector3 position, NavMeshQueryFilter filter, string name)
        {
            Check(NavMesh.SamplePosition(position, out NavMeshHit hit, 0.25f, filter)
                && Mathf.Abs(hit.position.y - position.y) <= 0.12f,
                $"{name} is off the NavMesh at {position}");
            return hit;
        }

        private static NavMeshQueryFilter Filter(string name)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = Day12Builder.AgentId(name), areaMask = NavMesh.AllAreas };
            filter.SetAreaCost(NavMesh.GetAreaFromName("Door"), 2f);
            filter.SetAreaCost(NavMesh.GetAreaFromName("Restricted"), 3f);
            return filter;
        }

        private static void Check(bool result, string message)
        {
            if (!result) throw new InvalidOperationException(message);
        }
    }
}
