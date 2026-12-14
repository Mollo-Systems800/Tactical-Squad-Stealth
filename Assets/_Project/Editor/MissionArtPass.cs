using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.ProBuilder;
using EditorUtility = UnityEditor.EditorUtility;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static BlackoutProtocol.Editor.Day14Builder;

namespace BlackoutProtocol.Editor
{
    internal sealed class MissionArtPass
    {
        private const string ArtRoot = "M01_Art_D14";
        private const string PropRoot = "Art_D14";
        private const string Lit = "Universal Render Pipeline/Lit";
        private const string Kenney = "Assets/ThirdParty/Kenney/";
        private readonly Material asphalt, grass, concrete, metal, trim, amber, red, teal, green, fixture, car, factory;
        private readonly Transform artRoot;
        private readonly Dictionary<Material, List<Matrix4x4>> pieces = new Dictionary<Material, List<Matrix4x4>>();

        private MissionArtPass(Transform root)
        {
            artRoot = root;
            asphalt = Surface("Asphalt", new Color32(77, 93, 108, 255), 0f, 0.24f);
            grass = Surface("DampGround", new Color32(56, 81, 77, 255), 0f, 0.12f);
            concrete = Surface("Concrete", new Color32(111, 128, 143, 255), 0f, 0.25f);
            metal = Surface("GraphiteSteel", new Color32(66, 84, 99, 255), 0.42f, 0.33f);
            trim = Surface("SteelTrim", new Color32(140, 158, 166, 255), 0.42f, 0.42f);
            amber = Surface("SafetyYellow", new Color32(226, 167, 63, 255), 0.05f, 0.31f);
            red = Surface("OxideRed", new Color32(143, 65, 59, 255), 0.15f, 0.32f);
            teal = Surface("HarborTeal", new Color32(40, 109, 114, 255), 0.18f, 0.36f);
            green = Surface("Olive", new Color32(82, 105, 75, 255), 0.15f, 0.32f);
            fixture = Surface("LampGlass", new Color32(237, 201, 128, 255), 0f, 0.45f);
            fixture.EnableKeyword("_EMISSION");
            fixture.SetColor("_EmissionColor", new Color(1.4f, 0.68f, 0.22f));
            fixture.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            SetGroundTexture();
            car = Atlas("car-kit", "KenneyVehicle", 0.28f);
            factory = Atlas("factory-kit", "KenneyFactory", 0.23f);
        }

        internal static void Apply(Scene geometry, Scene gameplay)
        {
            Transform parent = Day13Builder.Find(geometry, "Geometry_Root");
            Transform blockout = parent.Find(Day12Builder.GeometryName);
            Require(blockout != null, "Run Day 12 before the art pass.");
            Day13Builder.Delete(parent.Find(ArtRoot));
            Transform root = Day13Builder.Child(parent, ArtRoot, Vector3.zero);
            var pass = new MissionArtPass(root);
            pass.DressGeometry(blockout);
            pass.DressGameplay(gameplay);
            pass.AddYardMarkings();
            pass.AddOcclusionVolume();
            EditorSceneManager.MarkSceneDirty(geometry);
            EditorSceneManager.MarkSceneDirty(gameplay);
        }

