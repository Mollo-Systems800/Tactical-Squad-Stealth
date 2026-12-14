using UnityEngine;

namespace BlackoutProtocol.Core
{
    // Scene-scoped owner of the gameplay clock. Camera and input use unscaled time.
    [DisallowMultipleComponent]
    public sealed class TacticalPause : MonoBehaviour
    {
        private static TacticalPause owner;
        private float previousScale;
        private bool frozen;
        public bool IsPaused => owner == this;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOwner() => owner = null;

        public void Toggle() => SetPaused(!IsPaused);

        public void Freeze()
        {
            if (!IsPaused && !SetPaused(true)) return;
            frozen = true;
        }

        public bool SetPaused(bool paused)
        {
            if (paused)
            {
                if (!isActiveAndEnabled || owner != null || !(Time.timeScale > 0f)) return false;
                owner = this;
                previousScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                if (frozen || !IsPaused) return false;
                owner = null;
                Time.timeScale = previousScale;
            }
            EventBus.Publish(new TacticalPauseEvent(this, paused));
            return true;
        }

        private void OnDisable()
        {
            frozen = false;
            SetPaused(false);
        }
    }

    public readonly struct TacticalPauseEvent
    {
        public readonly TacticalPause Clock;
        public readonly bool Paused;

        public TacticalPauseEvent(TacticalPause clock, bool paused) { Clock = clock; Paused = paused; }
    }
}
