using System;
using System.Collections.Generic;
using BlackoutProtocol.Squad;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;
using Operator = BlackoutProtocol.Squad.Operator;

namespace BlackoutProtocol.Editor
{
    public static class Day2RigFactory
    {
        public const string Art = "Assets/_Project/Art/Operators/";
        public const string Animation = "Assets/_Project/Art/Operators/Animations/";
        private const string Prefabs = "Assets/_Project/Prefabs/Squad/";

        public static Operator[] CreatePrefabs(OperatorProfile[] profiles)
        {
            AnimatorController controller = CreateController();
            Material cloth = Material("Cloth", new Color(0.13f,0.19f,0.22f));
            Material armor = Material("Armor", new Color(0.24f,0.29f,0.32f));
            Material outline = Material("SelectionOutline", new Color(0.2f,1f,0.8f), "Blackout/SelectionOutline");
            Material line = Material("SquadLine", Color.white, "Blackout/SquadLine");
            var root = new GameObject("Operator");
            root.layer = 9;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.agentTypeID = Day1Builder.FindAgent("Operator");
            agent.radius=0.35f; agent.height=1.8f; agent.baseOffset=0f;
            agent.speed=2.2f; agent.acceleration=8f; agent.angularSpeed=540f;
            agent.stoppingDistance=0.15f; agent.autoBraking=true;
            agent.obstacleAvoidanceType=ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            var collider = root.AddComponent<CapsuleCollider>();
            collider.radius=0.35f; collider.height=1.8f; collider.center=new Vector3(0f,0.9f,0f);
            var op = root.AddComponent<Operator>();
            Day6Builder.ConfigureOperator(root);
            Day8Builder.ConfigureOperator(root);
            var selection = root.AddComponent<SelectionVisual>();

            Transform visual = Bone(root.transform, "Visual", Vector3.zero);
            Transform rig = Bone(visual, "Rig", Vector3.zero);
            Transform hips = Bone(rig, "Hips", new Vector3(0f,1f,0f));
            Transform spine = Bone(hips, "Spine", new Vector3(0f,0.18f,0f));
            Transform chest = Bone(spine, "Chest", new Vector3(0f,0.18f,0f));
            Transform neck = Bone(chest, "Neck", new Vector3(0f,0.16f,0f));
            Transform head = Bone(neck, "Head", new Vector3(0f,0.17f,0f));
            var outlines = new List<Renderer>(20);
            Piece(hips, "Pelvis", new Vector3(0f,-0.02f,0f), new Vector3(0.39f,0.23f,0.28f), cloth, outline, outlines);
            Piece(chest, "Torso", new Vector3(0f,-0.1f,0f), new Vector3(0.48f,0.44f,0.28f), armor, outline, outlines);
            Piece(head, "Helmet", Vector3.zero, new Vector3(0.3f,0.28f,0.32f), armor, outline, outlines);
            Piece(chest, "Backpack", new Vector3(0f,-0.12f,-0.2f), new Vector3(0.32f,0.35f,0.15f), cloth, outline, outlines);
            for (int side=0; side<2; side++)
            {
                string prefix=side==0 ? "Left" : "Right";
                float sign=side==0 ? -1f : 1f;
                Transform upperArm=Bone(chest,prefix+"UpperArm",new Vector3(sign*0.32f,0.02f,0f));
                Transform lowerArm=Bone(upperArm,prefix+"LowerArm",new Vector3(0f,-0.28f,0f));
                Transform hand=Bone(lowerArm,prefix+"Hand",new Vector3(0f,-0.25f,0f));
                Piece(upperArm,"UpperArm",new Vector3(0f,-0.14f,0f),new Vector3(0.17f,0.28f,0.2f),cloth,outline,outlines);
                Piece(lowerArm,"LowerArm",new Vector3(0f,-0.125f,0f),new Vector3(0.14f,0.25f,0.16f),cloth,outline,outlines);
                Piece(hand,"Hand",new Vector3(0f,-0.04f,0f),new Vector3(0.14f,0.12f,0.16f),armor,outline,outlines);
                Transform upperLeg=Bone(hips,prefix+"UpperLeg",new Vector3(sign*0.14f,-0.02f,0f));
                Transform lowerLeg=Bone(upperLeg,prefix+"LowerLeg",new Vector3(0f,-0.42f,0f));
                Transform foot=Bone(lowerLeg,prefix+"Foot",new Vector3(0f,-0.42f,0f));
                Piece(upperLeg,"UpperLeg",new Vector3(0f,-0.21f,0f),new Vector3(0.19f,0.4f,0.21f),cloth,outline,outlines);
                Piece(lowerLeg,"LowerLeg",new Vector3(0f,-0.21f,0f),new Vector3(0.16f,0.4f,0.18f),cloth,outline,outlines);
                Piece(foot,"Boot",new Vector3(0f,-0.06f,0.06f),new Vector3(0.18f,0.16f,0.31f),armor,outline,outlines);
            }
            var animator=visual.gameObject.AddComponent<Animator>();
            Avatar avatar=AvatarBuilder.BuildGenericAvatar(visual.gameObject, "");
            avatar.name="DevelopmentRigAvatar";
            animator.avatar=Save(avatar,Art+"DevelopmentRigAvatar.asset");
            animator.runtimeAnimatorController=controller;
            animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var samplePoints=new[] { Bone(head,"Sample_Head",new Vector3(0f,0.01f,0f)),
                Bone(chest,"Sample_Torso",new Vector3(0f,-0.16f,0f)), Bone(root.transform,"Sample_Feet",new Vector3(0f,0.3f,0f)) };
            LineRenderer selectionRing=Ring(root.transform,"SelectionRing",0.46f,line,profiles[0].SelectionColor);
            selectionRing.transform.localPosition=Vector3.up*0.04f;
            SetObjects(selection,"outlineRenderers",outlines.ToArray());
            SetObject(selection,"ring",selectionRing);
            Transform marker=Bone(root.transform,"DestinationMarker",Vector3.zero);
            var feedback=marker.gameObject.AddComponent<DestinationFeedback>();
            LineRenderer destinationRing=Ring(marker,"DestinationRing",0.3f,line,profiles[0].SelectionColor);
            LineRenderer route=Bone(marker,"Route",Vector3.zero).gameObject.AddComponent<LineRenderer>();
            route.useWorldSpace=true; route.positionCount=0; route.widthMultiplier=0.035f;
            route.sharedMaterial=line; route.startColor=route.endColor=profiles[0].SelectionColor;
            route.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            SetObject(feedback,"ring",destinationRing); SetObject(feedback,"route",route);
            Day3Builder.ConfigureHoldArc(feedback);
            SetObject(op,"profile",profiles[0]); SetObject(op,"animator",animator);
            SetObject(op,"selectionVisual",selection); SetObject(op,"destinationFeedback",feedback);
            SetObjects(op,"samplePoints",samplePoints);
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/ThirdParty/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            var nameplate=Bone(root.transform,"Nameplate",new Vector3(0f,2.15f,0f)).gameObject.AddComponent<TextMeshPro>();
            nameplate.gameObject.AddComponent<CameraBillboard>();
            nameplate.font=font; nameplate.fontSize=3.5f; nameplate.alignment=TextAlignmentOptions.Center;
            nameplate.rectTransform.sizeDelta=new Vector2(2.5f,0.55f); nameplate.text="ALPHA";
            GameObject master=PrefabUtility.SaveAsPrefabAsset(root,Prefabs+"Operator.prefab");
            Object.DestroyImmediate(root);

            var result=new Operator[3];
            for (int i=0;i<result.Length;i++)
            {
                GameObject variant=(GameObject)PrefabUtility.InstantiatePrefab(master);
                variant.name=profiles[i].DisplayName;
                SetObject(variant.GetComponent<Operator>(),"profile",profiles[i]);
                variant.GetComponent<NavMeshAgent>().speed=profiles[i].WalkingSpeed;
                variant.GetComponent<NavMeshAgent>().avoidancePriority=70+i*8;
                foreach (LineRenderer renderer in variant.GetComponentsInChildren<LineRenderer>(true))
                    renderer.startColor=renderer.endColor=profiles[i].SelectionColor;
                TMP_Text label=variant.GetComponentInChildren<TMP_Text>(); label.text=profiles[i].DisplayName.ToUpperInvariant(); label.color=profiles[i].SelectionColor;
                var badge=variant.transform.Find("Visual/Rig/Hips/Spine/Chest/Torso").GetComponent<MeshRenderer>();
                badge.sharedMaterial=Material(profiles[i].DisplayName+"Armor",Color.Lerp(armor.color,profiles[i].SelectionColor,0.35f));
                result[i]=PrefabUtility.SaveAsPrefabAsset(variant,Prefabs+"Operator_"+profiles[i].DisplayName+".prefab").GetComponent<Operator>();
                Object.DestroyImmediate(variant);
            }
            return result;
        }

