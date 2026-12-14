using System.Text;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using TMPro;
using Unity.Profiling;
using UnityEngine;

namespace BlackoutProtocol.UI
{
    [DisallowMultipleComponent]
    public sealed class MissionFeedbackHud : MonoBehaviour
    {
        private static readonly ProfilerMarker RenderMarker = new ProfilerMarker("Blackout.Presentation.Feedback");
        private const int RadioCapacity = 4;
        private const int RadioTextCapacity = 160;
        private const byte Threat = 0, Hit = 1;
        [SerializeField] private SquadManager squad;
        [SerializeField] private RectTransform hud;
        [SerializeField] private TMP_Text[] markers, radioRows;
        [SerializeField] private CanvasGroup radioPanel;

        private struct Ping
        {
            public Vector3 Point;
            public bool Confirmed;
            public byte Kind;
            public double Until;
        }

        private enum Message : byte { Spotted, Suspected, Hit, Neutralized, Alarm, Investigation, Gunfire, Evidence }
        private struct Line
        {
            public int Actor;
            public bool Camera, Direct;
            public Message Message;
            public double Until;
        }

        private readonly Line[] radio = new Line[RadioCapacity];
        private readonly StringBuilder text = new StringBuilder(RadioTextCapacity);
        private Ping[] pings;
        private RectTransform[] markerPositions;
        private int nextPing, nextLine, lineCount;
        private bool radioDirty;
        private Camera view;

        private void Awake()
        {
            pings = new Ping[markers.Length];
            markerPositions = new RectTransform[markers.Length];
            for (int i = 0; i < markers.Length; i++) markerPositions[i] = markers[i].rectTransform;
            text.Append('M', RadioTextCapacity);
            foreach (TMP_Text row in radioRows)
            {
                row.SetText(text);
                row.ForceMeshUpdate(ignoreActiveState: true);
                row.SetText(string.Empty);
            }
            text.Clear();
        }

        private void OnEnable()
        {
            view = squad.ViewCamera;
            EventBus.DetectionChanged += OnDetection;
            EventBus.ShotFeedback += OnShot;
            EventBus.AlertChanged += OnAlert;
            EventBus.GuardNeutralized += OnNeutralized;
        }

        private void OnDisable()
        {
            EventBus.DetectionChanged -= OnDetection;
            EventBus.ShotFeedback -= OnShot;
            EventBus.AlertChanged -= OnAlert;
            EventBus.GuardNeutralized -= OnNeutralized;
        }

        private int FindOperator(GameObject value)
        {
            for (int i = 0; i < squad.Count; i++)
                if (squad[i] != null && squad[i].gameObject == value) return i;
            return -1;
        }

        private void OnDetection(DetectionChangedEvent value)
        {
            if (!value.Visible || value.Stage < DetectionStage.Suspicious || value.Stage <= value.PreviousStage) return;
            int slot = FindOperator(value.Target);
            if (slot < 0) return;
            bool confirmed = value.Stage == DetectionStage.Confirmed;
            bool camera = value.Observer != null && value.Observer.TryGetComponent<SecurityCamera>(out _);
            QueuePing(squad[slot].Agent.nextPosition + Vector3.up * 2.2f, Threat, confirmed);
            PushLine(confirmed ? Message.Spotted : Message.Suspected, slot, camera, value.Evidence.DirectLight);
        }

        private void OnShot(ShotFeedbackEvent value)
        {
            if (value.Damaged == null) return;
            if (FindOperator(value.Shooter) >= 0) QueuePing(value.Point, Hit, true);
            int target = FindOperator(value.Damaged);
            if (target >= 0) PushLine(Message.Hit, target);
        }

        private void OnAlert(AlertChangedEvent value)
        {
            if (value.Locked && value.Cause == AlertCause.Alarm) { PushLine(Message.Alarm); return; }
            if (value.Current <= value.Previous || value.Cause == AlertCause.VisualContact
                || value.Cause == AlertCause.CameraContact) return;
            PushLine(value.Cause switch
            {
                AlertCause.Evidence => Message.Evidence,
                AlertCause.Gunfire => Message.Gunfire,
                _ => Message.Investigation
            });
        }

