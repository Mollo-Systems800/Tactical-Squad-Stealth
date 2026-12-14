using System;
using System.Collections.Generic;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static BlackoutProtocol.Editor.Day13Builder;

namespace BlackoutProtocol.Editor
{
    // Authored editor layouts. No procedural generation runs in the Player.
    internal sealed class CampaignLayout
    {
        internal readonly int Level;
        internal readonly float Width, Depth;
        internal readonly List<Vector3> Cover = new List<Vector3>();
        internal readonly List<Vector3> Doors = new List<Vector3>();
        internal Vector3 Spawn, Manifest, Beacon, Extraction, Terminal, Alarm, Card;
        internal readonly int GuardCount, CameraCount, HeavyCount;
        private readonly Transform root;
        private readonly Material floor, wall, accent;

        internal CampaignLayout(int level, Transform parent)
        {
            Level = level; root = parent;
            Width = 88f + level * 6f; Depth = 70f + level * 4f;
            GuardCount = level <= 3 ? 10 : level <= 6 ? 11 : 12;
            CameraCount = level <= 4 ? 4 : level <= 7 ? 5 : 6;
            HeavyCount = level < 6 ? 1 : level < 9 ? 2 : 3;
            Color tint = Colors[level - 2];
            floor = MaterialAsset("Floor", Color.Lerp(tint, new Color(0.20f, 0.23f, 0.25f), 0.80f));
            wall = MaterialAsset("Structure", Color.Lerp(tint, Color.gray, 0.48f));
            accent = MaterialAsset("Markings", tint);
            Spawn = At(-0.41f, -0.39f); Manifest = At(-0.34f, 0.33f);
            Beacon = At(0.34f, 0.33f); Extraction = At(0.40f, -0.37f);
            Terminal = At(-0.32f, -0.16f); Alarm = At(0.31f, 0.13f); Card = At(0.02f, -0.35f);
        }

        private static readonly Color[] Colors =
        {
            new Color(0.16f,0.48f,0.68f), new Color(0.69f,0.43f,0.16f), new Color(0.43f,0.52f,0.37f),
            new Color(0.48f,0.53f,0.59f), new Color(0.26f,0.64f,0.58f), new Color(0.47f,0.42f,0.30f),
            new Color(0.48f,0.69f,0.78f), new Color(0.72f,0.48f,0.23f), new Color(0.64f,0.25f,0.24f)
        };

        internal Vector3 At(float x, float z) => new Vector3(x * Width, 0f, z * Depth);

        internal void Generate()
        {
            GameObject ground=Box("Ground", new Vector3(0f,-0.25f,0f), new Vector3(Width,0.5f,Depth), floor, false);
            if(Level==4 || Level==9)
            {
                var surface=ground.AddComponent<NoiseSurface>(); var data=new SerializedObject(surface);
                data.FindProperty("surface").intValue=(int)FootstepSurface.MetalOrGravel; data.ApplyModifiedPropertiesWithoutUndo();
            }
            Box("PerimeterWest", new Vector3(-Width/2,1.5f,0f), new Vector3(0.6f,3f,Depth), wall);
            Box("PerimeterEast", new Vector3(Width/2,1.5f,0f), new Vector3(0.6f,3f,Depth), wall);
            Box("PerimeterNorth", new Vector3(0f,1.5f,Depth/2), new Vector3(Width,3f,0.6f), wall);
            Box("PerimeterSouth", new Vector3(0f,1.5f,-Depth/2), new Vector3(Width,3f,0.6f), wall);
            switch (Level)
            {
                case 2: Port(); break;
                case 3: Warehouse(); break;
                case 4: RailTerminal(); break;
                case 5: Prison(); break;
                case 6: Communications(); break;
                case 7: Bunker(); break;
                case 8: Laboratory(); break;
                case 9: Refinery(); break;
                case 10: Fortress(); break;
                default: throw new ArgumentOutOfRangeException(nameof(Level));
            }
            // Cover islands add concealment between sectors without sealing traversal lanes.
            for (int i = 0; i < Level + 4; i++)
            {
                float x = (i % 2 == 0 ? -0.43f : 0.43f);
                float z = -0.26f + (i / 2) * 0.085f;
                Vector3 center = At(x,z);
                Box("LowCover_" + i, center + Vector3.up * 0.48f, new Vector3(3.2f,0.96f,1.4f), accent);
                Cover.Add(center + Vector3.back * 1.3f);
            }
            // Distinct non-colliding floor markings show insertion and extraction at tactical scale.
            Box("InsertionPad", Spawn + Vector3.up * 0.015f, new Vector3(7f,0.025f,6f), accent, false, false);
            Box("ExtractionPad", Extraction + Vector3.up * 0.015f, new Vector3(9f,0.025f,9f), accent, false, false);
            Day11Builder.WorldText(root, "SectorTitle", CampaignBuilder.Titles[Level-1], At(0f,-0.46f) + Vector3.up * 0.1f, 6f);
        }

