using BlackoutProtocol.Core;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    [DisallowMultipleComponent]
    public sealed class MissionTutorial : MonoBehaviour
    {
        private static readonly string[] Hints =
        {
            "Clic derecho en el suelo envía a la persona elegida hasta allí. La flecha amarilla señala el siguiente lugar.",
            "Espacio detiene el tiempo para que prepares los movimientos. Shift + clic derecho añade una parada al camino.",
            "C agacha al equipo: avanza más lento y es más difícil que lo vean. V muestra hacia dónde miran las cámaras y guardias.",
            "P1 es el manifiesto: la lista de carga, en D. P2 es la baliza para pedir rescate, en C.",
            "Clic derecho sobre una puerta, persona u objeto inicia la acción. La barra muestra cuánto falta.",
            "Los mensajes bajo cada nombre dicen: Listo, Caminando, Corriendo, Agachado, Usando objeto, Esperando aquí o En fila. Herido y Fuera de combate avisan del estado de salud."
        };

        [SerializeField] private MissionManager mission;
        [SerializeField] private TMP_Text label;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private bool genericObjectives;
        private int seen, pending;
        private float remaining;
        private bool tutorialGuide;
        private Door alphaDoor;
        private TrainingObjectiveTarget manifest, beacon;
        private SecurityTerminal cameraTerminal;
        private TakedownTarget[] takedownTargets;
        private TakedownTarget selectedTakedown;
        private Transform guideTarget;
        private string guideText;
        private float guideHeight;
        private TextMeshPro worldArrow;
        private TMP_Text screenArrow;
        private RectTransform screenArrowRect;
        private Camera viewCamera;
        private Canvas hudCanvas;

        public int ShownMask => seen;

        private void OnEnable()
        {
            seen = pending = 0; remaining = 0f;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 19f;
            label.overflowMode = TextOverflowModes.Truncate;
            panel.interactable = panel.blocksRaycasts = false;
            EventBus.TacticalPauseChanged += OnPause;
            EventBus.OperatorMoved += OnMove;
            EventBus.OperatorInteracted += OnInteraction;
            EventBus.VisionOverlayToggleRequested += OnVision;
            EventBus.OperatorPlanChanged += OnPlan;
            mission.ProgressChanged += RefreshGuideTarget;
            tutorialGuide = TutorialSession.IsActiveFor(mission.CampaignMission);
            if (tutorialGuide) BindTutorialGuide();
            Show(0);
        }

        private void OnDisable()
        {
            EventBus.TacticalPauseChanged -= OnPause;
            EventBus.OperatorMoved -= OnMove;
            EventBus.OperatorInteracted -= OnInteraction;
            EventBus.VisionOverlayToggleRequested -= OnVision;
            EventBus.OperatorPlanChanged -= OnPlan;
            mission.ProgressChanged -= RefreshGuideTarget;
            if (worldArrow != null) Destroy(worldArrow.gameObject);
            if (screenArrow != null) Destroy(screenArrow.gameObject);
            worldArrow = null; screenArrow = null; screenArrowRect = null;
            tutorialGuide = false;
        }

        private void OnPause(TacticalPauseEvent value) { if (value.Paused && !mission.IsFinished) Queue(1); }
        private void OnMove(OperatorMoveEvent value) { if (value.Phase == MovementPhase.Started) Queue(2); }
        private void OnInteraction(OperatorInteractionEvent value) { if (value.Phase == InteractionPhase.Approaching) Queue(3); }
        private void OnVision() => Queue(4);
        private void OnPlan(OperatorPlanEvent value) => Queue(5);
        private void Queue(int hint) { if ((seen & (1 << hint)) == 0) pending |= 1 << hint; }

        private void BindTutorialGuide()
        {
            Door[] doors = FindObjectsByType<Door>(FindObjectsInactive.Exclude);
            for (int i = 0; i < doors.Length; i++)
                if (doors[i] != null && doors[i].IsCampaignAssignmentDoor) { alphaDoor = doors[i]; break; }

            TrainingObjectiveTarget[] objectives = FindObjectsByType<TrainingObjectiveTarget>(FindObjectsInactive.Exclude);
            for (int i = 0; i < objectives.Length; i++)
            {
                if (objectives[i].Objective == TrainingObjective.Manifest) manifest = objectives[i];
                else if (objectives[i].Objective == TrainingObjective.Beacon) beacon = objectives[i];
            }

            SecurityTerminal[] terminals = FindObjectsByType<SecurityTerminal>(FindObjectsInactive.Exclude);
            for (int i = 0; i < terminals.Length; i++)
                if (terminals[i] != null && terminals[i].IsCameraNetworkTerminal) { cameraTerminal = terminals[i]; break; }

            takedownTargets = FindObjectsByType<TakedownTarget>(FindObjectsInactive.Exclude);
            SquadManager squad = FindAnyObjectByType<SquadManager>();
            if (squad != null) viewCamera = squad.ViewCamera;
            hudCanvas = label.GetComponentInParent<Canvas>();
            CreateGuideArrows();
            RefreshGuideTarget();
        }

        private void CreateGuideArrows()
        {
            var worldObject = new GameObject("TutorialWorldArrow", typeof(TextMeshPro), typeof(CameraBillboard));
            worldArrow = worldObject.GetComponent<TextMeshPro>();
            worldArrow.font = label.font;
            worldArrow.fontSize = 2.3f;
            worldArrow.alignment = TextAlignmentOptions.Center;
            worldArrow.color = new Color32(255, 205, 90, 255);
            worldArrow.outlineColor = new Color32(6, 12, 19, 255);
            worldArrow.outlineWidth = 0.25f;
            worldArrow.rectTransform.sizeDelta = new Vector2(6.5f, 1.5f);
            worldArrow.gameObject.SetActive(false);

            if (hudCanvas == null) return;
            var screenObject = new GameObject("TutorialDirectionArrow", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            screenObject.transform.SetParent(hudCanvas.transform, false);
            screenArrow = screenObject.GetComponent<TMP_Text>();
            screenArrow.font = label.font;
            screenArrow.fontSize = 40f;
            screenArrow.alignment = TextAlignmentOptions.Center;
            screenArrow.color = new Color32(255, 205, 90, 255);
            screenArrow.raycastTarget = false;
            screenArrow.text = "▲";
            screenArrowRect = screenArrow.rectTransform;
            screenArrowRect.sizeDelta = new Vector2(62f, 62f);
            screenArrow.gameObject.SetActive(false);
        }

        private void RefreshGuideTarget()
        {
            if (!tutorialGuide || mission == null) return;
            selectedTakedown = null;
            if (!mission.AlphaBreachComplete)
            {
                SetGuideTarget(alphaDoor != null ? alphaDoor.transform : null,
                    "PUERTA DE ALPHA\nPulsa 1 para elegir a Alpha. Haz clic derecho para abrirla a la fuerza; B también sirve.",
                    "PUERTA · ALPHA");
            }
            else if (!mission.BravoTakedownComplete)
            {
                selectedTakedown = FindAvailableGuard();
                SetGuideTarget(selectedTakedown != null ? selectedTakedown.transform : null,
                    "GUARDIA\nPulsa 2 para elegir a Bravo. Acércate por detrás y haz clic derecho.",
                    "GUARDIA · BRAVO");
            }
            else if (!mission.BravoManifestComplete)
            {
                SetGuideTarget(manifest != null ? manifest.transform : null,
                    "P1 · DOCUMENTO DE CARGA\nPulsa 2 para elegir a Bravo y haz clic derecho para recogerlo.",
                    "P1 · DOCUMENTO");
            }
            else if (!mission.CharlieCameraNetworkComplete)
            {
                SetGuideTarget(cameraTerminal != null ? cameraTerminal.transform : null,
                    "CONSOLA DE CÁMARAS\nPulsa 3 para elegir a Charlie y haz clic derecho para apagarlas.",
                    "CÁMARAS · CHARLIE");
            }
            else if (!mission.CharlieBeaconComplete)
            {
                SetGuideTarget(beacon != null ? beacon.transform : null,
                    "P2 · BALIZA DE RESCATE\nPulsa 3 para elegir a Charlie y haz clic derecho para encenderla.",
                    "P2 · BALIZA");
            }
            else
            {
                ExtractionZone extraction = mission.Extraction;
                SetGuideTarget(extraction != null ? extraction.transform : null,
                    "SALIDA F\nReúne al equipo dentro del círculo y espera cinco segundos.",
                    "SALIDA · F");
            }
        }

        private TakedownTarget FindAvailableGuard()
        {
            if (takedownTargets == null) return null;
            Vector3 origin = manifest != null ? manifest.transform.position : transform.position;
            TakedownTarget best = null;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < takedownTargets.Length; i++)
            {
                TakedownTarget candidate = takedownTargets[i];
                if (candidate == null || !candidate.IsAvailable) continue;
                float distance = (candidate.transform.position - origin).sqrMagnitude;
                if (distance >= bestDistance) continue;
                best = candidate;
                bestDistance = distance;
            }
            return best;
        }

        private void SetGuideTarget(Transform target, string caption, string markerCaption)
        {
            if (guideTarget == target && guideText == caption) return;
            guideTarget = target;
            guideText = caption;
            guideHeight = target == null ? 0f
                : target.GetComponent<Door>() != null ? 3.6f
                : target.GetComponent<TakedownTarget>() != null ? 2.8f : 3.1f;
            if (worldArrow != null)
            {
                worldArrow.text = "▼\n" + markerCaption;
                worldArrow.gameObject.SetActive(target != null);
            }
        }

        private void Update()
        {
            if (mission.IsFinished || ModalInputScope.IsOpen)
            {
                panel.alpha = 0f;
                SetArrowsVisible(false, false);
                return;
            }

            remaining = Mathf.Max(0f, remaining - Time.unscaledDeltaTime);
            if (remaining <= 0f && pending != 0)
                for (int i = 1; i < Hints.Length; i++)
                    if ((pending & (1 << i)) != 0) { Show(i); break; }
            panel.alpha = remaining > 0f ? 1f : 0f;

            if (tutorialGuide && !mission.BravoTakedownComplete && selectedTakedown != null
                && !selectedTakedown.IsAvailable) RefreshGuideTarget();
            UpdateGuideArrows();
        }

        private void UpdateGuideArrows()
        {
            if (!tutorialGuide || guideTarget == null || viewCamera == null)
            {
                SetArrowsVisible(false, false);
                return;
            }

            if (worldArrow != null)
            {
                worldArrow.transform.position = guideTarget.position + Vector3.up * guideHeight;
                worldArrow.transform.rotation = viewCamera.transform.rotation;
            }

            Vector3 screen = viewCamera.WorldToViewportPoint(guideTarget.position);
            bool onScreen = screen.z > 0f && screen.x > 0.04f && screen.x < 0.96f && screen.y > 0.05f && screen.y < 0.95f;
            if (onScreen || screenArrowRect == null)
            {
                SetArrowsVisible(true, false);
                return;
            }

            Vector2 direction = new Vector2(screen.x - 0.5f, screen.y - 0.5f);
            if (screen.z < 0f) direction = -direction;
            float longest = Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
            if (longest < 0.001f) { SetArrowsVisible(true, false); return; }
            Vector2 anchor = Vector2.one * 0.5f + direction * (0.43f / longest);
            screenArrowRect.anchorMin = screenArrowRect.anchorMax = anchor;
            screenArrowRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            SetArrowsVisible(false, true);
        }

        private void SetArrowsVisible(bool worldVisible, bool screenVisible)
        {
            if (worldArrow != null && worldArrow.gameObject.activeSelf != worldVisible) worldArrow.gameObject.SetActive(worldVisible);
            if (screenArrow != null && screenArrow.gameObject.activeSelf != screenVisible) screenArrow.gameObject.SetActive(screenVisible);
        }

        private void Show(int hint)
        {
            seen |= 1 << hint; pending &= ~(1 << hint);
            label.text = hint == 3 && genericObjectives
                ? "Clic derecho usa el objeto que necesitas. Reúne al equipo cuando P1 (manifiesto) y P2 (baliza) estén listos."
                : Hints[hint];
            remaining = 9f; panel.alpha = 1f;
        }
    }
}
