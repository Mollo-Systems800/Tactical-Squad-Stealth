using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using TMPro;
using UnityEngine;

namespace BlackoutProtocol.UI
{
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private AlertManager alert;
        [SerializeField] private SquadManager squad;
        [SerializeField] private TMP_Text alertText;
        [SerializeField] private TMP_Text alertTimer;
        private int shownAlertSeconds = -2;
        [SerializeField] private TMP_Text debugAlert;
        [SerializeField] private GameObject defeat, debug;
        [SerializeField] private DetectionMeter[] guards;
        [SerializeField] private TMP_Text[] guardStates, guardValues, healthValues;
        [SerializeField] private TMP_Text[] ammoValues;
        private IGuardStateSource[] stateSources;
        private readonly int[] shownAmmo = { -1, -1, -1 };
        private readonly int[] shownReserve = { -1, -1, -1 };
        private readonly int[] shownFireMode = { -1, -1, -1 };
        private double nextRefresh;

        public void BindGuards(DetectionMeter[] meters) => guards = meters;

        private void Awake()
        {
            stateSources = new IGuardStateSource[guards.Length];
            for (int i = 0; i < guards.Length; i++)
                stateSources[i] = guards[i].GetComponent<IGuardStateSource>();
        }

        private void OnEnable()
        {
            EventBus.AlertChanged += OnAlert;
            EventBus.DamageApplied += OnDamage;
            EventBus.SquadDefeated += OnDefeat;
            EventBus.DebugOverlayToggleRequested += ToggleDebug;
            for (int i = 0; i < squad.Count; i++) RefreshHealth(i);
            SetAlert(alert.Level, alert.IsLocked);
            if (defeat != null) defeat.SetActive(squad.IsDefeated);
        }

        private void OnDisable()
        {
            EventBus.AlertChanged -= OnAlert;
            EventBus.DamageApplied -= OnDamage;
            EventBus.SquadDefeated -= OnDefeat;
            EventBus.DebugOverlayToggleRequested -= ToggleDebug;
        }

        private void Start()
        {
            for (int i = 0; i < squad.Count; i++) RefreshHealth(i);
        }

        private void Update()
        {
            double now = Time.unscaledTimeAsDouble;
            if (now < nextRefresh) return;
            nextRefresh = now + 0.12;
            RefreshAmmo();
            if (alertTimer != null)
            {
                int seconds = alert.IsLocked ? -1 : Mathf.CeilToInt(alert.Remaining);
                if (seconds != shownAlertSeconds)
                {
                    shownAlertSeconds = seconds;
                    if (seconds < 0) alertTimer.text = "ALARMA FIJADA";
                    else if (seconds == 0) alertTimer.text = "";
                    else alertTimer.SetText("DESCENSO EN {0:0} s", seconds);
                }
            }
            if (!debug.activeSelf) return;
            if (alert.IsLocked) debugAlert.text = "ALERTA 3  ·  ALARMA";
            else debugAlert.SetText("ALERTA {0:0}  ·  {1:0} s", (int)alert.Level, alert.Remaining);
            for (int i = 0; i < guards.Length && i < guardStates.Length && i < guardValues.Length; i++)
            {
                if (guards[i] == null) continue;
                var source = stateSources[i];
                guardStates[i].text = source.IsNeutralized ? "Neutralizado" : source.State switch
                {
                    GuardState.Suspicion => "Sospecha",
                    GuardState.Search => "Búsqueda",
                    GuardState.Combat => "Combate",
                    _ => "Patrulla"
                };
                guardValues[i].SetText("{0:0} %", guards[i].Presentation.Value);
            }
        }

        private void RefreshAmmo()
        {
            if (ammoValues == null) return;
            for (int i = 0; i < ammoValues.Length && i < squad.Count; i++)
            {
                Operator op = squad[i];
                var weapon = op == null ? null : op.Weapon;
                if (weapon == null) continue;
                int mode = (op.FireAtWill ? 1 : 0) + (weapon.IsReloading ? 2 : 0);
                if (shownAmmo[i] == weapon.Magazine && shownReserve[i] == weapon.Reserve && shownFireMode[i] == mode) continue;
                shownAmmo[i] = weapon.Magazine;
                shownReserve[i] = weapon.Reserve;
                shownFireMode[i] = mode;
                string format = mode switch
                {
                    0 => "{0:0}/{1:0}  ·  ALTO FUEGO",
                    1 => "{0:0}/{1:0}  ·  FUEGO LIBRE",
                    _ => "{0:0}/{1:0}  ·  RECARGA"
                };
                ammoValues[i].SetText(format, weapon.Magazine, weapon.Reserve);
            }
        }

        private void ToggleDebug()
        {
            debug.SetActive(!debug.activeSelf);
            nextRefresh = 0d;
        }

        private void OnAlert(AlertChangedEvent value) => SetAlert(value.Current, value.Locked);
        private void SetAlert(AlertLevel level, bool locked)
        {
            alertText.text = locked ? "3  ALARMA" : level switch
            {
                AlertLevel.Suspicion => "?  1  SOSPECHA",
                AlertLevel.Search => "+  2  BÚSQUEDA",
                AlertLevel.Combat => "!  3  COMBATE",
                _ => "0  INFILTRACIÓN"
            };
            alertText.color = level switch
            {
                AlertLevel.Suspicion => new Color32(255, 220, 120, 255),
                AlertLevel.Search => new Color32(255, 163, 80, 255),
                AlertLevel.Combat => new Color32(255, 110, 110, 255),
                _ => new Color32(155, 228, 182, 255)
            };
        }

        private void OnDamage(DamageEvent value)
        {
            for (int i = 0; i < squad.Count; i++)
                if (squad[i] != null && squad[i].gameObject == value.Target) RefreshHealth(i);
        }

        private void RefreshHealth(int slot)
        {
            var health = squad[slot].Vitality;
            if (health == null) return;
            if (!health.IsAlive) healthValues[slot].text = "KIA";
            else healthValues[slot].SetText("{0:0} / {1:0} PV", health.Remaining, health.Maximum);
        }

        private void OnDefeat(SquadDefeatedEvent value)
        {
            if (defeat != null && value.Squad == squad.gameObject) defeat.SetActive(true);
        }
    }
}
