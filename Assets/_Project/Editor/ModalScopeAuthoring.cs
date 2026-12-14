using System;
using System.Collections.Generic;
using BlackoutProtocol.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BlackoutProtocol.Editor
{
    public static class ModalScopeAuthoring
    {
        private const string Menu = "Assets/_Project/Scenes/01_MainMenu.unity";
        public static void Configure(Scene scene)
        {
            if (scene.path == Menu)
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (label.text.StartsWith("WASD / flechas", StringComparison.Ordinal))
                    {
                        label.rectTransform.anchorMin = new Vector2(0.67f, 0.60f);
                        label.rectTransform.anchorMax = new Vector2(0.94f, 0.83f);
                    }
                    else if (label.text == "OPERACIÓN MUELLE FRÍO")
                    {
                        label.rectTransform.anchorMin = new Vector2(0.10f, 0.55f);
                        label.rectTransform.anchorMax = new Vector2(0.62f, 0.60f);
                    }
                }
            }
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
            {
                string focusName = rect.name switch
                {
                    "MissionBriefingCanvas" => "BeginMission",
                    "PauseMenu" => "ClosePauseMenu",
                    "SettingsOverlay" => "MasterVolume",
                    "ControlsOverlay" => "CloseControls",
                    "CreditsOverlay" => "CloseCredits",
                    "AbandonDialog" => "KeepPlaying",
                    "MissionResults" => "RetryMission",
                    _ => null
                };
                if (focusName == null) continue;
                var groups = new List<CanvasGroup>();
                for (Transform branch = rect; branch.parent != null; branch = branch.parent)
                {
                    foreach (Transform sibling in branch.parent)
                    {
                        if (sibling == branch) continue;
                        var group = sibling.GetComponent<CanvasGroup>();
                        if (group == null) group = sibling.gameObject.AddComponent<CanvasGroup>();
                        groups.Add(group);
                    }
                    if (branch.parent.GetComponent<Canvas>() != null) break;
                }
                if (groups.Count == 0 && rect.name == "MissionBriefingCanvas")
                {
                    Transform canvasRoot = rect.root;
                    foreach (GameObject otherRoot in scene.GetRootGameObjects())
                    {
                        if (otherRoot.transform == canvasRoot) continue;
                        var group = otherRoot.GetComponent<CanvasGroup>();
                        if (group == null) group = otherRoot.AddComponent<CanvasGroup>();
                        groups.Add(group);
                    }
                }
                Selectable first = null;
                foreach (Selectable candidate in rect.GetComponentsInChildren<Selectable>(true))
                    if (candidate.name == focusName) { first = candidate; break; }
                if (first == null) throw new InvalidOperationException("Missing modal focus " + focusName);
                var scope = rect.GetComponent<ModalInputScope>();
                if (scope == null) scope = rect.gameObject.AddComponent<ModalInputScope>();
                var serialized = new SerializedObject(scope);
                serialized.FindProperty("initialSelection").objectReferenceValue = first;
                SerializedProperty background = serialized.FindProperty("background");
                background.arraySize = groups.Count;
                for (int i = 0; i < groups.Count; i++) background.GetArrayElementAtIndex(i).objectReferenceValue = groups[i];
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    
        public static void Validate(Scene scene, int expected)
        {
            int actual = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (ModalInputScope scope in root.GetComponentsInChildren<ModalInputScope>(true))
            {
                actual++;
                var serialized = new SerializedObject(scope);
                if (serialized.FindProperty("initialSelection").objectReferenceValue == null
                    || serialized.FindProperty("background").arraySize == 0)
                    throw new InvalidOperationException("Incomplete modal input scope " + scope.name);
                var background = serialized.FindProperty("background");
                for (int i = 0; i < background.arraySize; i++)
                    if (background.GetArrayElementAtIndex(i).objectReferenceValue == null)
                        throw new InvalidOperationException("Missing modal background gate " + scope.name);
            }
            if (actual != expected) throw new InvalidOperationException($"{scene.name}: expected {expected} modal scopes, found {actual}.");
        }
    }
}
