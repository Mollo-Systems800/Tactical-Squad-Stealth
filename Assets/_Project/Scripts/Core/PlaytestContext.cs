using System;
using UnityEngine;

namespace BlackoutProtocol.Core
{
    public enum PlaytestOrigin : byte { Practice, Human, Automated }

    // A session survives mission retries. Each recorder creates a distinct attempt ID.
    public static class PlaytestContext
    {
        public static PlaytestOrigin Origin { get; private set; }
        public static string Participant { get; private set; } = "";
        public static string SessionId { get; private set; } = "";
        public static string OutputDirectory { get; private set; }

        public static bool IsValidParticipant(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 24) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-')) return false;
            }
            return true;
        }

        public static void Begin(string participant, PlaytestOrigin origin, string outputDirectory = null)
        {
            if (origin != PlaytestOrigin.Human && origin != PlaytestOrigin.Automated)
                throw new ArgumentOutOfRangeException(nameof(origin));
            if (!IsValidParticipant(participant)) throw new ArgumentException("Use an anonymous ID of 1-24 ASCII letters, digits, _ or -.", nameof(participant));
            Origin = origin;
            Participant = participant;
            SessionId = Guid.NewGuid().ToString("N");
            OutputDirectory = outputDirectory;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Origin = PlaytestOrigin.Practice;
            Participant = SessionId = "";
            OutputDirectory = null;
        }
    }
}
