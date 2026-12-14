using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using Unity.Profiling;
using UnityEngine;

namespace BlackoutProtocol.Mission
{
    [Serializable]
    public struct PlaytestEntry
    {
        public Vector3 Center, Inward;
        public float HalfWidth;

        public bool Crossed(Vector3 previous, Vector3 current)
        {
            Vector3 from = previous - Center, to = current - Center;
            float a = Vector3.Dot(from, Inward), b = Vector3.Dot(to, Inward);
            if (!(a < 0f && b >= 0f) || b - a <= 0.0001f) return false;
            Vector3 point = Vector3.LerpUnclamped(from, to, -a / (b - a));
            Vector3 tangent = Vector3.Cross(Vector3.up, Inward);
            return Mathf.Abs(Vector3.Dot(point, tangent)) <= HalfWidth && Mathf.Abs(point.y) < 3f;
        }
    }

    [DefaultExecutionOrder(100), DisallowMultipleComponent]
    public sealed class PlaytestRecorder : MonoBehaviour
    {
        public const int Capacity = 16384;
        private static readonly ProfilerMarker TickMarker = new ProfilerMarker("Blackout.Playtest.Tick");
        [SerializeField] private MissionManager mission;
        [SerializeField] private SquadManager squad;
        [SerializeField] private SandboxObjectives objectives;
        [SerializeField] private PlaytestEntry[] entries;
        private readonly Vector3[] previous = new Vector3[3];
        private PlaytestRow[] rows;
        private PlaytestAttempt attempt;
        private Task writeTask, feedbackTask;
        private int count, dropped, entryMask, firstEntry, kiaMask;
        private float wallStart, nextPositionSample;
        private bool closed;
        public bool IsRecording => attempt != null;
        public string AttemptId => attempt?.Id;
        public Task WriteTask => writeTask;
        public Task FeedbackTask => feedbackTask;
        public int RowCount => count;
        public int Dropped => dropped;
        public int FirstEntry => firstEntry;
        public int EntryMask => entryMask;
        public string OutputDirectory => attempt?.Directory;

        public void ConfigureDifficulty(DifficultyProfile profile) => Profile = profile;
        public DifficultyProfile Profile { get; private set; }

        private void OnEnable()
        {
            if (PlaytestContext.Origin == PlaytestOrigin.Practice) return;
            rows = new PlaytestRow[Capacity];
            string tuning = Profile != null ? string.Format(CultureInfo.InvariantCulture, "v={0};d={1};r={2};h={3};a={4};hp={5}",
                Profile.Vision, Profile.Detection, Profile.Reaction, Profile.Hearing, Profile.AlertDecay, Profile.IncomingDamage) : "legacy";
            attempt = new PlaytestAttempt(PlaytestContext.OutputDirectory ?? Path.Combine(Application.persistentDataPath, "Playtests"),
                Guid.NewGuid().ToString("N"), PlaytestContext.SessionId, PlaytestContext.Participant, PlaytestContext.Origin.ToString(),
                Profile != null ? Profile.Level.ToString() : "Normal", Profile != null ? Profile.Revision : "legacy",
                Application.version, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), tuning);
            count = dropped = entryMask = kiaMask = 0;
            firstEntry = 0; closed = false;
            feedbackTask = null;
            wallStart = Time.realtimeSinceStartup; nextPositionSample = 0f;
            for (int i = 0; i < squad.Count; i++) previous[i] = squad[i].transform.position;
            writeTask = PlaytestCsv.Start(attempt);
            mission.Finished += OnFinished;
            objectives.Changed += OnObjectives;
            EventBus.AlertChanged += OnAlert;
            EventBus.DamageApplied += OnDamage;
            EventBus.OperatorMoved += OnMove;
            EventBus.OperatorInteracted += OnInteraction;
            EventBus.TacticalPauseChanged += OnPause;
        }

        private void OnDisable()
        {
            if (!IsRecording) return;
            mission.Finished -= OnFinished;
            objectives.Changed -= OnObjectives;
            EventBus.AlertChanged -= OnAlert;
            EventBus.DamageApplied -= OnDamage;
            EventBus.OperatorMoved -= OnMove;
            EventBus.OperatorInteracted -= OnInteraction;
            EventBus.TacticalPauseChanged -= OnPause;
            if (!closed) Close(default, "Interrupted");
        }

        private void Update()
        {
            if (!IsRecording || closed || Time.timeScale <= 0f) return;
            using var marker = TickMarker.Auto();
            SampleRoute(mission.Elapsed >= nextPositionSample);
            if (mission.Elapsed >= nextPositionSample) nextPositionSample = mission.Elapsed + 1f;
        }

