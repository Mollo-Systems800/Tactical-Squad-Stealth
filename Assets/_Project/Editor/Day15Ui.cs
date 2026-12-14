using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Squad.CameraSystem;
using BlackoutProtocol.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BlackoutProtocol.Editor.Day13Builder;

namespace BlackoutProtocol.Editor
{
    internal static class Day15Ui
    {
        internal const string MenuRoot = "Menu_D15", HudRoot = "MissionHud_D15";
        private static readonly Color Panel = new Color32(11, 24, 35, 253);
        private static readonly Color AccentLine = new Color32(87, 204, 180, 255);
        private static readonly Color Muted = new Color32(168, 194, 205, 255);

        internal static void Apply(Scene menu, Scene systems, AudioMixer mixer)
        {
            Canvas menuHud = Day2Builder.ComponentsInScene<Canvas>(menu)[0];
            Delete(menuHud.transform.Find(MenuRoot));
            RectTransform main = Box(MenuRoot, menuHud.transform, 0f, 0f, 1f, 1f);
            Button settings = Button(main, "MenuOptions", "OPCIONES", 0.67f, 0.45f, 0.90f, 0.53f);
            Button controls = Button(main, "MenuControls", "CONTROLES", 0.67f, 0.34f, 0.90f, 0.42f);
            Button credits = Button(main, "MenuCredits", "CRÉDITOS", 0.67f, 0.23f, 0.90f, 0.30f);
            CreateSettings(main, settings, controls, credits, mixer, true);

            var missionHud = Day2Builder.ComponentsInScene<MissionHud>(systems)[0];
            var squad = Day2Builder.ComponentsInScene<SquadManager>(systems)[0];
            var hud = (RectTransform)missionHud.transform;
            Delete(hud.Find(HudRoot));
            RectTransform layer = Box(HudRoot, hud, 0f, 0f, 1f, 1f);
            CreateFeedback(layer, squad);
            Button pauseButton = Button(layer, "OpenPauseMenu", "MENÚ", 0.777f, 0.09f, 0.866f, 0.13f);

            RectTransform pause = Modal(layer, "PauseMenu", out RectTransform card, 0.29f, 0.24f, 0.71f, 0.76f);
            Headline(card, "PAUSA TÁCTICA", "ESC PARA VOLVER AL MAPA");
            Button resume = Button(card, "ClosePauseMenu", "VOLVER AL MAPA", 0.11f, 0.59f, 0.89f, 0.71f);
            Button options = Button(card, "PauseOptions", "OPCIONES", 0.11f, 0.44f, 0.89f, 0.56f);
            Button help = Button(card, "PauseControls", "CONTROLES", 0.11f, 0.29f, 0.48f, 0.41f);
            Button authors = Button(card, "PauseCredits", "CRÉDITOS", 0.52f, 0.29f, 0.89f, 0.41f);
            Button abandon = Button(card, "PauseAbandon", "ABANDONAR MISIÓN", 0.11f, 0.11f, 0.89f, 0.23f);
            pause.gameObject.SetActive(false);
            SettingsMenu missionSettings = CreateSettings(layer, options, help, authors, mixer, false);

            var pauseMenu = layer.gameObject.AddComponent<MissionPauseMenu>();
            Set(pauseMenu, "mission", Day2Builder.ComponentsInScene<MissionManager>(systems)[0]);
            Set(pauseMenu, "missionHud", missionHud);
            Set(pauseMenu, "squad", squad);
            Set(pauseMenu, "input", Day2Builder.ComponentsInScene<SquadInputController>(systems)[0]);
            Set(pauseMenu, "cameraRig", Day2Builder.ComponentsInScene<TacticalCameraController>(systems)[0]);
            Set(pauseMenu, "radial", Day2Builder.ComponentsInScene<TacticalRadial>(systems)[0]);
            Set(pauseMenu, "settings", missionSettings);
            Set(pauseMenu, "overlay", pause.gameObject);
            Set(pauseMenu, "show", pauseButton);
            Set(pauseMenu, "resume", resume);
            Set(pauseMenu, "abandon", abandon);
        }