        private static AnimatorController CreateController()
        {
            AnimationClip idle=Clip("Idle",2f,0f,false,false);
            AnimationClip walk=Clip("Walk",1f,30f,false,false);
            AnimationClip run=Clip("Run",0.65f,48f,false,true);
            AnimationClip crouchIdle=Clip("CrouchIdle",2f,0f,true,false);
            AnimationClip crouchWalk=Clip("CrouchWalk",1.2f,18f,true,false);
            string path=Animation+"OperatorLocomotion.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller!=null) return controller;
            controller=AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed",AnimatorControllerParameterType.Float);
            controller.AddParameter("Stance",AnimatorControllerParameterType.Float);
            var standing=new BlendTree { name="Standing",blendType=BlendTreeType.Simple1D,blendParameter="Speed",useAutomaticThresholds=false };
            standing.AddChild(idle,0f); standing.AddChild(walk,2.2f); standing.AddChild(run,4.8f);
            var crouching=new BlendTree { name="Crouching",blendType=BlendTreeType.Simple1D,blendParameter="Speed",useAutomaticThresholds=false };
            crouching.AddChild(crouchIdle,0f); crouching.AddChild(crouchWalk,1.4f);
            var stance=new BlendTree { name="Locomotion",blendType=BlendTreeType.Simple1D,blendParameter="Stance",useAutomaticThresholds=false };
            stance.AddChild(standing,0f); stance.AddChild(crouching,1f);
            AssetDatabase.AddObjectToAsset(standing,controller); AssetDatabase.AddObjectToAsset(crouching,controller); AssetDatabase.AddObjectToAsset(stance,controller);
            AnimatorState state=controller.layers[0].stateMachine.AddState("Locomotion");
            state.motion=stance; controller.layers[0].stateMachine.defaultState=state;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip Clip(string name,float duration,float stride,bool crouch,bool running)
        {
            var clip=new AnimationClip { name=name,frameRate=30f,wrapMode=WrapMode.Loop };
            string hips="Rig/Hips";
            Curve(clip,hips,"m_LocalPosition.y",duration,t=>(crouch?0.67f:1f)+Mathf.Abs(Mathf.Sin(t*Mathf.PI*2f))*(running?0.055f:stride>0?0.025f:0.008f));
            Curve(clip,hips+"/Spine/Chest","localEulerAnglesRaw.x",duration,t=>(crouch?20f:running?10f:0f)+Mathf.Sin(t*Mathf.PI*2f)*2f);
            for (int side=0;side<2;side++)
            {
                string prefix=side==0?"Left":"Right";
                float sign=side==0?1f:-1f;
                string upper=hips+"/"+prefix+"UpperLeg";
                Curve(clip,upper,"localEulerAnglesRaw.x",duration,t=>(crouch?-35f:0f)+Mathf.Sin(t*Mathf.PI*2f)*stride*sign);
                Curve(clip,upper+"/"+prefix+"LowerLeg","localEulerAnglesRaw.x",duration,t=>(crouch?65f:3f)+Mathf.Max(0f,-Mathf.Sin(t*Mathf.PI*2f)*sign)*stride);
                Curve(clip,upper+"/"+prefix+"LowerLeg/"+prefix+"Foot","localEulerAnglesRaw.x",duration,t=>crouch?-30f:0f);
                Curve(clip,hips+"/Spine/Chest/"+prefix+"UpperArm","localEulerAnglesRaw.x",duration,t=>(crouch?-18f:0f)-Mathf.Sin(t*Mathf.PI*2f)*stride*0.65f*sign);
                Curve(clip,hips+"/Spine/Chest/"+prefix+"UpperArm/"+prefix+"LowerArm","localEulerAnglesRaw.x",duration,t=>running?-45f:-12f);
            }
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=true; settings.loopBlend=true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            return Save(clip,Animation+name+".anim");
        }

        private static void Curve(AnimationClip clip,string path,string property,float duration,Func<float,float> sample)
        {
            const int segments=32;
            var keys=new Keyframe[segments+1];
            for (int i=0;i<=segments;i++) keys[i]=new Keyframe(duration*i/segments,sample((float)i/segments));
            var curve=new AnimationCurve(keys);
            for (int i=0;i<=segments;i++)
            { AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.Auto); AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.Auto); }
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),property),curve);
        }

        private static Transform Bone(Transform parent,string name,Vector3 local)
        {
            var go=new GameObject(name); go.transform.SetParent(parent,false); go.transform.localPosition=local; return go.transform;
        }

        private static void Piece(Transform parent,string name,Vector3 position,Vector3 size,Material material,Material outline,List<Renderer> outlines)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.SetParent(parent,false);
            go.transform.localPosition=position; go.transform.localScale=size;
            go.GetComponent<MeshRenderer>().sharedMaterial=material;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var shell=new GameObject("Outline",typeof(MeshFilter),typeof(MeshRenderer)); shell.transform.SetParent(go.transform,false);
            shell.GetComponent<MeshFilter>().sharedMesh=go.GetComponent<MeshFilter>().sharedMesh;
            var renderer=shell.GetComponent<MeshRenderer>(); renderer.sharedMaterial=outline;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; renderer.enabled=false; outlines.Add(renderer);
        }

        private static LineRenderer Ring(Transform parent,string name,float radius,Material material,Color color)
        {
            var line=Bone(parent,name,Vector3.zero).gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial=material; line.useWorldSpace=false; line.loop=true; line.positionCount=48;
            line.widthMultiplier=0.035f; line.startColor=line.endColor=color;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i=0;i<48;i++) { float angle=i*Mathf.PI*2f/48; line.SetPosition(i,new Vector3(Mathf.Cos(angle)*radius,0f,Mathf.Sin(angle)*radius)); }
            line.enabled=false; return line;
        }

        private static Material Material(string name,Color color,string shader="Universal Render Pipeline/Lit")
        {
            string path=Art+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material==null) { material=new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(material,path); }
            material.color=color;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness",0.15f);
            EditorUtility.SetDirty(material); return material;
        }

        private static T Save<T>(T created,string path) where T:Object
        {
            T existing=AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing==null) { AssetDatabase.CreateAsset(created,path); return created; }
            EditorUtility.CopySerialized(created,existing); Object.DestroyImmediate(created); EditorUtility.SetDirty(existing); return existing;
        }

        public static void SetObject(Object target,string field,Object value)
        {
            var serialized=new SerializedObject(target); serialized.FindProperty(field).objectReferenceValue=value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetObjects(Object target,string field,Object[] values)
        {
            var serialized=new SerializedObject(target); var array=serialized.FindProperty(field); array.arraySize=values.Length;
            for (int i=0;i<values.Length;i++) array.GetArrayElementAtIndex(i).objectReferenceValue=values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
