using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class CampaignPreview
{
    public static void ShowGame() => EditorApplication.ExecuteMenuItem("Window/General/Game");
    public static void Prepare()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Stop Play Mode.");
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Bootstrap.unity",OpenSceneMode.Single);
    }
    public static void NextPreview()
    {
        foreach(Button button in Object.FindObjectsByType<Button>()) if(button.name=="NextLevel") { button.onClick.Invoke(); return; }
        throw new System.InvalidOperationException("Menu is not ready.");
    }
    public static void Port()
    {
        PlaytestContext.Clear();
        if(!GameManager.Instance.Scenes.TryLoad(CampaignSession.Catalog.Mission(1))) throw new System.InvalidOperationException("Preview load rejected.");
    }
    public static void Pause()
    {
        Object.FindAnyObjectByType<SquadManager>().Pause.SetPaused(true);
    }
}