        private static SettingsMenu CreateSettings(RectTransform layer, Button options, Button help, Button authors,
            AudioMixer mixer, bool main)
        {
            RectTransform overlay = Modal(layer, "SettingsOverlay", out RectTransform card, 0.25f, 0.18f, 0.75f, 0.82f);
            Headline(card, "OPCIONES", "AUDIO Y CÁMARA");
            Slider master = AddSlider(card, "MasterVolume", "Volumen general", 0.63f, out TMP_Text masterValue);
            Slider sfx = AddSlider(card, "SfxVolume", "Efectos y ambiente", 0.52f, out TMP_Text sfxValue);
            Slider music = AddSlider(card, "MusicVolume", "Música", 0.41f, out TMP_Text musicValue);
            Slider ui = AddSlider(card, "UiVolume", "Interfaz y alertas", 0.30f, out TMP_Text uiValue);
            Slider sensitivity = AddSlider(card, "CameraSensitivity", "Sensibilidad · órbita y zoom", 0.19f, out TMP_Text sensitivityValue,
                GamePreferences.MinimumSensitivity, GamePreferences.MaximumSensitivity);
            Button closeSettings = Button(card, "CloseSettings", "VOLVER", 0.69f, 0.065f, 0.91f, 0.145f);

            RectTransform controls = Modal(layer, "ControlsOverlay", out card, 0.23f, 0.15f, 0.77f, 0.85f);
            Headline(card, "CONTROLES", "INFILTRACIÓN Y COMBATE");
            Text(card, "Bindings", "1 / 2 / 3   Elegir operador    ·    Ctrl+A   Seleccionar escuadrón\n"
                + "Clic derecho   Mover o interactuar    ·    Shift   Encolar\n"
                + "C   Agacharse    ·    Ctrl + clic derecho   Correr o abrir rápido\n"
                + "B / L / K + clic derecho   Brechar / ganzúa / tarjeta\n"
                + "F + clic izquierdo   Fuego focalizado    ·    Y   Fuego libre    ·    R   Recargar\n"
                + "Q   Radial    ·    H   Mantener posición    ·    G   Columna\n"
                + "V   Conos    ·    O   Objetivos    ·    Espacio   Pausa de planificación\n"
                + "WASD   Desplazar    ·    Botón central   Orbitar    ·    Rueda   Zoom\n"
                + "Esc   Menú de pausa", 20f, 0.085f, 0.18f, 0.94f, 0.75f);
            Button closeControls = Button(card, "CloseControls", "VOLVER", 0.69f, 0.065f, 0.91f, 0.145f);

            RectTransform credits = Modal(layer, "CreditsOverlay", out card, 0.25f, 0.20f, 0.75f, 0.80f);
            Headline(card, "CRÉDITOS", "BLACKOUT PROTOCOL");
            Text(card, "Attributions", "Diseño, programación, geometría modular, audio y VFX originales\n"
                + "Blackout Protocol\n\n"
                + "Vehículo y props industriales\nCar Kit 3.1 y Factory Kit 3.0 · Kenney · CC0 1.0\n\n"
                + "TextMesh Pro · Unity Technologies\nLiberation Sans · SIL Open Font License 1.1",
                22f, 0.085f, 0.19f, 0.94f, 0.75f);
            Button closeCredits = Button(card, "CloseCredits", "VOLVER", 0.69f, 0.065f, 0.91f, 0.145f);

            overlay.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            credits.gameObject.SetActive(false);
            Transform presenter = Child(layer, "Options presenter", Vector3.zero);
            var menu = presenter.gameObject.AddComponent<SettingsMenu>();
            var click = Day15Media.Source(presenter, Day15Mixer.Group(mixer, "UI"), false);
            click.clip = Day15Media.Clip("MenuClick");
            click.volume = 0.70f;
            Set(menu, "settings", overlay.gameObject);
            Set(menu, "controls", controls.gameObject);
            Set(menu, "credits", credits.gameObject);
            Set(menu, "showSettings", options);
            Set(menu, "showControls", help);
            Set(menu, "showCredits", authors);
            Set(menu, "closeSettings", closeSettings);
            Set(menu, "closeControls", closeControls);
            Set(menu, "closeCredits", closeCredits);
            Set(menu, "master", master);
            Set(menu, "sfx", sfx);
            Set(menu, "music", music);
            Set(menu, "ui", ui);
            Set(menu, "sensitivity", sensitivity);
            Set(menu, "masterValue", masterValue);
            Set(menu, "sfxValue", sfxValue);
            Set(menu, "musicValue", musicValue);
            Set(menu, "uiValue", uiValue);
            Set(menu, "sensitivityValue", sensitivityValue);
            Set(menu, "click", click);
            var data = new UnityEditor.SerializedObject(menu);
            data.FindProperty("handleEscape").boolValue = main;
            data.ApplyModifiedPropertiesWithoutUndo();
            return menu;
        }

