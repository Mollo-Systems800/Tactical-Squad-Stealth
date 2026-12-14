using BlackoutProtocol.Core;
using BlackoutProtocol.Combat;
using UnityEngine;

namespace BlackoutProtocol.Squad
{
    [DefaultExecutionOrder(-200)]
    public sealed class SquadManager : MonoBehaviour
    {
        [SerializeField] private Operator[] operators;
        [SerializeField] private Camera viewCamera;
        private SquadColumn column;
        public TacticalPause Pause { get; private set; }
        public bool ColumnEnabled { get; private set; }
        public int SelectedMask { get; private set; }
        public int PrimarySlot { get; private set; } = -1;
        public int Count => operators == null ? 0 : operators.Length;
        public bool IsDefeated { get; private set; }
        public Camera ViewCamera => viewCamera;
        public Operator this[int slot] => operators[slot];
        public int SelectedCount
        {
            get { int count = 0; for (int i = 0; i < Count; i++) if ((SelectedMask & (1<<i)) != 0) count++; return count; }
        }

        private void Awake()
        {
            if (Count != 3 || viewCamera == null)
            { Debug.LogError("SquadManager requires three operators and its scene camera.", this); enabled = false; return; }
            int ids = 0;
            for (int i = 0; i < Count; i++)
            {
                if (operators[i] == null || operators[i].Profile == null || operators[i].Profile.Id != i || (ids & (1<<i)) != 0)
                { Debug.LogError("Squad roster slots must be Alpha=0, Bravo=1, Charlie=2.", this); enabled = false; return; }
                ids |= 1<<i;
            }
            Pause = GetComponent<TacticalPause>();
            column = new SquadColumn(operators);
        }

        private void Start() => SelectSingle(0);

        private void OnEnable() => EventBus.DamageApplied += OnDamage;

        private void OnDamage(DamageEvent value)
        {
            if (IsDefeated || value.Remaining > 0f) return;
            bool memberDown = false, anyAlive = false;
            for (int i = 0; i < Count; i++)
            {
                Operator op = operators[i];
                if (op == null) continue;
                memberDown |= op.gameObject == value.Target;
                anyAlive |= op.Vitality == null || op.Vitality.IsAlive;
            }
            if (!memberDown) return;
            SetSelection(SelectedMask, PrimarySlot);
            if (anyAlive) return;
            IsDefeated = true;
            if (Pause != null) Pause.SetPaused(true);
            EventBus.Publish(new SquadDefeatedEvent(gameObject));
        }
        private void LateUpdate()
        {
            if (column == null || Time.deltaTime <= 0f || Time.timeScale <= 0f) return;
            int members = column.Members;
            column.Tick(Time.deltaTime);
            if (column.Members != members) ApplyAvoidancePriorities();
        }
        public bool IsSelected(int slot) => slot >= 0 && slot < Count && (SelectedMask & (1<<slot)) != 0;

        public bool SelectSingle(int slot)
        {
            if (!Selectable(slot)) return false;
            SetSelection(1<<slot, slot); return true;
        }

        public bool Toggle(int slot)
        {
            if (!Selectable(slot)) return false;
            int mask = SelectedMask ^ (1<<slot);
            SetSelection(mask, (mask & (1<<slot)) != 0 ? slot : PrimarySlot);
            return true;
        }

        public void SelectAll()
        {
            int mask = 0;
            for (int i = 0; i < Count; i++) if (Selectable(i)) mask |= 1<<i;
            SetSelection(mask, PrimarySlot);
        }

        public void ClearSelection() => SetSelection(0, -1);

        public void Cycle()
        {
            for (int offset = 1; offset <= Count; offset++)
            {
                int slot = (PrimarySlot+offset)%Count;
                if (Selectable(slot)) { SelectSingle(slot); return; }
            }
            ClearSelection();
        }

        public void SelectScreenRect(Rect rect, bool additive)
        {
            int mask = additive ? SelectedMask : 0;
            for (int i = 0; i < Count; i++)
            {
                if (!Selectable(i)) continue;
                Vector3 point = viewCamera.WorldToScreenPoint(operators[i].transform.position+Vector3.up*0.9f);
                if (point.z > 0f && rect.Contains(new Vector2(point.x, point.y))) mask |= 1<<i;
            }
            SetSelection(mask, PrimarySlot);
        }

