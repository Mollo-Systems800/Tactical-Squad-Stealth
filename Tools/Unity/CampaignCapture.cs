using System.IO;
using BlackoutProtocol.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CampaignCapture
{
    public static void ArchiveInitialCaptures()
    {
        Directory.CreateDirectory("Assets/_Project/Editor/CampaignQA/Initial"); AssetDatabase.Refresh();
        foreach(string name in new[]{"Menu1080.png","MenuLocked1080.png","PortGameplay1080.png"})
        {
            string source="Assets/Logs/Campaign/"+name;
            if(!File.Exists(source)) continue;
            string error=AssetDatabase.MoveAsset(source,"Assets/_Project/Editor/CampaignQA/Initial/"+name);
            if(!string.IsNullOrEmpty(error)) throw new System.IO.IOException(error);
        }
    }
    public static void Layouts()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Stop Play Mode.");
        Directory.CreateDirectory("Logs/Campaign/Layouts");
        var setup=EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/_Project/Resources/CampaignCatalog.asset");
            for(int i=0;i<catalog.Count;i++)
            {
                SceneSet set=catalog.Mission(i);
                Scene systems=EditorSceneManager.OpenScene(set[0],OpenSceneMode.Single);
                EditorSceneManager.OpenScene(set[1],OpenSceneMode.Additive);
                EditorSceneManager.OpenScene(set[2],OpenSceneMode.Additive);
                Scene gameplay=EditorSceneManager.OpenScene(set[3],OpenSceneMode.Additive);
                SceneManager.SetActiveScene(systems);
                RenderSettings.fog=false; // Orthographic layout proof, not a gameplay lighting capture.
                foreach(var root in gameplay.GetRootGameObjects()) root.SetActive(true);
                var cameraObject=new GameObject("Layout QA camera");
                Camera camera=cameraObject.AddComponent<Camera>(); camera.orthographic=true;
                camera.orthographicSize=i==0?40f:(70f+(i+1)*4f)*0.55f;
                camera.transform.SetPositionAndRotation(new Vector3(0f,180f,0f),Quaternion.Euler(90f,0f,0f));
                camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(0.025f,0.045f,0.065f);
                camera.farClipPlane=400f; camera.allowHDR=false; camera.useOcclusionCulling=false;
                var target=new RenderTexture(960,640,24,RenderTextureFormat.ARGB32);
                camera.targetTexture=target; camera.Render();
                RenderTexture prior=RenderTexture.active; RenderTexture.active=target;
                var texture=new Texture2D(960,640,TextureFormat.RGB24,false);
                texture.ReadPixels(new Rect(0f,0f,960f,640f),0,0); texture.Apply();
                File.WriteAllBytes("Logs/Campaign/Layouts/L"+(i+1).ToString("00")+".png",texture.EncodeToPNG());
                RenderTexture.active=prior; camera.targetTexture=null;
                Object.DestroyImmediate(texture); Object.DestroyImmediate(target); Object.DestroyImmediate(cameraObject);
            }
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }
}