        private void DressGeometry(Transform blockout)
        {
            blockout.Find("ModularGrid_2m").gameObject.SetActive(false);
            int container = 0;
            foreach (ProBuilderMesh mesh in blockout.GetComponentsInChildren<ProBuilderMesh>())
            {
                Transform block = mesh.transform;
                string name = block.name, zone = block.parent.name;
                var collider = block.GetComponent<BoxCollider>();
                var renderer = block.GetComponent<MeshRenderer>();
                Vector3 size = collider.size;
                bool terrain = zone == "Ground_90x70";
                bool perimeter = zone == "PerimeterFencing";
                bool containerShell = name.StartsWith("Container", StringComparison.Ordinal)
                    || name.StartsWith("StackedContainer", StringComparison.Ordinal);
                renderer.enabled = true;
                renderer.sharedMaterial = terrain ? (block.name == "SouthGrass" || block.name == "WestShadow" ? grass : asphalt)
                    : perimeter ? metal : zone == "C_Warehouse_2Halls" ? metal : concrete;
                bool occluder = !terrain && size.y >= 2f && Mathf.Max(size.x, size.z) >= 1.5f;
                SetGI(renderer, true, occluder);
                mesh.Optimize(true);

                if (containerShell)
                {
                    Material paint = name == "Container_C17" ? teal : (container++ % 4) switch
                    {
                        0 => teal, 1 => red, 2 => metal, _ => green
                    };
                    renderer.sharedMaterial = paint;
                    Container(block.position, size, paint);
                    continue;
                }
                if (perimeter)
                {
                    Fence(block.position, size);
                    continue;
                }
                if (terrain || zone == "LevelBoundary" || name == "DrainageEdge") continue;
                if (name == "ExtractionVan")
                {
                    Model(artRoot, "Extraction vehicle", "car-kit", "van", car, block.position, size * 0.98f);
                    renderer.enabled = false;
                    continue;
                }
                if (name == "Forklift")
                {
                    Model(artRoot, "Forklift cargo", "factory-kit", "box-wide", factory,
                        block.position + new Vector3(0f, 0.155f, -0.34f), new Vector3(size.x * 0.88f, 0.64f, size.z * 0.51f));
                    renderer.sharedMaterial = metal;
                    Add(amber, block.position + new Vector3(0f, size.y * 0.505f, size.z * 0.26f),
                        new Vector3(size.x * 0.90f, 0.025f, size.z * 0.35f));
                    continue;
                }
                if (name == "SecurityBooth")
                {
                    Add(metal, block.position + new Vector3(0f, size.y * 0.48f, 0f), new Vector3(size.x, 0.12f, size.z));
                    Add(teal, block.position + new Vector3(0f, 0.48f, -size.z * 0.50f),
                        new Vector3(size.x * 0.78f, 0.43f, 0.035f));
                    continue;
                }

                if (zone == "ExteriorCover" && size.y <= 1.05f)
                {
                    renderer.sharedMaterial = name.StartsWith("SouthBerm", StringComparison.Ordinal) ? green : concrete;
                    Add(name.Contains("Baffle") ? teal : amber, block.position + Vector3.up * (size.y * 0.5f),
                        new Vector3(size.x * 0.86f, 0.025f, size.z * 0.15f));
                    continue;
                }
                if (name.Contains("Rack") || name.Contains("Shelves") || name.Contains("Cabinet"))
                {
                    Cabinet(block.position, size);
                    continue;
                }
                if (name.Contains("Desk"))
                {
                    Add(metal, block.position + Vector3.up * (size.y * 0.49f),
                        new Vector3(size.x * 0.96f, 0.07f, size.z * 0.96f));
                    continue;
                }
                if (size.y > 2.4f)
                    Add(trim, block.position + Vector3.up * (size.y * 0.49f), new Vector3(size.x, 0.065f, size.z));
            }
            Flush("Modular meshes A–F");
        }

