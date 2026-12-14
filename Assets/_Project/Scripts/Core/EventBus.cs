using System;
using UnityEngine;

namespace BlackoutProtocol.Core
{
    public enum SceneTransitionPhase : byte { Started, Completed, Failed }

    public readonly struct SceneTransitionEvent
    {
        public readonly SceneSet Destination;
        public readonly SceneTransitionPhase Phase;
        public readonly string Error;

        public SceneTransitionEvent(SceneSet destination, SceneTransitionPhase phase, string error = null)
        {
            Destination = destination;
            Phase = phase;
            Error = error;
        }
    }

    // Typed events preserve struct payloads without boxing or allocations on dispatch.
    // Subscribe outside hot paths and pair each subscription with an unsubscription.
    public static class EventBus
    {
        public static event Action<NoiseEvent> NoiseEmitted;
        public static event Action<StepSoundEvent> StepSound;
        public static event Action<ShotFeedbackEvent> ShotFeedback;
        public static event Action<SceneTransitionEvent> SceneTransitioned;
        public static event Action<SquadSelectionEvent> SquadSelectionChanged;
        public static event Action<OperatorMoveEvent> OperatorMoved;
        public static event Action<OperatorInteractionEvent> OperatorInteracted;
        public static event Action<OperatorMissionActionEvent> OperatorMissionActionCompleted;
        public static event Action<SelectionDragEvent> SelectionDragged;
        public static event Action<TacticalPauseEvent> TacticalPauseChanged;
        public static event Action<OperatorPlanEvent> OperatorPlanChanged;
        public static event Action<SquadColumnEvent> SquadColumnChanged;
        public static event Action VisionOverlayToggleRequested;
        public static event Action ObjectivesToggleRequested;
        public static event Action DebugOverlayToggleRequested;
        public static event Action<DetectionChangedEvent> DetectionChanged;
        public static event Action<ObserverDetectionEvent> ObserverDetectionChanged;
        public static event Action<GuardHeardNoiseEvent> GuardHeardNoise;
        public static event Action<GuardStateChangedEvent> GuardStateChanged;
        public static event Action<GuardNeutralizedEvent> GuardNeutralized;
        public static event Action<AlertStimulus> AlertStimulated;
        public static event Action<AlertChangedEvent> AlertChanged;
        public static event Action<GuardContactEvent> GuardContact;
        public static event Action<GuardCalloutEvent> GuardCallout;
        public static event Action<DamageEvent> DamageApplied;
        public static event Action<DoorBreachEvent> DoorBreached;
        public static event Action<SquadDefeatedEvent> SquadDefeated;

        public static void Publish(in NoiseEvent value) => NoiseEmitted?.Invoke(value);
        public static void Publish(in StepSoundEvent value) => StepSound?.Invoke(value);
        public static void Publish(in ShotFeedbackEvent value) => ShotFeedback?.Invoke(value);
        public static void Publish(in SceneTransitionEvent value) => SceneTransitioned?.Invoke(value);
        public static void Publish(in SquadSelectionEvent value) => SquadSelectionChanged?.Invoke(value);
        public static void Publish(in OperatorMoveEvent value) => OperatorMoved?.Invoke(value);
        public static void Publish(in OperatorInteractionEvent value) => OperatorInteracted?.Invoke(value);
        public static void Publish(in OperatorMissionActionEvent value) => OperatorMissionActionCompleted?.Invoke(value);
        public static void Publish(in SelectionDragEvent value) => SelectionDragged?.Invoke(value);
        public static void Publish(in TacticalPauseEvent value) => TacticalPauseChanged?.Invoke(value);
        public static void Publish(in OperatorPlanEvent value) => OperatorPlanChanged?.Invoke(value);
        public static void Publish(in SquadColumnEvent value) => SquadColumnChanged?.Invoke(value);
        public static void RequestObjectivesToggle() => ObjectivesToggleRequested?.Invoke();
        public static void RequestVisionOverlayToggle() => VisionOverlayToggleRequested?.Invoke();
        public static void RequestDebugOverlayToggle() => DebugOverlayToggleRequested?.Invoke();
        public static void Publish(in DetectionChangedEvent value) => DetectionChanged?.Invoke(value);
        public static void Publish(in ObserverDetectionEvent value) => ObserverDetectionChanged?.Invoke(value);
        public static void Publish(in GuardHeardNoiseEvent value) => GuardHeardNoise?.Invoke(value);
        public static void Publish(in GuardStateChangedEvent value) => GuardStateChanged?.Invoke(value);
        public static void Publish(in GuardNeutralizedEvent value) => GuardNeutralized?.Invoke(value);
        public static void Publish(in AlertStimulus value) => AlertStimulated?.Invoke(value);
        public static void Publish(in AlertChangedEvent value) => AlertChanged?.Invoke(value);
        public static void Publish(in GuardContactEvent value) => GuardContact?.Invoke(value);
        public static void Publish(in GuardCalloutEvent value) => GuardCallout?.Invoke(value);
        public static void Publish(in DoorBreachEvent value) => DoorBreached?.Invoke(value);
        public static void Publish(in DamageEvent value) => DamageApplied?.Invoke(value);
        public static void Publish(in SquadDefeatedEvent value) => SquadDefeated?.Invoke(value);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            NoiseEmitted = null;
            StepSound = null;
            ShotFeedback = null;
            SceneTransitioned = null;
            SquadSelectionChanged = null;
            OperatorMoved = null;
            OperatorInteracted = null;
            OperatorMissionActionCompleted = null;
            SelectionDragged = null;
            TacticalPauseChanged = null;
            OperatorPlanChanged = null;
            SquadColumnChanged = null;
            VisionOverlayToggleRequested = null;
            ObjectivesToggleRequested = null;
            DebugOverlayToggleRequested = null;
            DetectionChanged = null;
            ObserverDetectionChanged = null;
            GuardHeardNoise = null;
            GuardStateChanged = null;
            GuardNeutralized = null;
            AlertStimulated = null;
            AlertChanged = null;
            GuardContact = null;
            GuardCallout = null;
            DamageApplied = null;
            DoorBreached = null;
            SquadDefeated = null;
        }
    }
}
