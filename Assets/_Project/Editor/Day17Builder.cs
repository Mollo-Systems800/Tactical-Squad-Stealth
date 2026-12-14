using System;
using System.IO;
using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BlackoutProtocol.Editor.Day13Builder;

namespace BlackoutProtocol.Editor
{
    public static class Day17Builder
    {
        private const string MenuPath = Root + "Scenes/01_MainMenu.unity";
        private const string SystemsPath = Root + "Scenes/10_M01_Systems.unity";
        private const string GameplayPath = Root + "Scenes/13_M01_Gameplay.unity";
        public const string NormalPath = Root + "Data/Difficulty/Normal.asset", HardPath = Root + "Data/Difficulty/Hard.asset";

        [MenuItem("Tools/Blackout Protocol/Day 17/Prepare Playtest")]
        public static void Generate()
        {
            Open((menu, systems) =>
            {
                DifficultyProfile normal = CreateProfile(NormalPath, false), hard = CreateProfile(HardPath, true);
                if (normal == null || hard == null) throw new InvalidOperationException("Could not load difficulty profiles.");
                ConfigureMenu(menu);
                ConfigureMission(systems, normal, hard);
                ModalScopeAuthoring.Configure(menu);
                ModalScopeAuthoring.Configure(systems);
                if (!EditorSceneManager.SaveScene(menu) || !EditorSceneManager.SaveScene(systems)) throw new IOException("D17 scenes could not be saved.");
                AssetDatabase.SaveAssets();
            });
            RefreshGameplayLabels();
            Validate();
        }

        [MenuItem("Tools/Blackout Protocol/Day 17/Validate Playtest")]
        public static void Validate()
        {
            foreach (string path in new[] { NormalPath, HardPath })
            {
                var profile = AssetDatabase.LoadAssetAtPath<DifficultyProfile>(path);
                if (profile == null || !profile.IsValid) throw new InvalidOperationException("Invalid D17 profile " + path);
            }
            Open((menu, systems) =>
            {
                RequireCount<PlaytestMenu>(menu, 1);
                RequireCount<PlaytestRecorder>(systems, 1);
                RequireCount<MissionTutorial>(systems, 1);
                RequireCount<PlaytestFeedback>(systems, 1);
                ModalScopeAuthoring.Validate(menu, 3);
                ModalScopeAuthoring.Validate(systems, 7);
                foreach (Scene scene in new[] { menu, systems })
                    foreach (GameObject root in scene.GetRootGameObjects())
                        foreach (Component component in root.GetComponentsInChildren<Component>(true))
                        {
                            if (component == null) throw new InvalidOperationException("Missing D17 scene script.");
                            if (!(component is PlaytestMenu || component is MissionTutorial || component is PlaytestFeedback || component is PlaytestRecorder)) continue;
                            var serialized = new SerializedObject(component);
                            SerializedProperty property = serialized.GetIterator();
                            while (property.NextVisible(true))
                                if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null)
                                    throw new InvalidOperationException(component.GetType().Name + " has an empty reference " + property.propertyPath);
                        }
                var recorder = Day2Builder.ComponentsInScene<PlaytestRecorder>(systems)[0];
                var settings = new SerializedObject(recorder);
                var entries = settings.FindProperty("entries");
                if (entries.arraySize != 3) throw new InvalidOperationException("D17 requires the three M01 entry planes.");
                var bootstrap = new SerializedObject(Day2Builder.ComponentsInScene<MissionBootstrap>(systems)[0]);
                if (bootstrap.FindProperty("normalDifficulty").objectReferenceValue == null || bootstrap.FindProperty("hardDifficulty").objectReferenceValue == null)
                    throw new InvalidOperationException("M01 bootstrap needs Normal and Hard profiles.");
            });
            Directory.CreateDirectory("Logs/Day17");
            File.WriteAllText("Logs/Day17/Validation.txt", "PASS: Normal/Hard profiles, additive mission binding, local CSV recorder, three entry planes, five contextual tutorial prompts, controls screen and optional fairness survey. Human KPI verification requires real sessions.\n");
        }