        private void Container(Vector3 center, Vector3 size, Material paint)
        {
            bool longZ = size.z > size.x;
            float length = longZ ? size.z : size.x;
            float width = longZ ? size.x : size.z;
            Quaternion turn = longZ ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.identity;
            void Part(Material material, Vector3 offset, Vector3 scale) => Add(material, center + turn * offset, scale, turn);

            int ribs = Mathf.Max(4, Mathf.RoundToInt(length / 0.43f));
            for (int i = 1; i < ribs; i++)
            {
                float x = (i / (float)ribs - 0.5f) * length;
                Part(paint, new Vector3(x, 0f, width * 0.5f), new Vector3(0.065f, size.y * 0.82f, 0.08f));
                Part(paint, new Vector3(x, 0f, -width * 0.5f), new Vector3(0.065f, size.y * 0.82f, 0.08f));
            }
            foreach (int side in new[] { -1, 1 })
            {
                Part(metal, new Vector3(0f, size.y * 0.46f, width * 0.495f * side), new Vector3(length, 0.095f, 0.08f));
                Part(metal, new Vector3(0f, -size.y * 0.46f, width * 0.495f * side), new Vector3(length, 0.095f, 0.08f));
                Part(trim, new Vector3(length * 0.5f, 0f, width * 0.22f * side), new Vector3(0.055f, size.y * 0.76f, 0.045f));
            }
            Part(trim, new Vector3(length * 0.5f, size.y * 0.13f, 0.22f), new Vector3(0.06f, 0.15f, 0.24f));
        }

        private void Fence(Vector3 center, Vector3 size)
        {
            bool longZ = size.z > size.x;
            float length = longZ ? size.z : size.x;
            float width = longZ ? size.x : size.z;
            Quaternion turn = longZ ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.identity;
            void Part(Material material, Vector3 offset, Vector3 scale) => Add(material, center + turn * offset, scale, turn);
            int panels = Mathf.Max(1, Mathf.CeilToInt(length / 2f));
            for (int i = 0; i <= panels; i++)
            {
                float x = (i / (float)panels - 0.5f) * Mathf.Max(0f, length - 0.10f);
                Part(trim, new Vector3(x, 0f, 0f), new Vector3(0.09f, size.y, width * 1.16f));
            }
            Part(metal, Vector3.up * (size.y * 0.46f), new Vector3(length, 0.055f, width * 1.14f));
            Part(trim, Vector3.up * (size.y * 0.16f), new Vector3(length, 0.045f, width * 1.10f));
        }

        private void Cabinet(Vector3 center, Vector3 size)
        {
            Add(metal, center + Vector3.up * (size.y * 0.48f), new Vector3(size.x, 0.06f, size.z));
            int segments = Mathf.Max(2, Mathf.RoundToInt(size.x / 0.85f));
            for (int i = 0; i < segments; i++)
            {
                float x = ((i + 0.5f) / segments - 0.5f) * size.x;
                Add(trim, center + new Vector3(x, 0f, -size.z * 0.49f), new Vector3(0.075f, size.y * 0.86f, 0.05f));
            }
        }

        private void DressGameplay(Scene gameplay)
        {
            Transform population = Day13Builder.Find(gameplay, Day13Builder.PopulationName);
            foreach ((string target, string primitive, string prop, Vector3 offset, Vector3 size) in new[]
            {
                ("P1_Manifest", "Objective prop", "screen-panel-wide", new Vector3(0f, 0.99f, 0f), new Vector3(0.49f, 0.23f, 0.36f)),
                ("P2_Beacon_C17", "Objective prop", "scanner-low", new Vector3(0f, 0.89f, 0f), new Vector3(0.46f, 0.26f, 0.39f)),
                ("Security/CameraTerminal", "Console", "screen-panel-wide", new Vector3(0f, 1.22f, 0f), new Vector3(0.63f, 0.29f, 0.41f)),
                ("Security/S1_Alarm", "Console", "scanner-low", new Vector3(0f, 1.15f, 0f), new Vector3(0.58f, 0.25f, 0.43f))
            })
            {
                Transform root = population.Find(target);
                Require(root != null, "Missing M01 interactable: " + target);
                root.Find(primitive).GetComponent<MeshRenderer>().sharedMaterial = metal;
                Day13Builder.Delete(root.Find(PropRoot));
                Transform look = Day13Builder.Child(root, PropRoot, Vector3.zero);
                Model(look, prop, "factory-kit", prop, factory, offset, size, false);
            }
            Transform access = population.Find("Access");
            foreach (Transform door in access)
            {
                Transform leaf = door.Find("Hinge/Leaf");
                if (leaf == null) continue;
                leaf.GetComponent<MeshRenderer>().sharedMaterial = door.name.StartsWith("E3", StringComparison.Ordinal) ? red : metal;
            }
        }

