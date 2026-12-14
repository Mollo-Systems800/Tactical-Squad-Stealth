using BlackoutProtocol.Interaction;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using BlackoutProtocol.Core;
using BlackoutProtocol.Combat;
using UnityEngine;

namespace BlackoutProtocol.UI
{
    [DisallowMultipleComponent]
    public sealed class MissionGameplayBindings : MonoBehaviour
    {
        [SerializeField] private TrainingObjectiveTarget[] primaries;
        [SerializeField] private Door[] doors;
        [SerializeField] private SecurityTerminal[] terminals;
        [SerializeField] private AlarmDevice alarm;
        [SerializeField] private AccessCard card;
        [SerializeField] private DetectionMeter[] guardMeters;
        [SerializeField] private DetectionIndicator[] indicators;
        [SerializeField] private VisionConeOverlay[] overlays;

        internal void ConfigureDifficulty(DifficultyProfile profile)
        {
            foreach (VisionSensor sensor in GetComponentsInChildren<VisionSensor>(true)) sensor.ConfigureDifficulty(profile);
            foreach (DetectionMeter meter in GetComponentsInChildren<DetectionMeter>(true)) meter.ConfigureDifficulty(profile);
            foreach (HearingSensor sensor in GetComponentsInChildren<HearingSensor>(true)) sensor.ConfigureDifficulty(profile);
            foreach (GuardHitscan gun in GetComponentsInChildren<GuardHitscan>(true)) gun.ConfigureDifficulty(profile);
        }

        internal void Bind(SandboxObjectives objectives, MissionManager mission, ObjectivesHud objectiveHud,
            CombatHud combatHud, ThreatEdgeHud edgeHud, VisionOverlayController visionHud)
        {
            foreach (TrainingObjectiveTarget primary in primaries) primary.BindObjectives(objectives);
            if (doors != null) foreach (Door door in doors) if (door != null) door.BindObjectives(objectives);
            if (terminals != null) foreach (SecurityTerminal terminal in terminals) if (terminal != null) terminal.BindObjectives(objectives);
            mission.BindSecurity(alarm);
            objectiveHud.BindSecurity(alarm, card);
            combatHud.BindGuards(guardMeters);
            edgeHud.BindObservers(indicators);
            visionHud.BindOverlays(overlays);
        }
    }
}
