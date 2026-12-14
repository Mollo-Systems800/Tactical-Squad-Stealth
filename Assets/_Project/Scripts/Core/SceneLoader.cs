using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlackoutProtocol.Core
{
    [DisallowMultipleComponent]
    public sealed class SceneLoader : MonoBehaviour
    {
        public const int MaxScenesPerSet = 8;
        private readonly Scene[] previousScenes = new Scene[32];
        private readonly Scene[] addedScenes = new Scene[MaxScenesPerSet];
        public bool IsLoading { get; private set; }

        public bool TryLoad(SceneSet destination)
        {
            if (IsLoading) return false;
            string error = "No destination configured.";
            if (destination == null || !destination.Validate(out error))
            {
                Debug.LogError(error, this);
                EventBus.Publish(new SceneTransitionEvent(destination, SceneTransitionPhase.Failed, error));
                return false;
            }
            if (SceneManager.sceneCount > previousScenes.Length)
            {
                Debug.LogError("Too many loaded scenes for the transition buffer.", this);
                return false;
            }
            IsLoading = true; // Set before dispatch to reject reentrant requests.
            StartCoroutine(Transition(destination));
            return true;
        }

        public bool TryReload(SceneSet destination, SceneSet resetScene)
        {
            if (IsLoading || destination == null || resetScene == null || destination == resetScene
                || resetScene.LoadMode != LoadSceneMode.Single || !destination.Validate(out _) || !resetScene.Validate(out _))
                return false;
            IsLoading = true;
            StartCoroutine(Transition(resetScene, destination));
            return true;
        }

        private IEnumerator Transition(SceneSet destination, SceneSet reload = null)
        {
            int previousCount = SceneManager.sceneCount;
            for (int i = 0; i < previousCount; i++) previousScenes[i] = SceneManager.GetSceneAt(i);
            int addedCount = 0;
            string error = null;
            EventBus.Publish(new SceneTransitionEvent(destination, SceneTransitionPhase.Started));

            for (int i = 0; i < destination.Count; i++)
            {
                Scene existing = SceneManager.GetSceneByPath(destination[i]);
                if (destination.LoadMode == LoadSceneMode.Additive && existing.isLoaded) continue;
                AsyncOperation operation = null;
                try { operation = SceneManager.LoadSceneAsync(destination[i], destination.LoadMode); }
                catch (Exception exception) { error = exception.Message; }
                if (operation == null) { error ??= "Unity could not start the scene load."; break; }
                yield return operation;
                Scene loaded = SceneManager.GetSceneByPath(destination[i]);
                if (!loaded.isLoaded) { error = "Scene did not finish loading: " + destination[i]; break; }
                addedScenes[addedCount++] = loaded;
            }

            if (error == null)
            {
                SceneManager.SetActiveScene(SceneManager.GetSceneByPath(destination[0]));
                if (destination.LoadMode == LoadSceneMode.Additive)
                {
                    // Keep the previous scene set alive until the entire new set is ready.
                    for (int i = 0; i < previousCount; i++)
                    {
                        Scene previous = previousScenes[i];
                        bool keep = false;
                        for (int j = 0; j < destination.Count; j++) keep |= previous.path == destination[j];
                        if (!keep && previous.IsValid() && previous.isLoaded)
                        {
                            AsyncOperation unload = SceneManager.UnloadSceneAsync(previous);
                            if (unload != null) yield return unload;
                        }
                    }
                }
            }
            else
            {
                // Roll back only scenes added by this additive transition.
                if (destination.LoadMode == LoadSceneMode.Additive)
                {
                    for (int i = addedCount - 1; i >= 0; i--)
                    {
                        AsyncOperation unload = SceneManager.UnloadSceneAsync(addedScenes[i]);
                        if (unload != null) yield return unload;
                    }
                }
                Debug.LogError(error, this);
            }

            Array.Clear(previousScenes, 0, previousCount);
            Array.Clear(addedScenes, 0, addedCount);
            if (error == null && reload != null)
            {
                yield return Transition(reload);
                yield break;
            }
            IsLoading = false;
            EventBus.Publish(new SceneTransitionEvent(destination,
                error == null ? SceneTransitionPhase.Completed : SceneTransitionPhase.Failed, error));
        }
    }
}
