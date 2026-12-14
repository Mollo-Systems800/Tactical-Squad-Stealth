using BlackoutProtocol.Stealth;
using UnityEngine;
using UnityEngine.AI;

namespace BlackoutProtocol.AI
{
    public sealed partial class GuardController
    {
        private readonly Vector3[] alarmCorners = new Vector3[64];
        private AlarmDevice alarmTarget;
        private double nextAlarmSearch;

        private bool TryActivateAlarm(float dt, double now)
        {
            if (alarmTarget != null)
            {
                if (!alarmTarget.IsAvailable(this)) { ReleaseAlarm(); Stop(); moving = false; return false; }
                if ((transform.position - alarmTarget.ApproachPosition).sqrMagnitude <= 0.45f * 0.45f)
                {
                    alarmTarget.Activate(this);
                    ReleaseAlarm();
                    Stop();
                    moving = false;
                    return true;
                }
                if (moving && TrackTravel(dt) == TravelResult.Running) return true;
                ReleaseAlarm();
                Stop();
                moving = false;
                nextAlarmSearch = now + 1d;
                return false;
            }

            if (!CanNavigate || now - enteredAt < 1.5d || now < nextAlarmSearch) return false;
            nextAlarmSearch = now + 1d;
            AlarmDevice best = null;
            float bestDistance = float.PositiveInfinity;
            Vector3 bestDestination = default;
            for (int i = 0; i < AlarmDevice.Count; i++)
            {
                AlarmDevice alarm = AlarmDevice.At(i);
                if (!alarm.IsAvailable(this)
                    || !NavMesh.SamplePosition(alarm.ApproachPosition, out NavMeshHit hit, 0.35f, QueryFilter())
                    || (hit.position - alarm.ApproachPosition).sqrMagnitude > 0.12f
                    || !Agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                int count = path.GetCornersNonAlloc(alarmCorners);
                if (count >= alarmCorners.Length) continue;
                float distance = 0f;
                for (int corner = 1; corner < count; corner++)
                    distance += Vector3.Distance(alarmCorners[corner - 1], alarmCorners[corner]);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = alarm;
                bestDestination = hit.position;
            }
            if (best == null || !best.TryReserve(this)) return false;
            ReleaseCover();
            alarmTarget = best;
            if (TravelTo(bestDestination)) return true;
            ReleaseAlarm();
            return false;
        }

        private void ReleaseAlarm()
        {
            if (alarmTarget != null) alarmTarget.Release(this);
            alarmTarget = null;
        }
    }
}