        private static DifficultyProfile CreateProfile(string path, bool hard)
        {
            var profile = AssetDatabase.LoadAssetAtPath<DifficultyProfile>(path);
            if (profile != null) return profile;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            profile = ScriptableObject.CreateInstance<DifficultyProfile>();
            var data = new SerializedObject(profile);
            data.FindProperty("level").enumValueIndex = hard ? 1 : 0;
            data.FindProperty("vision").floatValue = hard ? 1.15f : 1f;
            data.FindProperty("detection").floatValue = hard ? 1.25f : 1f;
            data.FindProperty("hearing").floatValue = hard ? 1.2f : 1f;
            data.FindProperty("reaction").floatValue = hard ? 0.4f : 0.6f;
            data.FindProperty("alertDecay").floatValue = hard ? 0.7f : 1f;
            data.FindProperty("incomingDamage").floatValue = hard ? 1.2f : 1f;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        private static void ConfigureMenu(Scene menu)
        {
            Transform canvas = Day2Builder.ComponentsInScene<Canvas>(menu)[0].transform;
            Delete(canvas.Find("Playtest_D17"));
            RectTransform root = Rect("Playtest_D17", canvas, 0f, 0f, 1f, 1f);
            Label(root, "SessionTitle", "PLAYTEST LOCAL · CÓDIGO ANÓNIMO", 17f, 0.10f, 0.115f, 0.62f, 0.15f);
            RectTransform field = Rect("ParticipantCode", root, 0.10f, 0.060f, 0.33f, 0.11f);
            Image background = Day11Builder.ImageOn(field, new Color32(24, 46, 60, 255), true);
            RectTransform viewport = Rect("Viewport", field, 0.04f, 0.03f, 0.96f, 0.97f);
            viewport.gameObject.AddComponent<RectMask2D>();
            TMP_Text text = Label(viewport, "Text", "", 19f, 0f, 0f, 1f, 1f);
            TMP_Text placeholder = Label(viewport, "Placeholder", "Código · P01", 18f, 0f, 0f, 1f, 1f);
            placeholder.color = new Color32(150, 175, 187, 255);
            var input = field.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = background; input.textViewport = viewport;
            input.textComponent = (TMP_Text)text; input.placeholder = placeholder;
            input.characterLimit = 24;
            Button begin = Button(root, "StartPlaytest", "INICIAR PLAYTEST", 0.35f, 0.06f, 0.60f, 0.11f);
            Button difficulty = Button(root, "SelectDifficulty", "", 0.67f, 0.11f, 0.90f, 0.18f);
            TMP_Text status = Label(root, "PlaytestStatus", "", 16f, 0.10f, 0.012f, 0.96f, 0.05f);
            var presenter = root.gameObject.AddComponent<PlaytestMenu>();
            Set(presenter, "mission", AssetDatabase.LoadAssetAtPath<SceneSet>(Root + "Settings/Mission01.asset"));
            Set(presenter, "participant", input); Set(presenter, "status", status);
            Set(presenter, "difficultyLabel", difficulty.GetComponentInChildren<TMP_Text>());
            Set(presenter, "begin", begin); Set(presenter, "difficulty", difficulty);
            foreach (SceneNavigationPanel navigation in Day2Builder.ComponentsInScene<SceneNavigationPanel>(menu))
            {
                var data = new SerializedObject(navigation);
                var oldStatus = data.FindProperty("status").objectReferenceValue as TMP_Text;
                if (oldStatus != null && oldStatus != status) oldStatus.text = "";
                data.FindProperty("startsPractice").boolValue = true;
                data.FindProperty("status").objectReferenceValue = status;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            UpdateControls(menu);
        }

        private static void ConfigureMission(Scene systems, DifficultyProfile normal, DifficultyProfile hard)
        {
            var mission = Day2Builder.ComponentsInScene<MissionManager>(systems)[0];
            var squad = Day2Builder.ComponentsInScene<SquadManager>(systems)[0];
            var bootstrap = Day2Builder.ComponentsInScene<MissionBootstrap>(systems)[0];
            Set(bootstrap, "normalDifficulty", normal); Set(bootstrap, "hardDifficulty", hard);
            var recorder = mission.GetComponent<PlaytestRecorder>();
            if (recorder == null) recorder = mission.gameObject.AddComponent<PlaytestRecorder>();
            Set(recorder, "mission", mission); Set(recorder, "squad", squad);
            Set(recorder, "objectives", Day2Builder.ComponentsInScene<SandboxObjectives>(systems)[0]);
            var data = new SerializedObject(recorder);
            var gates = data.FindProperty("entries"); gates.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var gate = gates.GetArrayElementAtIndex(i);
                gate.FindPropertyRelative("Center").vector3Value = MissionBlockoutLayout.EntryThresholds[i];
                gate.FindPropertyRelative("Inward").vector3Value = MissionBlockoutLayout.EntryNormals[i];
                gate.FindPropertyRelative("HalfWidth").floatValue = i == 2 ? 2.5f : 0.85f;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            Transform hud = Day2Builder.ComponentsInScene<MissionHud>(systems)[0].transform;
            MissionHud missionHud = hud.GetComponent<MissionHud>();
            Day13MissionUi.ConfigureAssignmentStatus(missionHud);
            ObjectivesHud objectivesHud = Day2Builder.ComponentsInScene<ObjectivesHud>(systems)[0];
            var objectiveFields = new SerializedObject(objectivesHud);
            GameObject objectivePanel = (GameObject)objectiveFields.FindProperty("panel").objectReferenceValue;
            TMP_Text objectiveTitle = objectivePanel == null ? null : objectivePanel.transform.Find("ObjectivesTitle")?.GetComponent<TMP_Text>();
            if (objectiveTitle != null) objectiveTitle.text = "TAREAS Y BONOS · M01";
            if (objectivePanel != null)
                foreach (TMP_Text objectiveLine in objectivePanel.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (objectiveLine.text.StartsWith("[ ] S2", StringComparison.Ordinal))
                        objectiveLine.text = "[ ] BONO · Mantén la alerta baja";
                    else if (objectiveLine.text.StartsWith("[ ] S4", StringComparison.Ordinal))
                        objectiveLine.text = "[ ] BONO · Rescata a las tres personas";
                    objectiveLine.textWrappingMode = TextWrappingModes.Normal;
                    objectiveLine.overflowMode = TextOverflowModes.Truncate;
                }
            Delete(hud.Find("Tutorial_D17"));
            RectTransform hint = Rect("Tutorial_D17", hud, 0.10f, 0.81f, 0.75f, 0.94f);
            Day11Builder.ImageOn(hint, new Color32(11, 24, 35, 235), false);
            var group = hint.gameObject.AddComponent<CanvasGroup>();
            TMP_Text hintLabel = Label(hint, "Hint", "", 17f, 0.03f, 0.05f, 0.97f, 0.95f);
            hintLabel.enableAutoSizing = true;
            hintLabel.fontSizeMin = 14f;
            hintLabel.fontSizeMax = 17f;
            hintLabel.textWrappingMode = TextWrappingModes.Normal;
            hintLabel.overflowMode = TextOverflowModes.Truncate;
            var tutorial = hint.gameObject.AddComponent<MissionTutorial>();
            Set(tutorial, "mission", mission); Set(tutorial, "label", hintLabel); Set(tutorial, "panel", group);

            Transform results = hud.Find("MissionResults/Card");
            var cardRect = (RectTransform)results;
            cardRect.anchorMin = new Vector2(0.25f, 0.11f); cardRect.anchorMax = new Vector2(0.75f, 0.89f);
            var summary = (RectTransform)results.Find("Summary");
            summary.anchorMin = new Vector2(0.10f, 0.36f); summary.anchorMax = new Vector2(0.90f, 0.77f);
            Delete(results.Find("Fairness_D17"));
            RectTransform survey = Rect("Fairness_D17", results, 0.10f, 0.205f, 0.90f, 0.355f);
            Label(survey, "Question", "¿La detección fue justa?  1 nada · 5 mucho", 18f, 0f, 0.65f, 1f, 1f);
            var scores = new Button[5];
            for (int i = 0; i < scores.Length; i++)
                scores[i] = Button(survey, "Fairness" + (i + 1), (i + 1).ToString(), i * 0.2f + 0.01f, 0.27f, i * 0.2f + 0.18f, 0.65f);
            TMP_Text status = Label(survey, "SaveStatus", "", 15f, 0f, 0f, 1f, 0.26f);
            var feedback = hud.GetComponent<PlaytestFeedback>();
            if (feedback == null) feedback = hud.gameObject.AddComponent<PlaytestFeedback>();
            Set(feedback, "mission", mission); Set(feedback, "recorder", recorder);
            Set(feedback, "panel", survey.gameObject); Set(feedback, "status", status);
            Day2RigFactory.SetObjects(feedback, "scores", scores);
            survey.gameObject.SetActive(false);
            UpdateControls(systems);
        }

        private static void UpdateControls(Scene scene)
        {
            foreach (TMP_Text label in Day2Builder.ComponentsInScene<TMP_Text>(scene))
            {
                if (label.name == "Bindings")
                {
                    label.text = "ELEGIR PERSONA · 1 Alpha (abre puertas) · 2 Bravo (sigilo) · 3 Charlie (cámaras) · Tab siguiente · Ctrl+A todos\n"
                        + "MOVER · Clic derecho en el suelo · Shift + clic derecho añade una parada · Ctrl + clic derecho corre\n"
                        + "CÁMARA · WASD o flechas desplazan · Rueda acerca/aleja · Botón central + ratón gira\n"
                        + "SIGILO · C agacha al equipo · V muestra las zonas vigiladas · B + clic derecho hace que Alpha fuerce la puerta\n"
                        + "ACCIONES · Clic derecho en puerta u objeto · F + clic izquierdo marca a quién disparar · Y cambia el fuego automático · R recarga\n"
                        + "EQUIPO · H espera aquí · G avanza en fila · Q abre órdenes · O muestra tareas · Espacio pausa y reanuda\n"
                        + "ESTADOS · Listo · Caminando · Corriendo · Agachado · Usando objeto · Esperando aquí · En fila (sigue al líder)\n"
                        + "SALUD Y OBJETIVOS · Herido/Fuera de combate avisan de salud · P1 = manifiesto en D (Bravo) · P2 = baliza en C (Charlie)\n"
                        + "0/2 = ninguna de esas dos tareas está hecha · 1/2 = una hecha · 2/2 = ambas hechas";
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 13f;
                    label.fontSizeMax = 18f;
                }
                else if (label.text.StartsWith("Espacio  Pausa", StringComparison.Ordinal))
                {
                    label.text = "Espacio · Pausar/reanudar   |   Shift + clic derecho · Añadir parada   |   Ctrl + clic derecho · Correr   |   C · Agacharse   |   H · Esperar";
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 12f;
                    label.fontSizeMax = 16f;
                    label.textWrappingMode = TextWrappingModes.Normal;
                    label.overflowMode = TextOverflowModes.Truncate;
                }
            }
        }

        private static void RefreshGameplayLabels()
        {
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene open = SceneManager.GetSceneAt(i);
                if ((open.isDirty || string.IsNullOrEmpty(open.path)) && !IsEmptyBatchStartupScene(open))
                    throw new InvalidOperationException("Save open scenes before refreshing player guidance.");
            }

            try
            {
                Scene gameplay = EditorSceneManager.OpenScene(GameplayPath, OpenSceneMode.Single);
                foreach (GameObject root in gameplay.GetRootGameObjects())
                    foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                    {
                        if (text.text == "P1  MANIFIESTO") text.text = "P1 · DOCUMENTO DE CARGA";
                        else if (text.text == "P2  BALIZA") text.text = "P2 · BALIZA DE RESCATE";
                        else if (text.text == "ALPHA · BRECHA") text.text = "ALPHA · ABRIR A LA FUERZA";
                        else if (text.text == "E1  CORTAR VALLA") text.text = "ACCESO · CORTAR VALLA";
                    }
                if (!EditorSceneManager.SaveScene(gameplay)) throw new IOException("M01 gameplay guidance could not be saved.");
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (!Application.isBatchMode && setup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static RectTransform Rect(string name, Transform parent, float x0, float y0, float x1, float y1)
            => Day11Builder.Rect(name, parent, new Vector2(x0, y0), new Vector2(x1, y1));
        private static TMP_Text Label(Transform parent, string name, string text, float size, float x0, float y0, float x1, float y1)
            => Day8Builder.Text(name, parent, Day13Builder.Font, new Vector2(x0, y0), new Vector2(x1, y1), text, size);
        private static Button Button(Transform parent, string name, string text, float x0, float y0, float x1, float y1)
            => Day11Builder.AddButton(parent, name, text, new Vector2(x0, y0), new Vector2(x1, y1));
        private static void RequireCount<T>(Scene scene, int expected) where T : Component
        {
            if (Day2Builder.ComponentsInScene<T>(scene).Length != expected) throw new InvalidOperationException("Unexpected D17 component count " + typeof(T).Name);
        }
        private static void Open(Action<Scene, Scene> action)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene open = SceneManager.GetSceneAt(i);
                if ((open.isDirty || string.IsNullOrEmpty(open.path)) && !IsEmptyBatchStartupScene(open))
                    throw new InvalidOperationException("Save open scenes before preparing D17.");
            }
            try { action(EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single), EditorSceneManager.OpenScene(SystemsPath, OpenSceneMode.Additive)); }
            finally
            {
                if (!Application.isBatchMode && setup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static bool IsEmptyBatchStartupScene(Scene scene)
            => Application.isBatchMode && string.IsNullOrEmpty(scene.path) && scene.rootCount == 0;
    }
}
