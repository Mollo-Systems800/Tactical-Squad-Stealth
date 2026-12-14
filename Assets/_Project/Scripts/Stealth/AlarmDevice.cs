using System.Collections.Generic;
using BlackoutProtocol.Core;
using UnityEngine;

namespace BlackoutProtocol.Stealth
{
    [DisallowMultipleComponent]
    public sealed class AlarmDevice : MonoBehaviour
    {
        private static readonly List<AlarmDevice> Devices = new List<AlarmDevice>(8);
        [SerializeField] private Transform approach;
        private Component user;
        public static int Count => Devices.Count;
        public static AlarmDevice At(int index) => Devices[index];
        public Vector3 ApproachPosition => approach != null ? approach.position : transform.position;
        public bool IsDisabled { get; private set; }
        public bool IsActivated { get; private set; }
        public bool CanDisable => isActiveAndEnabled && !IsDisabled && !IsActivated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDevices() => Devices.Clear();

        private void OnEnable() => Devices.Add(this);
        private void OnDisable() { Devices.Remove(this); user = null; }

        public bool IsAvailable(Component guard) => CanDisable && (user == null || user == guard);

        public bool TryReserve(Component guard)
        {
            if (guard == null || !IsAvailable(guard)) return false;
            user = guard;
            return true;
        }

        public void Release(Component guard) { if (user == guard) user = null; }

        public bool Activate(Component guard)
        {
            if (guard == null || user != guard || !CanDisable || Time.timeScale <= 0f
                || (guard.transform.position - ApproachPosition).sqrMagnitude > 0.45f * 0.45f) return false;
            IsActivated = true;
            user = null;
            EventBus.Publish(new AlertStimulus(AlertCause.Alarm, transform.position));
            return true;
        }

        public void DisableAlarm()
        {
            if (!CanDisable) return;
            IsDisabled = true;
            user = null;
        }
    }
}