        private void Port()
        {
            for (int row=0; row<3; row++) for (int col=0; col<3; col++)
            {
                Vector3 center = At(-0.27f + col*0.27f, -0.19f + row*0.22f);
                Box("Container_"+row+"_"+col, center+Vector3.up*1.4f, new Vector3(15f,2.8f,4.8f), col%2==0?wall:accent);
                for (int rib=0; rib<6; rib++)
                    Box("ContainerRib", center+new Vector3(-6f+rib*2.4f,1.5f,-2.44f), new Vector3(0.12f,2.8f,0.08f), wall, false, false);
            }
            for(int i=0;i<2;i++)
            {
                Vector3 crane=At(i==0?-0.43f:0.43f,0.34f);
                Box("CraneMast",crane+Vector3.up*4f,new Vector3(1.4f,8f,1.4f),accent);
                Box("CraneBoom",crane+new Vector3(i==0?5f:-5f,7.5f,0f),new Vector3(12f,0.7f,0.7f),accent,false,false);
            }
            DoorWall(-0.31f, -0.08f, 0.13f, 0f);
        }

        private void Warehouse()
        {
            for(int col=0;col<5;col++) for(int row=0;row<2;row++)
            {
                Vector3 p=At(-0.30f+col*0.15f,-0.14f+row*0.32f);
                Box("StorageRack",p+Vector3.up*1.35f,new Vector3(3.6f,2.7f,17f),wall);
                for(int shelf=0;shelf<3;shelf++)
                    Box("ShelfTrim",p+new Vector3(0f,0.4f+shelf*0.9f,0f),new Vector3(3.8f,0.16f,17.1f),accent,false,false);
            }
            DoorWall(0.31f,-0.18f,0.25f,0.03f);
        }

        private void RailTerminal()
        {
            for(int row=0;row<3;row++)
            {
                float z=-0.20f+row*0.22f;
                for(int side=-1;side<=1;side+=2)
                    Box("Rail",At(0f,z)+new Vector3(0f,0.03f,side*1.4f),new Vector3(Width*0.80f,0.06f,0.12f),accent,false,false);
                float x=row%2==0?-0.20f:0.20f;
                Box("RailCar",At(x,z)+Vector3.up*1.4f,new Vector3(Width*0.47f,2.8f,3.6f),wall);
            }
            DoorWall(0.35f,-0.21f,0.19f,0f);
        }

        private void Prison()
        {
            // Two cell wings flank a clear central surveillance spine; cross-links remain at either end.
            for(int side=-1;side<=1;side+=2) for(int row=0;row<4;row++)
            {
                float z=-0.24f+row*0.15f;
                Vector3 p=At(side*0.27f,z);
                Box("CellPartition",p+Vector3.up*1.5f,new Vector3(Width*0.24f,3f,0.6f),wall);
                Box("CellBack",p+new Vector3(side*Width*0.12f,1.5f,Depth*0.06f),new Vector3(0.6f,3f,Depth*0.12f),wall);
                for(int bar=0;bar<5;bar++)
                    Box("CellBars",p+new Vector3(-side*Width*0.12f,1.4f,2f+bar*0.55f),new Vector3(0.14f,2.8f,0.14f),accent);
            }
            DoorWall(0.34f,-0.12f,0.12f,0f);
            Terminal=At(0f,-0.16f); Card=At(-0.31f,-0.36f);
        }

        private void Communications()
        {
            for(int row=0;row<2;row++) for(int col=0;col<3;col++)
            {
                Vector3 p=At(-0.29f+col*0.29f,-0.16f+row*0.34f);
                Box("RelayHut",p+Vector3.up*1.6f,new Vector3(12f,3.2f,9f),wall);
                Box("Antenna",p+Vector3.up*6f,new Vector3(0.25f,6f,0.25f),accent,false,false);
                Box("AntennaCross",p+Vector3.up*8f,new Vector3(5f,0.2f,0.2f),accent,false,false);
            }
            Barrier(-0.01f,-0.5f,-0.05f); Barrier(-0.01f,0.11f,0.5f);
            DoorWall(0.36f,-0.18f,0.18f,0f);
        }

        private void Bunker()
        {
            // Alternating blast walls force a long traversal; the central locked door is a shortcut.
            for(int row=0;row<4;row++)
            {
                float z=-0.22f+row*0.15f;
                Barrier(z,row%2==0?-0.49f:-0.29f,row%2==0?0.29f:0.49f);
            }
            DoorWall(-0.365f,-0.23f,0.23f,0f);
            Terminal=At(-0.39f,-0.31f); Alarm=At(0.36f,0.27f);
        }

