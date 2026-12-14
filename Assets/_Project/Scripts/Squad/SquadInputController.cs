using BlackoutProtocol.Core;
using BlackoutProtocol.Combat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BlackoutProtocol.Squad
{
    public readonly struct SquadInputFrame
    {
        public readonly Vector2 Pointer;
        public readonly bool Pressed, Released, Move, Cycle, SelectAll, Additive;
        public readonly bool Run, Pause, Crouch, Hold, Column, VisionOverlay;
        public readonly int Slot;
        public readonly bool FocusFire, FireRule, Reload;
        public readonly InteractionMode Interaction;
        public SquadInputFrame(Vector2 pointer, bool pressed = false, bool released = false, bool move = false,
            int slot = -1, bool cycle = false, bool selectAll = false, bool additive = false,
            bool run = false, bool pause = false, bool crouch = false, bool hold = false, bool column = false, bool visionOverlay = false,
            InteractionMode interaction = InteractionMode.Default, bool focusFire = false, bool fireRule = false, bool reload = false)
        {
            Pointer=pointer; Pressed=pressed; Released=released; Move=move; Slot=slot;
            Cycle=cycle; SelectAll=selectAll; Additive=additive; Run=run; Pause=pause; Crouch=crouch; Hold=hold; Column=column;
            VisionOverlay=visionOverlay;
            Interaction=interaction;
            FocusFire=focusFire; FireRule=fireRule; Reload=reload;
        }
    }

    [DefaultExecutionOrder(100)]
    public sealed class SquadInputController : MonoBehaviour
    {
        [SerializeField] private SquadManager squad;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private LayerMask operatorMask = 1<<9;
        [SerializeField] private LayerMask groundMask = 1<<8;
        [SerializeField] private LayerMask interactionMask = 1<<10;
        [SerializeField] private LayerMask takedownMask = 1<<11;
        private InputActionAsset ownedActions;
        private InputActionMap gameplay;
        private InputAction point, select, move, first, second, third, cycle, all, additive;
        private InputAction run, pause, crouch, hold, column, visionOverlay, debugOverlay, breach, keycard, lockpick;
        private InputAction focusFire, fireRule, reload;
        private InputAction radialToggle, radialCancel, objectives;
        private readonly InputAction[] radialKeys = new InputAction[8];
        [SerializeField] private MonoBehaviour radialView;
        private ITacticalRadial radial;
        private SquadInputFrame pendingOrder;
        private bool pendingRight, heldRadial;
        private double rightPressedAt;
        private Vector2 pressPosition;
        private bool validPress, dragging, appendGesture, focused = true;

        private void Awake()
        {
            if (squad == null || inputActions == null) { Debug.LogError("Squad input is not configured.", this); enabled=false; return; }
            ownedActions = Instantiate(inputActions);
            gameplay = ownedActions.FindActionMap("Gameplay", true);
            point = gameplay.FindAction("Point", true); select = gameplay.FindAction("Select", true);
            move = gameplay.FindAction("Move", true); first = gameplay.FindAction("Select1", true);
            second = gameplay.FindAction("Select2", true); third = gameplay.FindAction("Select3", true);
            cycle = gameplay.FindAction("Cycle", true); all = gameplay.FindAction("SelectAll", true);
            additive = gameplay.FindAction("AdditiveSelection", true);
            run = gameplay.FindAction("RunModifier", true); pause = gameplay.FindAction("Pause", true);
            crouch = gameplay.FindAction("Crouch", true); hold = gameplay.FindAction("Hold", true);
            column = gameplay.FindAction("Column", true);
            visionOverlay = gameplay.FindAction("VisionOverlay");
            debugOverlay = gameplay.FindAction("DebugOverlay");
            breach = gameplay.FindAction("BreachModifier");
            keycard = gameplay.FindAction("KeycardModifier");
            lockpick = gameplay.FindAction("LockpickModifier");
            focusFire = gameplay.FindAction("FocusFireModifier");
            fireRule = gameplay.FindAction("FireRule");
            reload = gameplay.FindAction("ReloadWeapon");
            radial = radialView as ITacticalRadial;
            radialToggle = gameplay.FindAction("RadialMenu");
            radialCancel = gameplay.FindAction("CloseRadial");
            objectives = gameplay.FindAction("Objectives");
            radialKeys[0] = first;
            radialKeys[1] = second;
            radialKeys[2] = third;
            for (int i = 3; i < radialKeys.Length; i++) radialKeys[i] = gameplay.FindAction("Radial" + (i + 1));
        }

        private void OnEnable() => gameplay?.Enable();
        private void OnDisable()
        {
            gameplay?.Disable(); validPress=dragging=false;
            ResetRadial();
            EventBus.Publish(new SelectionDragEvent(default, false));
        }
        private void OnDestroy() { if (ownedActions != null) Destroy(ownedActions); }
        private void OnApplicationFocus(bool value)
        {
            focused=value;
            if (!value) { validPress=dragging=false; ResetRadial(); EventBus.Publish(new SelectionDragEvent(default, false)); }
        }

        private void Update()
        {
            if (!focused || ownedActions == null) return;
            if (debugOverlay != null && debugOverlay.WasPressedThisFrame()) EventBus.RequestDebugOverlayToggle();
            int slot = first.WasPressedThisFrame() ? 0 : second.WasPressedThisFrame() ? 1 : third.WasPressedThisFrame() ? 2 : -1;
            InteractionMode interaction = breach != null && breach.IsPressed() ? InteractionMode.Breach
                : keycard != null && keycard.IsPressed() ? InteractionMode.Keycard
                : lockpick != null && lockpick.IsPressed() ? InteractionMode.Lockpick
                : run.IsPressed() ? InteractionMode.Fast : InteractionMode.Default;
            Vector2 pointer = point.ReadValue<Vector2>();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (objectives != null && objectives.WasPressedThisFrame()) EventBus.RequestObjectivesToggle();
            bool movingClick = move.WasPressedThisFrame();
            if (radial != null)
            {
                if (ProcessRadial(pointer, overUi, interaction)) return;
                movingClick = false;
            }
            var frame = new SquadInputFrame(pointer, select.WasPressedThisFrame(), select.WasReleasedThisFrame(),
                movingClick, slot, cycle.WasPressedThisFrame(), all.WasPressedThisFrame(), additive.IsPressed(),
                run.IsPressed(), pause.WasPressedThisFrame(), crouch.WasPressedThisFrame(), hold.WasPressedThisFrame(),
                column.WasPressedThisFrame(), visionOverlay != null && visionOverlay.WasPressedThisFrame(), interaction,
                focusFire != null && focusFire.IsPressed(), fireRule != null && fireRule.WasPressedThisFrame(),
                reload != null && reload.WasPressedThisFrame());
            ProcessFrame(frame, overUi);
        }

        private bool ProcessRadial(Vector2 pointer, bool overUi, InteractionMode mode)
        {
            if (squad.IsDefeated) { ResetRadial(); return true; }
            bool toggle = radialToggle != null && radialToggle.WasPressedThisFrame();
            if (radial.IsOpen)
            {
                if (pause.WasPressedThisFrame()) squad.Pause.Toggle();
                if (toggle || (radialCancel != null && radialCancel.WasPressedThisFrame())) ResetRadial();
                else if (heldRadial && move.WasReleasedThisFrame())
                {
                    heldRadial = false;
                    radial.ChooseAt(pointer);
                }
                else
                    for (int i = 0; i < radialKeys.Length; i++)
                        if (radialKeys[i] != null && radialKeys[i].WasPressedThisFrame()) { radial.Choose(i); break; }
                return true;
            }
            if (toggle && !overUi && radial.Open(pointer, additive.IsPressed()))
            {
                pendingRight = heldRadial = validPress = dragging = false;
                EventBus.Publish(new SelectionDragEvent(default, false));
                return true;
            }
            if (move.WasPressedThisFrame() && !overUi)
            {
                pendingRight = true;
                heldRadial = false;
                rightPressedAt = Time.unscaledTimeAsDouble;
                pendingOrder = new SquadInputFrame(pointer, move: true, additive: additive.IsPressed(),
                    run: run.IsPressed(), interaction: mode);
            }
            if (pendingRight && move.WasReleasedThisFrame())
            {
                pendingRight = false;
                InteractionMode resolvedMode = mode != InteractionMode.Default ? mode : pendingOrder.Interaction;
                pendingOrder = new SquadInputFrame(pendingOrder.Pointer, move: true,
                    additive: pendingOrder.Additive, run: pendingOrder.Run, interaction: resolvedMode);
                ProcessFrame(pendingOrder, false);
            }
            else if (pendingRight && move.IsPressed() && mode == InteractionMode.Default
                && pendingOrder.Interaction == InteractionMode.Default
                && Time.unscaledTimeAsDouble - rightPressedAt >= 0.28d)
            {
                pendingRight = validPress = dragging = false;
                heldRadial = radial.Open(pendingOrder.Pointer, pendingOrder.Additive);
                EventBus.Publish(new SelectionDragEvent(default, false));
                return heldRadial;
            }
            return false;
        }

        private void ResetRadial()
        {
            pendingRight = heldRadial = false;
            radial?.Close();
        }

        // Independent of device polling so replay/tests can exercise the real input routing.
        public void ProcessFrame(in SquadInputFrame frame, bool overUi)
        {
            if (squad == null || !squad.isActiveAndEnabled || squad.IsDefeated) return;
            if (frame.SelectAll) squad.SelectAll();
            else if (frame.Slot >= 0) { if (frame.Additive) squad.Toggle(frame.Slot); else squad.SelectSingle(frame.Slot); }
            else if (frame.Cycle) squad.Cycle();

            if (frame.FireRule || frame.Reload)
                for (int i = 0; i < squad.Count; i++)
                    if ((squad.SelectedMask & (1 << i)) != 0)
                    {
                        if (frame.FireRule) squad[i].ToggleFireRule();
                        if (frame.Reload) squad[i].RequestReload();
                    }
            if (frame.Pressed)
            {
                validPress = !overUi && !frame.FocusFire;
                pressPosition = frame.Pointer;
                dragging = false;
                appendGesture = frame.Additive;
                if (!overUi && frame.FocusFire) FocusAt(frame.Pointer, frame.Additive);
            }
            if (validPress && !dragging && (frame.Pointer-pressPosition).sqrMagnitude > 36f) dragging=true;
            Rect rect = Rect.MinMaxRect(Mathf.Min(pressPosition.x,frame.Pointer.x), Mathf.Min(pressPosition.y,frame.Pointer.y),
                Mathf.Max(pressPosition.x,frame.Pointer.x), Mathf.Max(pressPosition.y,frame.Pointer.y));
            if (validPress && dragging) EventBus.Publish(new SelectionDragEvent(rect, true));
            if (frame.Released && validPress)
            {
                if (dragging) squad.SelectScreenRect(rect, appendGesture);
                else SelectAt(frame.Pointer, appendGesture);
                validPress=dragging=false;
                EventBus.Publish(new SelectionDragEvent(default, false));
            }
            if (frame.Pause && squad.Pause != null) squad.Pause.Toggle();
            if (frame.VisionOverlay) EventBus.RequestVisionOverlayToggle();
            if (frame.Column) squad.ToggleColumn();
            if (frame.Crouch) squad.ToggleCrouchSelection();
            if (frame.Hold) { squad.HoldSelection(); return; }
            if (frame.Move && !overUi)
            {
                Ray ray = squad.ViewCamera.ScreenPointToRay(frame.Pointer);
                if (Physics.Raycast(ray, out RaycastHit hit, 250f, groundMask | interactionMask | takedownMask | (1 << 2), QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.gameObject.layer == 2 && hit.collider.TryGetComponent(out CoverPoint cover))
                    {
                        squad.TakeCoverWithPrimary(cover, frame.Additive);
                    }
                    else if (((interactionMask | takedownMask) & (1 << hit.collider.gameObject.layer)) != 0)
                    {
                        var target = hit.collider.GetComponentInParent<InteractionTarget>();
                        squad.InteractSelection(target, frame.Additive, frame.Interaction);
                    }
                    else squad.MoveSelection(hit.point, frame.Additive, frame.Run);
                }
                else EventBus.Publish(new OperatorMoveEvent(-1, default, MovementPhase.Rejected, MoveFailure.InvalidPoint));
            }
        }

        private void FocusAt(Vector2 screenPoint, bool enqueue)
        {
            Ray ray = squad.ViewCamera.ScreenPointToRay(screenPoint);
            if (!Physics.Raycast(ray, out RaycastHit hit, 250f, groundMask | interactionMask | takedownMask, QueryTriggerInteraction.Ignore)
                || (takedownMask & (1 << hit.collider.gameObject.layer)) == 0
                || !hit.collider.TryGetComponent(out Health target)) return;
            squad.FocusSelection(target, enqueue);
        }

        private void SelectAt(Vector2 screenPoint, bool append)
        {
            Ray ray = squad.ViewCamera.ScreenPointToRay(screenPoint);
            if (Physics.Raycast(ray, out RaycastHit hit, 250f, operatorMask, QueryTriggerInteraction.Ignore)
                && hit.collider.TryGetComponent(out Operator op))
            {
                for (int i = 0; i < squad.Count; i++)
                    if (squad[i] == op) { if (append) squad.Toggle(i); else squad.SelectSingle(i); return; }
            }
            if (!append) squad.ClearSelection();
        }
    }
}