        public bool MoveSelection(Vector3 target, bool enqueue = false, bool run = false)
        {
            SetSelection(SelectedMask, PrimarySlot);
            int selected = SelectedCount;
            if (selected == 0)
            { EventBus.Publish(new OperatorMoveEvent(-1, target, MovementPhase.Rejected, MoveFailure.NoSelection)); return false; }
            if (ColumnEnabled && selected > 1)
            {
                int leader = PrimarySlot;
                int members = SelectedMask;
                if (!operators[leader].TryMoveTo(target, enqueue, run)) return false;
                column.Start(leader, members);
                ApplyAvoidancePriorities();
                return true;
            }
            Vector3 right = viewCamera.transform.right; right.y = 0f; right.Normalize();
            int index = 0; bool accepted = false;
            for (int i = 0; i < Count; i++)
            {
                if (!IsSelected(i) || !Selectable(i)) continue;
                // Separate arrival slots avoid three agents competing for one stopping point.
                Vector3 destination = target + right*((index-(selected-1)*0.5f)*1.1f);
                if (operators[i].TryMoveTo(destination, enqueue, run))
                {
                    accepted = true;
                    if (column.Contains(i)) StopColumn();
                }
                index++;
            }
            return accepted;
        }

        public bool TakeCoverWithPrimary(CoverPoint cover, bool enqueue)
        {
            int slot = PrimarySlot;
            if (!Selectable(slot) || !operators[slot].TryTakeCover(cover, enqueue)) return false;
            if (column.Contains(slot)) StopColumn();
            return true;
        }

        public void FocusSelection(Health target, bool enqueue)
        {
            for (int slot = 0; slot < Count; slot++)
                if (IsSelected(slot) && Selectable(slot) && operators[slot].TryFocusFire(target, enqueue) && column.Contains(slot))
                    StopColumn();
        }

        public bool InteractSelection(InteractionTarget target, bool enqueue = false, InteractionMode mode = InteractionMode.Default)
        {
            SetSelection(SelectedMask, PrimarySlot);
            int slot = PrimarySlot;
            if (!Selectable(slot))
            {
                EventBus.Publish(new OperatorInteractionEvent(-1, InteractionPhase.Rejected, 0f, InteractionFailure.NoSelection));
                return false;
            }
            if (!operators[slot].TryInteract(target, enqueue, mode)) return false;
            if (column.Contains(slot)) StopColumn();
            return true;
        }

        public void ToggleCrouchSelection()
        {
            for (int i = 0; i < Count; i++) if (IsSelected(i) && Selectable(i)) operators[i].ToggleCrouch();
        }

        public void HoldSelection()
        {
            // Holding the leader also stops and holds its followers.
            int mask = SelectedMask;
            if ((mask & column.Members) != 0)
            {
                if (column.Leader >= 0 && (mask & (1 << column.Leader)) != 0) mask |= column.Members;
                StopColumn();
            }
            for (int i = 0; i < Count; i++) if ((mask & (1 << i)) != 0 && Selectable(i)) operators[i].HoldPosition();
        }

        public void ToggleColumn()
        {
            ColumnEnabled = !ColumnEnabled;
            if (!ColumnEnabled) StopColumn();
            EventBus.Publish(new SquadColumnEvent(ColumnEnabled));
        }

        private bool Selectable(int slot) => slot >= 0 && slot < Count && operators[slot] != null && operators[slot].isActiveAndEnabled;

        private void SetSelection(int mask, int preferred)
        {
            int validated = 0;
            for (int i = 0; i < Count; i++) if ((mask & (1<<i)) != 0 && Selectable(i)) validated |= 1<<i;
            int primary = preferred >= 0 && (validated & (1<<preferred)) != 0 ? preferred : -1;
            if (primary < 0) for (int i = 0; i < Count; i++) if ((validated & (1<<i)) != 0) { primary = i; break; }
            if (SelectedMask == validated && PrimarySlot == primary) return;
            SelectedMask = validated; PrimarySlot = primary;
            for (int i = 0; i < Count; i++)
            {
                if (operators[i] == null) continue;
                bool selected = (validated & (1<<i)) != 0;
                operators[i].SetSelected(selected, PriorityFor(i));
            }
            EventBus.Publish(new SquadSelectionEvent(validated, primary));
        }

        private int PriorityFor(int slot)
        {
            if (column != null && column.Contains(slot))
            {
                if (slot == column.Leader) return 15;
                return 25 + slot * 5;
            }
            if (slot == PrimarySlot) return 45;
            return IsSelected(slot) ? 50 + slot * 5 : 70 + slot * 8;
        }

        private void ApplyAvoidancePriorities()
        {
            for (int i = 0; i < Count; i++)
                if (operators[i] != null) operators[i].SetAvoidancePriority(PriorityFor(i));
        }

        private void StopColumn()
        {
            column.Stop();
            ApplyAvoidancePriorities();
        }

        private void OnDisable()
        {
            EventBus.DamageApplied -= OnDamage;
            column?.Stop();
            ClearSelection();
        }
    }
}
