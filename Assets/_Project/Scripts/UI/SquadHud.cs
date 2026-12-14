using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    public sealed class SquadHud : MonoBehaviour
    {
        [SerializeField] private SquadManager squad;
        [SerializeField] private Button[] operatorButtons;
        [SerializeField] private TMP_Text[] operatorStates;
        [SerializeField] private TMP_Text status;
        [SerializeField] private Image[] interactionBars;
        [SerializeField] private RectTransform dragBox;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private GameObject pauseBanner;
        [SerializeField] private TMP_Text[] plannedOrders;
        [SerializeField] private TMP_Text columnStatus;
        private readonly OperatorPlanEvent[] lastPlans = new OperatorPlanEvent[3];
        private readonly bool[] interacting = new bool[3];
        private static readonly string[] OrderNumbers = BuildOrderNumbers();

        private void OnEnable()
        {
            operatorButtons[0].onClick.AddListener(SelectAlpha);
            operatorButtons[1].onClick.AddListener(SelectBravo);
            operatorButtons[2].onClick.AddListener(SelectCharlie);
            EventBus.SquadSelectionChanged += OnSelection;
            EventBus.OperatorMoved += OnMove;
            EventBus.OperatorInteracted += OnInteraction;
            EventBus.DamageApplied += OnDamage;
            EventBus.SelectionDragged += OnDrag;
            EventBus.OperatorPlanChanged += OnPlan;
            EventBus.TacticalPauseChanged += OnPause;
            EventBus.SquadColumnChanged += OnColumn;
            OnSelection(new SquadSelectionEvent(squad.SelectedMask, squad.PrimarySlot));
            if (pauseBanner != null) pauseBanner.SetActive(squad.Pause != null && squad.Pause.IsPaused);
            OnColumn(new SquadColumnEvent(squad.ColumnEnabled));
        }

        private void OnDisable()
        {
            operatorButtons[0].onClick.RemoveListener(SelectAlpha);
            operatorButtons[1].onClick.RemoveListener(SelectBravo);
            operatorButtons[2].onClick.RemoveListener(SelectCharlie);
            EventBus.SquadSelectionChanged -= OnSelection;
            EventBus.OperatorMoved -= OnMove;
            EventBus.OperatorInteracted -= OnInteraction;
            EventBus.DamageApplied -= OnDamage;
            EventBus.SelectionDragged -= OnDrag;
            EventBus.OperatorPlanChanged -= OnPlan;
            EventBus.TacticalPauseChanged -= OnPause;
            EventBus.SquadColumnChanged -= OnColumn;
        }

        private void SelectAlpha() => squad.SelectSingle(0);
        private void SelectBravo() => squad.SelectSingle(1);
        private void SelectCharlie() => squad.SelectSingle(2);

        private void OnSelection(SquadSelectionEvent value)
        {
            for (int i = 0; i < operatorButtons.Length; i++)
                operatorButtons[i].targetGraphic.color = (value.SelectedMask & (1<<i)) != 0
                    ? squad[i].Profile.SelectionColor*0.65f : new Color(0.09f,0.14f,0.18f,1f);
        }

        private void OnMove(OperatorMoveEvent value)
        {
            if (value.Phase == MovementPhase.Retrying) { status.text = "Buscando otro camino…"; return; }
            if (value.Phase == MovementPhase.Failed)
            {
                status.text = value.Failure == MoveFailure.Blocked ? "Camino bloqueado. Orden detenida." : "No hay camino hasta ese lugar.";
                return;
            }
            if (value.Phase != MovementPhase.Rejected) { status.text = string.Empty; return; }
            status.text = value.Failure == MoveFailure.NoSelection ? "Selecciona al menos un operador."
                : value.Failure == MoveFailure.QueueFull ? "No se puede aceptar otra orden."
                : "No se puede llegar ahí. Se conserva el camino anterior.";
        }

        private void OnDamage(DamageEvent value)
        {
            for (int id = 0; id < squad.Count; id++)
                if (squad[id] != null && value.Target == squad[id].gameObject) { RefreshOperatorState(id); break; }
        }

        private void OnInteraction(OperatorInteractionEvent value)
        {
            int slot = value.OperatorId;
            if ((uint)slot < (uint)interacting.Length && value.Phase != InteractionPhase.Queued
                && value.Phase != InteractionPhase.Rejected)
            {
                bool active = value.Phase == InteractionPhase.Started || value.Phase == InteractionPhase.Progress;
                if (active != interacting[slot]) { interacting[slot] = active; RefreshOperatorState(slot); }
            }
            if (interactionBars != null && (uint)value.OperatorId < (uint)interactionBars.Length
                && value.Phase != InteractionPhase.Queued && value.Phase != InteractionPhase.Rejected)
            {
                Image bar = interactionBars[value.OperatorId];
                if (bar != null)
                {
                    bool visible = value.Phase == InteractionPhase.Started || value.Phase == InteractionPhase.Progress;
                    bar.rectTransform.anchorMax = new Vector2(value.Progress, 1f);
                    bar.transform.parent.gameObject.SetActive(visible);
                }
            }
            if (value.Phase == InteractionPhase.Progress)
            {
                status.SetText("Interacción  {0:0} %", Mathf.Floor(value.Progress * 100f));
                return;
            }

            status.text = value.Phase switch
            {
                InteractionPhase.Queued => "Esperando para usar el objeto.",
                InteractionPhase.Approaching => "Acercándose al lugar.",
                InteractionPhase.Started => "Usando el objeto · 0 %",
                InteractionPhase.Completed => "Listo.",
                InteractionPhase.Cancelled => "Acción detenida.",
                _ => value.Failure switch
                {
                    InteractionFailure.NoSelection => "Elige a alguien del equipo primero.",
                    InteractionFailure.Busy => "Alguien ya está usando esto.",
                    InteractionFailure.WrongOperator => "Esta tarea es de Alpha. Pulsa 1 para elegirlo.",
                    InteractionFailure.QueueFull => "Hay demasiadas órdenes pendientes.",
                    InteractionFailure.Unreachable => "No hay camino hasta ese objeto.",
                    InteractionFailure.OutOfReach => "Acércate más al objeto.",
                    _ => "No se puede usar ese objeto ahora."
                }
            };
        }

        private void OnPause(TacticalPauseEvent value)
        {
            if (pauseBanner != null && value.Clock == squad.Pause) pauseBanner.SetActive(value.Paused);
        }

        private void OnColumn(SquadColumnEvent value)
        {
            if (columnStatus != null) columnStatus.text = value.Enabled ? "G  COLUMNA ACTIVA  |  V  Visión" : "G  Columna  |  V  Visión";
        }

        private void OnPlan(OperatorPlanEvent value)
        {
            int id = value.OperatorId;
            if ((uint)id >= (uint)operatorStates.Length) return;
            lastPlans[id] = value;
            RefreshOperatorState(id);
            if (plannedOrders == null || id >= plannedOrders.Length) return;
            plannedOrders[id].text = value.Following ? "Sigue al líder" : value.Holding ? "Mantiene posición"
                : OrderNumbers[Mathf.Clamp(value.Waypoints, 0, OrderNumbers.Length - 1)];
        }

        private void RefreshOperatorState(int id)
        {
            OperatorPlanEvent value = lastPlans[id];
            Operator op = squad[id];
            if (op == null) return;
            var health = op.Vitality;
            if (health != null && !health.IsAlive) operatorStates[id].text = "FUERA DE COMBATE";
            else if (interacting[id]) operatorStates[id].text = "USANDO OBJETO";
            else if (health != null && health.Remaining < 30f) operatorStates[id].text = "HERIDO · BUSCA COBERTURA";
            else if (value.Holding) operatorStates[id].text = "ESPERANDO AQUÍ";
            else if (value.Following) operatorStates[id].text = "EN FILA · SIGUE AL LÍDER";
            else if (value.Waypoints > 0)
            {
                string format = value.Stance == OperatorStance.Crouch ? "AGACHADO · {0:0} PARADAS"
                    : value.Stance == OperatorStance.Run ? "CORRIENDO · {0:0} PARADAS" : "CAMINANDO · {0:0} PARADAS";
                operatorStates[id].SetText(format, value.Waypoints);
            }
            else operatorStates[id].text = value.Stance == OperatorStance.Crouch ? "AGACHADO · OCULTO" : "LISTO";
        }

        private static string[] BuildOrderNumbers()
        {
            var result = new string[17];
            result[0] = "Sin órdenes";
            result[1] = "1";
            for (int i = 2; i < result.Length; i++) result[i] = result[i - 1] + "  ›  " + i;
            return result;
        }

        private void OnDrag(SelectionDragEvent value)
        {
            dragBox.gameObject.SetActive(value.Visible);
            if (!value.Visible) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, value.ScreenRect.min, null, out Vector2 min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, value.ScreenRect.max, null, out Vector2 max);
            dragBox.anchoredPosition=min;
            dragBox.sizeDelta=max-min;
        }
    }
}