        public void SampleRoute(bool recordPositions)
        {
            if (!IsRecording || closed) return;
            for (int i = 0; i < squad.Count; i++)
            {
                Operator op = squad[i];
                if (op == null) continue;
                Vector3 point = op.transform.position;
                if (op.Vitality.IsAlive)
                {
                    for (int gate = 0; gate < entries.Length; gate++)
                    {
                        if (!entries[gate].Crossed(previous[i], point)) continue;
                        entryMask |= 1 << gate;
                        if (firstEntry == 0) firstEntry = gate + 1;
                        Add(PlaytestEventKind.Entry, i, gate + 1, 0f, point);
                    }
                    if (recordPositions) Add(PlaytestEventKind.Position, i, (int)op.Stance, op.Vitality.Remaining, point);
                }
                previous[i] = point;
            }
        }

        private void OnAlert(AlertChangedEvent value) => Add(PlaytestEventKind.Alert, -1, (int)value.Current, (int)value.Cause, value.Position);
        private void OnMove(OperatorMoveEvent value) => Add(PlaytestEventKind.Move, value.OperatorId, (int)value.Phase, (int)value.Failure, value.Destination);
        private void OnInteraction(OperatorInteractionEvent value)
        {
            if (value.Phase != InteractionPhase.Progress)
                Add(PlaytestEventKind.Interaction, value.OperatorId, (int)value.Phase, (int)value.Failure, default);
        }
        private void OnPause(TacticalPauseEvent value)
        {
            if (value.Clock == squad.Pause) Add(PlaytestEventKind.Pause, -1, value.Paused ? 1 : 0, 0f, default);
        }
        private void OnObjectives() => Add(PlaytestEventKind.Objective, -1, PrimaryMask(), 0f, default);
        private int PrimaryMask() => (objectives.HasCompleted(TrainingObjective.Manifest) ? 1 : 0)
            | (objectives.HasCompleted(TrainingObjective.Beacon) ? 2 : 0);

        private void OnDamage(DamageEvent value)
        {
            for (int i = 0; i < squad.Count; i++)
            {
                if (squad[i] == null || squad[i].gameObject != value.Target) continue;
                Add(PlaytestEventKind.Damage, i, 0, value.Applied, squad[i].transform.position);
                RecordKia(i);
                return;
            }
        }

        private void RecordKia(int slot)
        {
            if ((kiaMask & (1 << slot)) != 0 || squad[slot].Vitality.IsAlive) return;
            kiaMask |= 1 << slot;
            Add(PlaytestEventKind.Kia, slot, 1, 0f, squad[slot].transform.position);
        }

        private void Add(PlaytestEventKind kind, int actor, int value, float extra, Vector3 position)
        {
            if (closed || !IsRecording) return;
            if (count == rows.Length) { dropped++; return; }
            rows[count++] = new PlaytestRow(mission.Elapsed, kind, actor, value, extra, position.x, position.y, position.z);
        }

        private void OnFinished(MissionResult result)
        {
            int alive = 0;
            for (int i = 0; i < squad.Count; i++) if (squad[i] != null && squad[i].Vitality.IsAlive) alive++;
            Close(result, result.Extracted > 0 ? "Extracted" : alive == 0 ? "Defeated" : "Abandoned");
        }

        private void Close(MissionResult result, string outcome)
        {
            if (closed) return;
            SampleRoute(true);
            int kia = 0;
            for (int i = 0; i < squad.Count; i++)
                if (squad[i] != null && !squad[i].Vitality.IsAlive) { RecordKia(i); kia++; }
            Add(PlaytestEventKind.Finished, -1, result.Extracted, 0f, default);
            closed = true;
            int primaries = outcome == "Interrupted" ? (PrimaryMask() == 3 ? 2 : PrimaryMask() == 0 ? 0 : 1) : result.Primaries;
            var summary = new PlaytestSummary(mission.Elapsed, Time.realtimeSinceStartup - wallStart,
                result.Extracted > 0 && primaries == 2 ? 1 : 0, (int)mission.PeakAlert, kia, primaries,
                (int)result.Secondaries, result.Extracted, entryMask, firstEntry, dropped, outcome,
                outcome == "Interrupted" ? "F" : result.Rank.ToString());
            writeTask = PlaytestCsv.Complete(writeTask, attempt, rows, count, summary);
        }

        public bool SubmitFairness(int score)
        {
            if (!closed || !IsRecording || score < 1 || score > 5 || feedbackTask != null) return false;
            feedbackTask = PlaytestCsv.Feedback(writeTask, attempt, score);
            return true;
        }

        private void OnApplicationQuit()
        {
            if (!IsRecording) return;
            if (!closed) Close(default, "Interrupted");
            try { (feedbackTask ?? writeTask)?.Wait(2000); }
            catch (AggregateException error) { Debug.LogError("Playtest CSV could not be saved. " + error.GetBaseException().Message); }
        }
    }
}
