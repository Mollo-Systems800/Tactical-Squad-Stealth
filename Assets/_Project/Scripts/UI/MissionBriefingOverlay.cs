using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Squad.CameraSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class MissionBriefingOverlay : MonoBehaviour
    {
        private readonly struct TutorialStep
        {
            public readonly string Title, Intelligence, Plan, Objectives, Alpha, Bravo, Charlie, Reminder;

            public TutorialStep(string title, string intelligence, string plan, string objectives,
                string alpha, string bravo, string charlie, string reminder)
            {
                Title = title; Intelligence = intelligence; Plan = plan; Objectives = objectives;
                Alpha = alpha; Bravo = bravo; Charlie = charlie; Reminder = reminder;
            }
        }

        private static readonly TutorialStep[] FullGameTutorial =
        {
            new TutorialStep("BIENVENIDO A MUELLE FRÍO",
                "Vas a dirigir a tres personas. Esta guía te enseña a moverlas y completar su primera misión.",
                "Hay dos tareas importantes: recoger el documento de carga en D y encender la baliza en C.",
                "Después, lleva al equipo hasta F y mantenlo allí durante cinco segundos.",
                "ALPHA · Abre la puerta marcada para despejar el camino.",
                "BRAVO · Detén a un guardia sin hacer ruido y recoge el documento en D.",
                "CHARLIE · Apaga las cámaras y enciende la baliza en C.",
                "Las tres personas tienen una tarea. La misión no avanza si falta alguna."),
            new TutorialStep("PASO 1 · ELIGE A QUIÉN CONTROLAR",
                "Pulsa 1 para Alpha, 2 para Bravo y 3 para Charlie. Ctrl+A elige a los tres juntos.",
                "Clic izquierdo elige a una persona. Arrastra para marcar varias; Shift las suma a la selección.",
                "WASD o flechas mueven la cámara. Rueda acerca o aleja; botón central + arrastre gira la vista.",
                "Alpha abre puertas cerradas. Es el más resistente.",
                "Bravo se mueve sin llamar la atención y puede detener guardias por la espalda.",
                "Charlie apaga cámaras y activa aparatos. Tab cambia a la siguiente persona; O muestra las tareas.",
                "Esc abre la pausa, los controles y las opciones."),
            new TutorialStep("PASO 2 · PAUSA Y MOVIMIENTO",
                "Espacio detiene o reanuda el juego. Mientras está detenido puedes elegir personas y preparar sus movimientos.",
                "Clic derecho en el suelo les dice a dónde ir. Mantén Shift y haz otro clic derecho para añadir una parada.",
                "Ctrl + clic derecho hace que corran. Las paradas añadidas se recorren en orden al reanudar con Espacio.",
                "H detiene al equipo y le pide que espere.",
                "G hace que el grupo avance en fila detrás de quien hayas elegido como líder.",
                "El indicador bajo cada nombre muestra su actividad y cuántas paradas le quedan.",
                "Usa la pausa para preparar la ruta antes de cruzar una zona vigilada."),
            new TutorialStep("PASO 3 · MOVERSE SIN QUE TE VEAN",
                "C hace que las personas elegidas se agachen. Así es más difícil que las vean, pero avanzan más lento.",
                "Las luces, la cercanía y hacia dónde miran los guardias y las cámaras cambian el riesgo de ser visto.",
                "V muestra las zonas vigiladas. La flecha amarilla señala el lugar al que debes ir ahora.",
                "Avanza por sombra y detrás de objetos grandes. No cruces frente a una cámara encendida.",
                "Para detener a un guardia sin ruido, acércate por detrás y haz clic derecho sobre él.",
                "Apaga las cámaras desde su consola para que dejen de vigilar el muelle.",
                "Si el indicador de alerta sube, escóndete detrás de una pared y espera."),
            new TutorialStep("PASO 4 · ALPHA ABRE LA PUERTA",
                "Pulsa 1 para elegir a Alpha y sigue la flecha hasta la puerta marcada como su tarea.",
                "Pulsa 1 para elegir a Alpha y haz clic derecho en la puerta marcada para abrirla a la fuerza. B también elige esa acción.",
                "Abrirla a la fuerza hace ruido. Espera a que los demás estén a cubierto antes de dar la orden.",
                "Esta puerta solo cuenta para Alpha cuando se abre a la fuerza. Un clic derecho de Alpha en la puerta marcada basta.",
                "Bravo espera en un lugar oculto mientras Alpha abre el paso.",
                "Charlie protege al grupo y luego va a las cámaras.",
                "0/1 significa que falta abrir esta puerta. Al hacerlo cambiará a 1/1."),
            new TutorialStep("PASO 5 · BRAVO RECOGE EL DOCUMENTO",
                "Pulsa 2 para elegir a Bravo y sigue la flecha hasta el guardia cerca del documento en D.",
                "Acércate por detrás y haz clic derecho sobre el guardia. Bravo lo detendrá sin disparar.",
                "Luego sigue la flecha hasta el documento de carga y haz clic derecho para recogerlo.",
                "P1 quiere decir “tarea principal 1”: recoger el manifiesto, la lista de carga del muelle.",
                "Bravo debe hacer las dos cosas: detener al guardia en silencio y recoger el documento.",
                "Alpha y Charlie esperan a cubierto mientras Bravo trabaja.",
                "0/2 significa cero tareas de Bravo hechas de dos. Al terminar ambas verás 2/2."),
            new TutorialStep("PASO 6 · CHARLIE ENCIENDE LA BALIZA",
                "Pulsa 3 para elegir a Charlie y sigue la flecha hasta la consola de cámaras en E.",
                "Haz clic derecho sobre la consola. Cuando termine, las cámaras dejarán de vigilar.",
                "Después, sigue la flecha hasta la baliza en C y haz clic derecho para encenderla.",
                "P2 quiere decir “tarea principal 2”: encender la baliza para pedir el rescate.",
                "Bravo recoge el manifiesto en D. Alpha abre la puerta marcada.",
                "Charlie debe apagar las cámaras y encender la baliza.",
                "0/2 significa cero tareas de Charlie hechas de dos. Al completar ambas verás 2/2."),
            new TutorialStep("PASO 7 · OBJETOS Y LUGARES SEGUROS",
                "Clic derecho sobre un objeto indica a la persona elegida que lo use o lo recoja.",
                "Q abre un menú de órdenes en pantalla. Allí eliges caminar, correr, agacharte, esperar o usar algo.",
                "Clic derecho sobre un lugar protegido envía al equipo a cubrirse. Shift añade esa parada al camino.",
                "Si alguien va al lugar equivocado, pulsa H para que se detenga y vuelve a indicarle el camino.",
                "Las barras muestran cuánto falta para terminar de abrir, recoger o activar algo.",
                "Espacio también detiene esas acciones. Reanuda el juego para que continúen.",
                "Cuando veas la flecha amarilla, ese es el siguiente lugar necesario para completar la misión."),
            new TutorialStep("PASO 8 · ARMAS Y PELEAS",
                "Es mejor que no te vean. Si empieza un tiroteo, puedes ordenar al equipo que se defienda.",
                "Mantén F y haz clic izquierdo sobre un guardia para que el equipo elegido le dispare.",
                "Y cambia entre disparar por cuenta propia y esperar tu orden. R recarga el arma.",
                "Los disparos hacen ruido: los guardias cercanos pueden correr hacia tu posición.",
                "La munición se gasta y la salud baja al recibir disparos. Mira las barras bajo cada nombre.",
                "Apagar las cámaras y acercarte por detrás suele ser más seguro que pelear.",
                "Si cambias de idea, pulsa H para detener a quienes elegiste."),
            new TutorialStep("PASO 9 · REÚNE AL EQUIPO Y EXTRAE",
                "Antes de ir a F, recoge el manifiesto en D, enciende la baliza en C y termina las tareas del equipo.",
                "Pulsa Ctrl+A y haz clic derecho dentro del círculo marcado con F para reunir a todos.",
                "Quienes sigan vivos deben quedarse dentro del círculo durante cinco segundos.",
                "Para abrir la salida: Alpha abre la puerta; Bravo detiene a un guardia y recoge P1; Charlie apaga las cámaras y enciende P2. Después extrae a alguien.",
                "El rango mejora si mantienes el sigilo y extraes al escuadrón completo.",
                "Después puedes volver a intentar la misión o regresar al menú.",
                "Listo = espera; Caminando = va a pie; Corriendo = va deprisa; Agachado = se esconde; Usando = trabaja; Detenido = espera; En fila = sigue al líder. Herido o Fuera de combate son avisos de salud.")
        };

        private const float RevealDelay = 0.16f;
        private const float RevealDuration = 0.38f;
        private const float SlidePixels = 18f;

        [SerializeField] private SceneSet missionScenes;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text operationCode, operationTitle, intelligence, tacticalPlan;
        [SerializeField] private TMP_Text primaryObjectives, alphaOrders, bravoOrders, charlieOrders;
        [SerializeField] private CanvasGroup[] revealGroups;
        [SerializeField] private RectTransform[] revealRects;
        [SerializeField] private Button beginMission, skipAnimation;
        [SerializeField] private SquadManager squad;
        [SerializeField] private SquadInputController squadInput;
        [SerializeField] private TacticalCameraController tacticalCamera;

        private Vector2[] targetPositions;
        private float animationElapsed;
        private bool animationFinished, inputStateCaptured, ownsPause, initialized;
        private bool previousInputEnabled, previousCameraEnabled;
        private bool tutorialMode;
        private int tutorialStep;

        private void Awake()
        {
            if (!ValidateReferences())
            {
                Debug.LogError("Mission briefing overlay has incomplete scene bindings.", this);
                enabled = false;
                gameObject.SetActive(false);
                return;
            }

            CampaignCatalog catalog = CampaignSession.Catalog;
            int index = catalog == null ? -1 : catalog.IndexOf(missionScenes);
            if (catalog == null || !catalog.IsValid || index < 0)
            {
                Debug.LogError("Mission briefing could not resolve this operation in CampaignCatalog.", this);
                enabled = false;
                gameObject.SetActive(false);
                return;
            }

            tutorialMode = TutorialSession.IsActiveFor(missionScenes) && index == 0;

            operationCode.text = "PROTOCOLO DE DESPLIEGUE  /  " + (index + 1).ToString("00") + " — " + catalog.Count.ToString("00");
            operationTitle.text = catalog.Title(index).ToUpperInvariant();
            intelligence.text = catalog.Briefing(index);
            tacticalPlan.text = catalog.Plan(index);
            primaryObjectives.text = catalog.PrimaryObjectives(index);
            alphaOrders.text = catalog.AlphaOrders(index);
            bravoOrders.text = catalog.BravoOrders(index);
            charlieOrders.text = catalog.CharlieOrders(index);

            targetPositions = new Vector2[revealRects.Length];
            for (int i = 0; i < revealRects.Length; i++)
            {
                targetPositions[i] = revealRects[i].anchoredPosition;
                revealRects[i].anchoredPosition = targetPositions[i] + Vector2.down * SlidePixels;
                revealGroups[i].alpha = 0f;
            }
            beginMission.interactable = false;
            initialized = true;
        }

        private void OnEnable()
        {
            if (!initialized) return;
            if (tutorialMode)
            {
                beginMission.onClick.AddListener(NextTutorialStep);
                skipAnimation.onClick.AddListener(PreviousTutorialStep);
                SetTutorialStep(0);
            }
            else
            {
                beginMission.onClick.AddListener(BeginMission);
                skipAnimation.onClick.AddListener(SkipAnimation);
            }
            animationElapsed = 0f;
            animationFinished = tutorialMode;
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            skipAnimation.gameObject.SetActive(true);
            beginMission.interactable = tutorialMode;
            if (tutorialMode)
            {
                for (int i = 0; i < revealGroups.Length; i++)
                {
                    revealGroups[i].alpha = 1f;
                    revealRects[i].anchoredPosition = targetPositions[i];
                }
            }

            TacticalPause pause = squad.Pause;
            if (pause == null)
            {
                Debug.LogError("Mission briefing requires the scene TacticalPause.", this);
                gameObject.SetActive(false);
                return;
            }
            if (!pause.IsPaused) ownsPause = pause.SetPaused(true);

            previousInputEnabled = squadInput.enabled;
            previousCameraEnabled = tacticalCamera.enabled;
            inputStateCaptured = true;
            squadInput.enabled = false;
            tacticalCamera.enabled = false;
        }

        private void OnDisable()
        {
            if (beginMission != null) beginMission.onClick.RemoveListener(BeginMission);
            if (skipAnimation != null) skipAnimation.onClick.RemoveListener(SkipAnimation);
            if (beginMission != null) beginMission.onClick.RemoveListener(NextTutorialStep);
            if (skipAnimation != null) skipAnimation.onClick.RemoveListener(PreviousTutorialStep);
            if (!inputStateCaptured) return;

            inputStateCaptured = false;
            if (squadInput != null) squadInput.enabled = previousInputEnabled;
            if (tacticalCamera != null) tacticalCamera.enabled = previousCameraEnabled;
            if (ownsPause && squad != null && squad.Pause != null && squad.Pause.IsPaused)
                squad.Pause.SetPaused(false);
            ownsPause = false;
        }

        private void Update()
        {
            if (animationFinished || tutorialMode) return;
            animationElapsed += Time.unscaledDeltaTime;
            for (int i = 0; i < revealGroups.Length; i++)
            {
                float progress = Mathf.Clamp01((animationElapsed - i * RevealDelay) / RevealDuration);
                float eased = Mathf.SmoothStep(0f, 1f, progress);
                revealGroups[i].alpha = eased;
                revealRects[i].anchoredPosition = Vector2.Lerp(
                    targetPositions[i] + Vector2.down * SlidePixels, targetPositions[i], eased);
            }

            float finishAt = RevealDuration + RevealDelay * (revealGroups.Length - 1);
            if (animationElapsed >= finishAt) FinishAnimation();
        }

        private void SkipAnimation()
        {
            if (animationFinished) return;
            for (int i = 0; i < revealGroups.Length; i++)
            {
                revealGroups[i].alpha = 1f;
                revealRects[i].anchoredPosition = targetPositions[i];
            }
            FinishAnimation();
        }

        private void FinishAnimation()
        {
            animationFinished = true;
            beginMission.interactable = true;
            skipAnimation.gameObject.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(beginMission.gameObject);
        }

        private void BeginMission()
        {
            if (animationFinished) gameObject.SetActive(false);
        }

        private void NextTutorialStep()
        {
            if (!tutorialMode) return;
            if (tutorialStep + 1 < FullGameTutorial.Length)
            {
                SetTutorialStep(tutorialStep + 1);
                return;
            }

            TutorialSession.MarkGameplayStarted(missionScenes);
            tutorialMode = false;
            gameObject.SetActive(false);
        }

        private void PreviousTutorialStep()
        {
            if (tutorialMode && tutorialStep > 0) SetTutorialStep(tutorialStep - 1);
        }

        private void SetTutorialStep(int index)
        {
            tutorialStep = Mathf.Clamp(index, 0, FullGameTutorial.Length - 1);
            TutorialStep step = FullGameTutorial[tutorialStep];
            operationCode.text = $"TUTORIAL COMPLETO · NIVEL 1 · PASO {tutorialStep + 1:00}/{FullGameTutorial.Length:00}";
            operationTitle.text = step.Title;
            intelligence.text = step.Intelligence;
            tacticalPlan.text = step.Plan;
            primaryObjectives.text = step.Objectives;
            alphaOrders.text = step.Alpha;
            bravoOrders.text = step.Bravo;
            charlieOrders.text = step.Charlie;
            revealGroups[4].transform.GetChild(0).GetComponent<TMP_Text>().text = "ASIGNACIÓN DEL EQUIPO · ALPHA / BRAVO / CHARLIE";
            revealGroups[5].GetComponentInChildren<TMP_Text>(true).text = step.Reminder;
            beginMission.GetComponentInChildren<TMP_Text>(true).text = tutorialStep + 1 == FullGameTutorial.Length
                ? "EMPEZAR NIVEL 1" : "SIGUIENTE PASO";
            skipAnimation.GetComponentInChildren<TMP_Text>(true).text = "PASO ANTERIOR";
            skipAnimation.interactable = true;
            beginMission.interactable = true;
            revealGroups[1].transform.GetChild(0).GetComponent<TMP_Text>().text = "QUÉ VAS A APRENDER";
            revealGroups[2].transform.GetChild(0).GetComponent<TMP_Text>().text = "PLAN DE ESTE PASO";
            revealGroups[3].transform.GetChild(0).GetComponent<TMP_Text>().text = "REGLA / OBJETIVO";
        }

        private bool ValidateReferences()
        {
            return missionScenes != null && canvasGroup != null && operationCode != null && operationTitle != null
                && intelligence != null && tacticalPlan != null && primaryObjectives != null && alphaOrders != null
                && bravoOrders != null && charlieOrders != null && beginMission != null && skipAnimation != null
                && squad != null && squadInput != null && tacticalCamera != null && revealGroups != null
                && revealRects != null && revealGroups.Length == 6 && revealRects.Length == revealGroups.Length
                && HasAll(revealGroups) && HasAll(revealRects);
        }

        private static bool HasAll<T>(T[] values) where T : Object
        {
            for (int i = 0; i < values.Length; i++) if (values[i] == null) return false;
            return true;
        }
    }
}