        private void AddYardMarkings()
        {
            for (int z = -15; z <= 21; z += 3)
                Add(amber, new Vector3(25.75f, 0.014f, z), new Vector3(0.115f, 0.022f, 1.2f));
            foreach (float x in new[] { -23f, -19f, 10f, 14f })
            {
                Add(trim, new Vector3(x, 0.013f, -7.5f), new Vector3(0.105f, 0.020f, 2.3f));
                Add(metal, new Vector3(x, 5.94f, -5.9f), new Vector3(0.075f, 0.40f, 0.075f));
            }
            foreach (float x in new[] { -21f, 12f })
            {
                Add(metal, new Vector3(x, 3.25f, -7.5f), new Vector3(0.15f, 6.5f, 0.15f));
                Add(metal, new Vector3(x, 6.66f, -7.5f), new Vector3(0.91f, 0.25f, 0.42f));
                Add(fixture, new Vector3(x, 6.511f, -7.5f), new Vector3(0.70f, 0.05f, 0.32f));
            }
            for (int i = 0; i < 7; i++)
            {
                float x = 23.05f + i * 0.43f;
                Add(amber, new Vector3(x, 0.014f, 26f), new Vector3(0.18f, 0.02f, 0.62f),
                    Quaternion.Euler(0f, -25f, 0f));
            }
            Flush("Road stripes and fixtures");
        }

        private void AddOcclusionVolume()
        {
            var volume = Day13Builder.Child(artRoot, "Tactical camera culling volume", new Vector3(0f, 26f, 0f))
                .gameObject.AddComponent<OcclusionArea>();
            volume.size = new Vector3(236f, 85f, 216f);

            StaticOcclusionCulling.smallestOccluder = 3f;
            StaticOcclusionCulling.smallestHole = 0.8f;
            StaticOcclusionCulling.backfaceThreshold = 100f;
        }

        private void Add(Material material, Vector3 position, Vector3 size, Quaternion rotation = default)
        {
            if (!pieces.TryGetValue(material, out var group))
            {
                group = new List<Matrix4x4>();
                pieces.Add(material, group);
            }
            if (rotation == default) rotation = Quaternion.identity;
            group.Add(Matrix4x4.TRS(position, rotation, size));
        }

        private void Flush(string name)
        {
            var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cube = primitive.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(primitive);
            foreach (var entry in pieces)
            {
                Transform root = Day13Builder.Child(artRoot, name + " · " + entry.Key.name, Vector3.zero);
                var mesh = new Mesh { name = root.name };
                var combine = new CombineInstance[entry.Value.Count];
                for (int i = 0; i < combine.Length; i++)
                    combine[i] = new CombineInstance { mesh = cube, transform = entry.Value[i] };
                mesh.CombineMeshes(combine, true);
                string path = ArtFolder + "/" + name.Replace('–', '-').Replace(' ', '_') + "_" + entry.Key.name + ".asset";
                Mesh stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (stored == null) { AssetDatabase.CreateAsset(mesh, path); stored = mesh; }
                else
                {
                    EditorUtility.CopySerialized(mesh, stored);
                    EditorUtility.SetDirty(stored);
                    UnityEngine.Object.DestroyImmediate(mesh);
                }
                root.gameObject.layer = 2;
                root.gameObject.AddComponent<MeshFilter>().sharedMesh = stored;
                MeshRenderer renderer = root.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = entry.Key;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                SetGI(renderer, false);
            }
            pieces.Clear();
        }