        private void OnNeutralized(GuardNeutralizedEvent _) => PushLine(Message.Neutralized);

        private void QueuePing(Vector3 point, byte kind, bool confirmed)
        {
            double duration = kind == Hit ? 0.32d : confirmed ? 1.6d : 0.95d;
            pings[nextPing] = new Ping { Point = point, Kind = kind, Confirmed = confirmed, Until = Time.timeAsDouble + duration };
            nextPing = (nextPing + 1) % pings.Length;
        }

        private void PushLine(Message message, int actor = -1, bool camera = false, bool direct = false)
        {
            double now = Time.timeAsDouble;
            if (lineCount > 0)
            {
                Line last = radio[(nextLine + RadioCapacity - 1) % RadioCapacity];
                if (last.Message == message && last.Actor == actor && last.Camera == camera && last.Until > now + 4d)
                    return;
            }
            radio[nextLine] = new Line { Actor = actor, Camera = camera, Direct = direct, Message = message, Until = now + 6d };
            nextLine = (nextLine + 1) % RadioCapacity;
            lineCount = Mathf.Min(RadioCapacity, lineCount + 1);
            radioDirty = true;
        }

        private void LateUpdate()
        {
            using var sample = RenderMarker.Auto();
            double now = Time.timeAsDouble;
            Vector2 size = hud.rect.size;
            for (int i = 0; i < pings.Length; i++)
            {
                Ping ping = pings[i];
                Vector3 position = ping.Until > now ? view.WorldToViewportPoint(ping.Point) : Vector3.back;
                TMP_Text marker = markers[i];
                bool visible = position.z > 0f && position.x >= 0f && position.x <= 1f && position.y >= 0f && position.y <= 1f;
                if (!visible)
                {
                    if (marker.alpha != 0f) marker.alpha = 0f;
                    continue;
                }

                string glyph = ping.Kind == Hit ? "×" : ping.Confirmed ? "!" : "?";
                if (marker.text != glyph) marker.text = glyph;
                var color = ping.Kind == Hit ? new Color32(180, 247, 221, 255) : ping.Confirmed
                    ? new Color32(255, 100, 96, 255) : new Color32(255, 207, 91, 255);
                color.a = (byte)(255f * Mathf.Clamp01((float)(ping.Until - now) * 6f));
                marker.color = color;
                markerPositions[i].anchoredPosition = new Vector2((position.x - 0.5f) * size.x, (position.y - 0.5f) * size.y);
            }
            if (!radioDirty && lineCount > 0)
                radioDirty = radio[(nextLine + RadioCapacity - lineCount) % RadioCapacity].Until <= now;
            if (!radioDirty) return;
            while (lineCount > 0 && radio[(nextLine + RadioCapacity - lineCount) % RadioCapacity].Until <= now) lineCount--;
            RefreshRadio();
            radioDirty = false;
        }

        private void RefreshRadio()
        {
            radioPanel.alpha = lineCount > 0 ? 1f : 0f;
            for (int i = 0; i < radioRows.Length; i++)
            {
                TMP_Text row = radioRows[i];
                if (i >= lineCount) { row.text = string.Empty; continue; }
                Line line = radio[(nextLine + RadioCapacity - lineCount + i) % RadioCapacity];
                text.Clear();
                if (line.Actor >= 0) text.Append(squad[line.Actor].Profile.DisplayName).Append(" · ");
                switch (line.Message)
                {
                    case Message.Spotted:
                    case Message.Suspected:
                        text.Append(line.Message == Message.Spotted ? "detectado por " : "bajo observación de ")
                            .Append(line.Camera ? "cámara" : "guardia");
                        if (line.Direct) text.Append(" bajo un foco");
                        break;
                    case Message.Hit: text.Append("herido"); break;
                    case Message.Neutralized: text.Append("Guardia neutralizado"); break;
                    case Message.Alarm: text.Append("Alarma activada"); break;
                    case Message.Gunfire: text.Append("Disparos en el perímetro"); break;
                    case Message.Evidence: text.Append("Guardias en búsqueda"); break;
                    default: text.Append("Guardias investigando"); break;
                }
                row.SetText(text);
            }
        }
    }
}