        private void Laboratory()
        {
            for(int row=0;row<2;row++) for(int side=-1;side<=1;side+=2)
            {
                Vector3 c=At(side*0.26f,-0.11f+row*0.34f);
                Box("ChamberRear",c+new Vector3(0f,1.5f,8f),new Vector3(Width*0.27f,3f,0.5f),wall);
                Box("ChamberSide",c+new Vector3(side*Width*0.135f,1.5f,0f),new Vector3(0.5f,3f,16f),wall);
                Box("ResearchIsland",c+Vector3.up*0.58f,new Vector3(9f,1.16f,3.2f),accent);
                Cover.Add(c+Vector3.back*2.4f);
                for(int tube=0;tube<3;tube++)
                    Cylinder("Specimen",c+new Vector3(-3f+tube*3f,1.4f,0f),new Vector3(1.2f,1.4f,1.2f),wall);
            }
            DoorWall(-0.33f,-0.14f,0.14f,0f);
            Barrier(0.10f,-0.49f,-0.10f); Barrier(0.10f,0.10f,0.49f);
            Terminal=At(0f,-0.21f); Alarm=At(0f,0.27f);
        }

        private void Refinery()
        {
            for(int row=0;row<3;row++) for(int col=0;col<4;col++)
            {
                Vector3 p=At(-0.31f+col*0.205f,-0.19f+row*0.21f);
                Cylinder("ChemicalTank",p+Vector3.up*2f,new Vector3(8f,2f,8f),wall);
                Cylinder("TankCap",p+Vector3.up*4.1f,new Vector3(8.3f,0.12f,8.3f),accent,false);
                Box("OverheadPipe",p+new Vector3(6.5f,4.6f,0f),new Vector3(13f,0.4f,0.4f),accent,false,false);
            }
            Barrier(-0.03f,-0.49f,-0.13f); Barrier(0.17f,0.13f,0.49f);
            DoorWall(0.36f,-0.24f,0.24f,0f);
        }

        private void Fortress()
        {
            // Three asymmetric defensive belts, each with two routes and an optional locked shortcut.
            for(int belt=0;belt<3;belt++)
            {
                float z=-0.22f+belt*0.22f;
                float gap=belt%2==0?-0.24f:0.24f;
                DoorWall(z,-0.49f,0.49f,gap);
                // Break a second passage at the opposite side rather than sealing the map.
                // DoorWall already leaves its outer end lanes open at the perimeter.
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 p=At(side*0.34f,z+0.07f);
                    Box("Bastion",p+Vector3.up*1.6f,new Vector3(8f,3.2f,6f),wall);
                }
            }
            Box("CommandCore",At(0f,0.34f)+Vector3.up*1.7f,new Vector3(Width*0.26f,3.4f,Depth*0.12f),accent);
            Terminal=At(-0.34f,-0.31f); Alarm=At(0.28f,0.30f);
        }

        private void Barrier(float z, float x0, float x1)
        {
            float center=(x0+x1)*0.5f;
            Box("SecurityWall",At(center,z)+Vector3.up*1.5f,new Vector3((x1-x0)*Width,3f,0.7f),wall);
        }

        private void DoorWall(float z, float x0, float x1, float gate)
        {
            // Keep 5 m bypass lanes at both ends. A locked door never makes a primary unreachable.
            float left=Mathf.Max(x0,-0.5f+5f/Width), right=Mathf.Min(x1,0.5f-5f/Width);
            float half=1.65f/Width;
            if(gate-half>left) Barrier(z,left,gate-half);
            if(gate+half<right) Barrier(z,gate+half,right);
            Doors.Add(At(gate,z));
        }

        private GameObject Box(string name, Vector3 position, Vector3 size, Material material, bool acoustic=true, bool collider=true)
        {
            GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=name; go.layer=8; go.transform.SetParent(root,false);
            go.transform.localPosition=position; go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=material;
            if(!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            else if(acoustic) go.AddComponent<AcousticObstacle>();
            GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic);
            return go;
        }

        private void Cylinder(string name,Vector3 position,Vector3 size,Material material,bool collider=true)
        {
            GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name=name; go.layer=8; go.transform.SetParent(root,false);
            go.transform.localPosition=position; go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=material;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            if(collider)
            {
                // Unity's primitive cylinder uses a capsule: non-uniform tank scale would make
                // its visual silhouette disagree with foot/torso visibility and click occlusion.
                go.AddComponent<MeshCollider>().sharedMesh=go.GetComponent<MeshFilter>().sharedMesh;
                go.AddComponent<AcousticObstacle>();
            }
            GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic);
        }

        private Material MaterialAsset(string suffix,Color color)
        {
            string path=Root+"Art/Campaign/L"+Level.ToString("00")+"_"+suffix+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null)
            {
                material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material,path);
            }
            material.SetColor("_BaseColor",color); material.SetFloat("_Smoothness",0.16f);
            EditorUtility.SetDirty(material); return material;
        }

        internal void Bake()
        {
            Physics.SyncTransforms();
            foreach(string type in new[]{"Operator","Guard"})
            {
                var surface=root.gameObject.AddComponent<NavMeshSurface>();
                surface.agentTypeID=Day12Builder.AgentId(type); surface.collectObjects=CollectObjects.Children;
                surface.useGeometry=UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
                surface.layerMask=1<<8; surface.overrideVoxelSize=true; surface.voxelSize=0.08f;
                surface.BuildNavMesh();
                Day1Builder.PersistNavMesh(surface,"Campaign_L"+Level.ToString("00")+"_"+type);
            }
        }
    }
}