        private static void Model(Transform parent, string label, string kit, string name, Material material,
            Vector3 center, Vector3 size, bool isStatic = true)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Kenney + kit + "/" + name + ".fbx");
            Require(src != null, "Kenney model unavailable: " + kit + "/" + name);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            instance.name = label;
            var renderers = instance.GetComponentsInChildren<MeshRenderer>();
            Require(renderers.Length > 0, "Model has no mesh renderers: " + label);
            Bounds bounds = renderers[0].bounds;
            foreach (MeshRenderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                var materials = renderer.sharedMaterials;
                Array.Fill(materials, material);
                renderer.sharedMaterials = materials;
                if (isStatic) SetGI(renderer, false, true);
            }
            instance.transform.localScale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            Vector3 localCenter = parent.InverseTransformPoint(bounds.center);
            instance.transform.localPosition = center - Vector3.Scale(localCenter, instance.transform.localScale);
            foreach (Transform child in instance.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
            Require(instance.GetComponentsInChildren<Collider>(true).Length == 0, "Imported visual model includes a collider: " + label);
        }

        private void SetGroundTexture()
        {
            const string path = ArtFolder + "/GroundGrain.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                const int size = 128;
                texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
                texture.wrapMode = TextureWrapMode.Repeat;
                texture.filterMode = FilterMode.Trilinear;
                var pixels = new Color32[size * size];
                var random = new System.Random(1401);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float grain = Mathf.PerlinNoise(x * 0.12f + 3f, y * 0.12f + 7f);
                        byte grey = (byte)(205 + Mathf.RoundToInt(grain * 26f) + random.Next(0, 22));
                        pixels[y * size + x] = new Color32(grey, grey, grey, 255);
                    }
                texture.SetPixels32(pixels);
                texture.Apply(true);
                AssetDatabase.CreateAsset(texture, path);
            }
            foreach (Material ground in new[] { asphalt, grass })
            {
                ground.SetTexture("_BaseMap", texture);
                ground.SetTextureScale("_BaseMap", new Vector2(0.68f, 0.68f));
                EditorUtility.SetDirty(ground);
            }
        }

        private static Material Surface(string name, Color color, float metallic, float smoothness)
        {
            Material material = Day14Builder.Material(name, Lit);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Atlas(string kit, string name, float smoothness)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Kenney + kit + "/Textures/colormap.png");
            Require(texture != null, "Texture atlas missing: " + kit);
            Material material = Surface(name, new Color32(195, 207, 220, 255), 0.15f, smoothness);
            material.SetTexture("_BaseMap", texture);
            return material;
        }

        internal static void Validate(Scene geometry, Scene gameplay, StringBuilder report)
        {
            Transform root = Day13Builder.Find(geometry, "Geometry_Root").Find(ArtRoot);
            Transform blockout = Day13Builder.Find(geometry, "Geometry_Root").Find(Day12Builder.GeometryName);
            Require(root != null && root.GetComponentsInChildren<MeshRenderer>().Length >= 8, "Modular art is missing.");
            Require(root.GetComponentsInChildren<Collider>().Length == 0, "Art root cannot alter gameplay collision.");
            Require(!blockout.Find("ModularGrid_2m").gameObject.activeSelf, "Grid is still visible.");
            Require(root.Find("Extraction vehicle") != null, "Extraction vehicle is missing.");
            var population = Day13Builder.Find(gameplay, Day13Builder.PopulationName);
            foreach (string path in new[] { "P1_Manifest", "P2_Beacon_C17", "Security/CameraTerminal", "Security/S1_Alarm" })
                Require(population.Find(path + "/" + PropRoot).GetComponentInChildren<MeshRenderer>(true) != null, "Missing visual for " + path);
            int receivers = 0;
            foreach (var mesh in blockout.GetComponentsInChildren<ProBuilderMesh>())
                if (mesh.GetComponent<MeshRenderer>().enabled && mesh.GetComponent<MeshRenderer>().receiveGI == ReceiveGI.Lightmaps) receivers++;
            Require(receivers >= 100, "Missing baked-light receivers in M01 geometry.");
            report.AppendLine($"{receivers} lightmapped geometry receivers; modular art has no physical colliders.");
        }
    }
}
