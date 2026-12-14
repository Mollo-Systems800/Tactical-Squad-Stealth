using BlackoutProtocol.Combat;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Squad;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    public sealed class TacticalRadial : MonoBehaviour, ITacticalRadial
    {
        private enum Order : byte
        {
            Walk, Run, Crouch, Hold, Cover, Interact, Focus, Mark, FireRule, Reload, Close
        }

        private struct Entry
        {
            public Order Order;
            public InteractionMode Mode;
        }

        [SerializeField] private SquadManager squad;
        [SerializeField] private RectTransform wheel;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private TMP_Text markedLabel;
        private readonly Entry[] entries = new Entry[8];
        private readonly Button[] buttons = new Button[8];
        private readonly RadialWedge[] wedges = new RadialWedge[8];
        private readonly TMP_Text[] labels = new TMP_Text[8];
        private RectTransform canvasRect;
        private Camera uiCamera;
        private CoverPoint clickedCover;
        private InteractionTarget target;
        private Health enemy, marked;
        private Vector3 point;
        private int count;
        private bool append;
        public bool IsOpen => wheel != null && wheel.gameObject.activeSelf;
        public int SectorCount => count;

        private void Awake()
        {
            canvasRect = (RectTransform)wheel.parent;
            Canvas canvas = wheel.GetComponentInParent<Canvas>(true);
            uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                var item = new GameObject("Sector " + (i + 1), typeof(RectTransform), typeof(CanvasRenderer), typeof(RadialWedge), typeof(Button));
                var rect = (RectTransform)item.transform;
                rect.SetParent(wheel, false);
                rect.sizeDelta = Vector2.one * (2f * RadialWedge.Outer);
                RadialWedge wedge = item.GetComponent<RadialWedge>();
                wedge.color = new Color32(30, 60, 77, 248);
                Button button = item.GetComponent<Button>();
                button.targetGraphic = wedge;
                var colors = button.colors;
                colors.highlightedColor = new Color32(125, 225, 218, 255);
                colors.pressedColor = new Color32(95, 184, 180, 255);
                colors.disabledColor = new Color32(100, 105, 113, 170);
                button.colors = colors;
                var navigation = button.navigation;
                navigation.mode = Navigation.Mode.None;
                button.navigation = navigation;
                button.onClick.AddListener(() => Choose(index));

                var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                label.transform.SetParent(rect, false);
                label.rectTransform.sizeDelta = new Vector2(106f, 56f);
                label.font = font;
                label.fontSize = 14f;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                wedges[i] = wedge;
                buttons[i] = button;
                labels[i] = label;
            }
            Close();
        }

        private void OnDisable()
        {
            Close();
            marked = null;
            if (markedLabel != null) markedLabel.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (IsOpen && (squad.IsDefeated || squad.PrimarySlot < 0)) Close();
            if (markedLabel == null || !markedLabel.gameObject.activeSelf) return;
            if (marked == null || !marked.IsAlive)
            {
                marked = null;
                markedLabel.gameObject.SetActive(false);
                return;
            }
            markedLabel.transform.position = marked.transform.position + Vector3.up * 2.55f;
        }

        public bool Open(Vector2 screenPoint, bool enqueue)
        {
            if (!isActiveAndEnabled || squad.IsDefeated || squad.PrimarySlot < 0) return false;
            Ray ray = squad.ViewCamera.ScreenPointToRay(screenPoint);
            const int contextLayers = (1 << 2) | (1 << 8) | (1 << 10) | (1 << 11);
            if (!Physics.Raycast(ray, out RaycastHit hit, 250f, contextLayers, QueryTriggerInteraction.Ignore)) return false;

            append = enqueue;
            point = hit.point;
            target = hit.collider.GetComponentInParent<InteractionTarget>();
            enemy = hit.collider.gameObject.layer == 11 ? hit.collider.GetComponentInParent<Health>() : null;
            clickedCover = hit.collider.GetComponentInParent<CoverPoint>();
            count = 0;
            Operator op = squad[squad.PrimarySlot];

            if (target is Door)
            {
                AddInteraction("Silenciosa", InteractionMode.Quiet, op);
                AddInteraction("Rápida", InteractionMode.Fast, op);
                AddInteraction("Brechar", InteractionMode.Breach, op);
                AddInteraction("Ganzúa", InteractionMode.Lockpick, op);
                AddInteraction("Tarjeta", InteractionMode.Keycard, op);
                Add(Order.Hold, "Mantener");
                Add(Order.Close, "Cerrar");
            }
            else if (target is TakedownTarget || enemy != null)
            {
                AddInteraction("No letal", InteractionMode.NonLethal, op);
                AddInteraction("Letal", InteractionMode.Lethal, op);
                Add(Order.Focus, "Disparar", enemy != null && enemy.IsAlive);
                Add(Order.Mark, "Marcar", enemy != null && enemy.IsAlive);
                Add(Order.FireRule, "Reglas fuego");
                Add(Order.Hold, "Mantener");
            }
            else if (target != null)
            {
                string name = target is SecurityTerminal ? "Hackear" : target is AccessCard ? "Recoger" : "Interactuar";
                AddInteraction(name, InteractionMode.Default, op);
                Add(Order.Hold, "Mantener");
                Add(Order.Crouch, "Sigilo");
                Add(Order.Reload, "Recargar");
                Add(Order.FireRule, "Reglas fuego");
                Add(Order.Close, "Cerrar");
            }
            else
            {
                Add(Order.Walk, "Caminar");
                Add(Order.Run, "Correr");
                Add(Order.Crouch, "Sigilo");
                Add(Order.Hold, "Mantener");
                Add(Order.Cover, "Cobertura", CoverPoint.Count > 0);
                Add(Order.Reload, "Recargar");
                Add(Order.FireRule, "Reglas fuego");
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, uiCamera, out Vector2 local);
            Rect bounds = canvasRect.rect;
            float edge = RadialWedge.Outer + 4f;
            wheel.anchoredPosition = new Vector2(ClampAxis(local.x, bounds.xMin, bounds.xMax, edge),
                ClampAxis(local.y, bounds.yMin, bounds.yMax, edge));
            float size = 360f / count;
            for (int i = 0; i < buttons.Length; i++)
            {
                bool show = i < count;
                buttons[i].gameObject.SetActive(show);
                if (!show) continue;
                float angle = size * i;
                wedges[i].SetSector(angle, size);
                labels[i].rectTransform.anchoredPosition = RadialWedge.Direction(angle) * 102f;
            }
            wheel.gameObject.SetActive(true);
            return true;
        }

        private static float ClampAxis(float value, float min, float max, float edge)
            => max - min > edge * 2f ? Mathf.Clamp(value, min + edge, max - edge) : (min + max) * 0.5f;

        private void AddInteraction(string label, InteractionMode mode, Operator op)
        {
            bool allowed = target != null && target.CanInteract(op, target.ResolveMode(mode));
            if (allowed && target is TakedownTarget) allowed = target.CanPlanFrom(op.transform.position) || append;
            Add(Order.Interact, label, allowed, mode);
        }

        private void Add(Order order, string label, bool available = true, InteractionMode mode = InteractionMode.Default)
        {
            entries[count] = new Entry { Order = order, Mode = mode };
            buttons[count].interactable = available;
            labels[count].text = (count + 1) + "\n" + label;
            labels[count].color = available ? Color.white : new Color32(172, 179, 190, 255);
            count++;
        }

        public void ChooseAt(Vector2 screenPoint)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(wheel, screenPoint, uiCamera, out Vector2 local))
            { Close(); return; }
            int index = RadialWedge.SectorAt(local, count);
            if (index < 0 || !buttons[index].interactable) Close();
            else Choose(index);
        }

        public void Choose(int index)
        {
            if (!IsOpen || (uint)index >= (uint)count || !buttons[index].interactable) return;
            Entry entry = entries[index];
            if (!squad.IsDefeated)
                switch (entry.Order)
                {
                    case Order.Walk: squad.MoveSelection(point, append); break;
                    case Order.Run: squad.MoveSelection(point, append, run: true); break;
                    case Order.Crouch: squad.ToggleCrouchSelection(); break;
                    case Order.Hold: squad.HoldSelection(); break;
                    case Order.Cover: squad.TakeCoverWithPrimary(clickedCover != null ? clickedCover : ClosestCover(), append); break;
                    case Order.Interact: squad.InteractSelection(target, append, entry.Mode); break;
                    case Order.Focus: if (enemy != null) squad.FocusSelection(enemy, append); break;
                    case Order.Mark: SetMarked(enemy); break;
                    case Order.Reload: ForSelected(false); break;
                    case Order.FireRule: ForSelected(true); break;
                }
            Close();
        }

        private CoverPoint ClosestCover()
        {
            int slot = squad.PrimarySlot;
            if (slot < 0) return null;
            CoverPoint best = null;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < CoverPoint.Count; i++)
            {
                CoverPoint candidate = CoverPoint.At(i);
                float next = (candidate.Position - point).sqrMagnitude;
                if (next >= distance || !candidate.IsAvailable(squad[slot])) continue;
                best = candidate;
                distance = next;
            }
            return best;
        }

        private void SetMarked(Health guard)
        {
            if (markedLabel == null || guard == null || !guard.IsAlive) return;
            marked = marked == guard ? null : guard;
            markedLabel.gameObject.SetActive(marked != null);
        }

        private void ForSelected(bool changeRule)
        {
            for (int i = 0; i < squad.Count; i++)
                if (squad.IsSelected(i))
                {
                    if (changeRule) squad[i].ToggleFireRule();
                    else squad[i].RequestReload();
                }
        }

        public void Close()
        {
            if (wheel != null) wheel.gameObject.SetActive(false);
            target = null;
            enemy = null;
            clickedCover = null;
            count = 0;
        }
    }
}