        private static void CreateFeedback(RectTransform layer, SquadManager squad)
        {
            var controller = layer.gameObject.AddComponent<MissionFeedbackHud>();
            var markers = new TMP_Text[12];
            for (int i = 0; i < markers.Length; i++)
            {
                TMP_Text marker = Text(layer, "Combat ping " + (i + 1), "?", 29f, 0.5f, 0.5f, 0.5f, 0.5f);
                marker.rectTransform.sizeDelta = new Vector2(48f, 48f);
                marker.alignment = TextAlignmentOptions.Center;
                marker.fontStyle = FontStyles.Bold;
                marker.alpha = 0f;
                markers[i] = marker;
            }
            var panel = Box("Radio", layer, 0.018f, 0.33f, 0.35f, 0.465f);
            Day11Builder.ImageOn(panel, new Color32(12, 25, 37, 210), false);
            var visibility = panel.gameObject.AddComponent<CanvasGroup>();
            visibility.alpha = 0f;
            visibility.interactable = visibility.blocksRaycasts = false;
            TMP_Text label = Text(panel, "Title", "RADIO", 16f, 0.04f, 0.81f, 0.96f, 0.98f);
            label.color = AccentLine;
            var rows = new TMP_Text[4];
            for (int i = 0; i < rows.Length; i++)
            {
                float max = 0.79f - i * 0.19f;
                rows[i] = Text(panel, "Radio line " + (i + 1), "", 18f, 0.04f, max - 0.18f, 0.95f, max);
            }
            Set(controller, "squad", squad);
            Set(controller, "hud", layer);
            Set(controller, "radioPanel", visibility);
            Day2RigFactory.SetObjects(controller, "markers", markers);
            Day2RigFactory.SetObjects(controller, "radioRows", rows);
        }

        private static Slider AddSlider(Transform parent, string name, string label, float y, out TMP_Text value,
            float min = 0f, float max = 1f)
        {
            Text(parent, name + " label", label, 19f, 0.085f, y, 0.50f, y + 0.075f);
            value = Text(parent, name + " value", "", 19f, 0.82f, y, 0.92f, y + 0.075f);
            value.alignment = TextAlignmentOptions.MidlineRight;
            var rect = Box(name, parent, 0.53f, y + 0.009f, 0.81f, y + 0.066f);
            var track = Box("Track", rect, 0f, 0.36f, 1f, 0.64f);
            Day11Builder.ImageOn(track, new Color32(44, 76, 91, 255), true);
            var fillArea = Box("Fill area", rect, 0f, 0.36f, 1f, 0.64f);
            var fill = Box("Fill", fillArea, 0f, 0f, 0f, 1f);
            Day11Builder.ImageOn(fill, AccentLine, false);
            var handleArea = Box("Handle area", rect, 0f, 0f, 1f, 1f);
            var handle = Box("Handle", handleArea, 0f, 0f, 0f, 1f);
            handle.sizeDelta = new Vector2(14f, 0f);
            Image knob = Day11Builder.ImageOn(handle, new Color32(218, 243, 236, 255), true);
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = knob;
            slider.minValue = min;
            slider.maxValue = max;
            return slider;
        }

        private static void Headline(RectTransform card, string title, string subtitle)
        {
            TMP_Text header = Text(card, "Title", title, 32f, 0.085f, 0.81f, 0.95f, 0.96f);
            header.fontStyle = FontStyles.Bold;
            TMP_Text sub = Text(card, "Subtitle", subtitle, 15f, 0.09f, 0.76f, 0.93f, 0.82f);
            sub.color = Muted;
        }

        private static RectTransform Modal(Transform root, string name, out RectTransform card,
            float left, float bottom, float right, float top)
        {
            RectTransform shade = Box(name, root, 0f, 0f, 1f, 1f);
            Day11Builder.ImageOn(shade, new Color32(3, 10, 17, 205), true);
            card = Box("Card", shade, left, bottom, right, top);
            Day11Builder.ImageOn(card, Panel, true);
            Day11Builder.ImageOn(Box("Accent", card, 0f, 0.986f, 1f, 1f), AccentLine, false);
            return shade;
        }

        private static Button Button(Transform parent, string name, string caption, float l, float b, float r, float t)
            => Day11Builder.AddButton(parent, name, caption, new Vector2(l, b), new Vector2(r, t));

        private static RectTransform Box(string name, Transform parent, float l, float b, float r, float t)
            => Day11Builder.Rect(name, parent, new Vector2(l, b), new Vector2(r, t));

        private static TMP_Text Text(Transform parent, string name, string content, float size, float l, float b, float r, float t)
        {
            TMP_Text text = Day8Builder.Text(name, parent, Day13Builder.Font, new Vector2(l, b), new Vector2(r, t), content, size);
            text.raycastTarget = false;
            return text;
        }
    }
}
