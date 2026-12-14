using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using BlackoutProtocol.Core;

public static class CampaignDebug
{
    public static void Inspect()
    {
        var setup=EditorSceneManager.GetSceneManagerSetup(); var report=new StringBuilder();
        try
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Campaign/L02_Geometry.unity",OpenSceneMode.Single);
            Physics.SyncTransforms();
            foreach(var surface in Object.FindObjectsByType<NavMeshSurface>())
                report.AppendLine("surface "+surface.agentTypeID+" data="+surface.navMeshData.name+" bounds="+surface.navMeshData.sourceBounds);
            int id=NavMesh.GetSettingsByIndex(0).agentTypeID;
            for(int i=0;i<NavMesh.GetSettingsCount();i++)
            {
                int test=NavMesh.GetSettingsByIndex(i).agentTypeID;
                report.AppendLine("agent "+test+" "+NavMesh.GetSettingsNameFromID(test));
                if(NavMesh.GetSettingsNameFromID(test)=="Operator") id=test;
            }
            var filter=new NavMeshQueryFilter { agentTypeID=id,areaMask=NavMesh.AllAreas }; var path=new NavMeshPath();
            Vector3 spawn=new Vector3(-42.25f,0.02f,-30.42f);
            for(float z=-19;z<=-9;z+=0.5f)
            {
                Vector3 p=new Vector3(-32f,0f,z);
                bool sampled=NavMesh.SamplePosition(p,out var hit,0.45f,filter);
                bool calculated=NavMesh.CalculatePath(spawn,hit.position,filter,path);
                bool collider=Physics.CheckCapsule(p+Vector3.up*0.5f,p+Vector3.up*1.5f,0.35f,1<<8,QueryTriggerInteraction.Ignore);
                report.AppendLine(p+" sample="+sampled+" hit="+hit.position+" status="+calculated+"/"+path.status+" collider="+collider);
            }
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        File.WriteAllText("Logs/Campaign/Debug.txt",report.ToString()); Debug.Log(report);
    }
}
