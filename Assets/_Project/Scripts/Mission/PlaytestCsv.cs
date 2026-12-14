using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace BlackoutProtocol.Mission
{
    public enum PlaytestEventKind : byte { Position, Entry, Alert, Damage, Kia, Objective, Move, Interaction, Pause, Finished }

    public readonly struct PlaytestRow
    {
        public readonly double Time;
        public readonly PlaytestEventKind Kind;
        public readonly int Actor, Value;
        public readonly float Extra, X, Y, Z;
        public PlaytestRow(double time, PlaytestEventKind kind, int actor, int value, float extra, float x, float y, float z)
        { Time = time; Kind = kind; Actor = actor; Value = value; Extra = extra; X = x; Y = y; Z = z; }
    }

    // Contains only immutable values captured on the main thread. Workers never access Unity objects.
    public sealed class PlaytestAttempt
    {
        public readonly string Directory, Id, Session, Participant, Origin, Difficulty, Revision, Build, StartedUtc, Tuning;
        public PlaytestAttempt(string directory, string id, string session, string participant, string origin,
            string difficulty, string revision, string build, string startedUtc, string tuning)
        {
            Directory = directory; Id = id; Session = session; Participant = participant; Origin = origin;
            Difficulty = difficulty; Revision = revision; Build = build; StartedUtc = startedUtc; Tuning = tuning;
        }
    }

    public readonly struct PlaytestSummary
    {
        public readonly float Elapsed, WallSeconds;
        public readonly int Success, PeakAlert, Kia, Primaries, Secondaries, Extracted, EntryMask, FirstEntry, Dropped;
        public readonly string Outcome, Rank;
        public PlaytestSummary(float elapsed, float wallSeconds, int success, int peakAlert, int kia, int primaries,
            int secondaries, int extracted, int entryMask, int firstEntry, int dropped, string outcome, string rank)
        {
            Elapsed = elapsed; WallSeconds = wallSeconds; Success = success; PeakAlert = peakAlert; Kia = kia;
            Primaries = primaries; Secondaries = secondaries; Extracted = extracted; EntryMask = entryMask;
            FirstEntry = firstEntry; Dropped = dropped; Outcome = outcome; Rank = rank;
        }
    }

    public static class PlaytestCsv
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private const string IdentityHeader = "schema,attempt,session,participant,origin,difficulty,revision,build,started_utc,tuning";

        public static Task Start(PlaytestAttempt attempt) => Task.Run(() => Atomic(attempt, ".started.csv", writer =>
        {
            writer.WriteLine(IdentityHeader);
            Identity(writer, attempt); writer.WriteLine();
        }));

        public static async Task Complete(Task started, PlaytestAttempt attempt, PlaytestRow[] rows, int count, PlaytestSummary summary)
        {
            await started.ConfigureAwait(false);
            await Task.Run(() =>
            {
                Atomic(attempt, ".events.csv", writer =>
                {
                    writer.WriteLine("time_s,event,actor,value,extra,x,y,z");
                    for (int i = 0; i < count; i++)
                    {
                        PlaytestRow row = rows[i];
                        Number(writer, row.Time); writer.Write(','); writer.Write(row.Kind.ToString()); writer.Write(',');
                        Number(writer, row.Actor); writer.Write(','); Number(writer, row.Value); writer.Write(',');
                        Number(writer, row.Extra); writer.Write(','); Number(writer, row.X); writer.Write(',');
                        Number(writer, row.Y); writer.Write(','); Number(writer, row.Z); writer.WriteLine();
                    }
                });
                // The summary is the commit marker. Analysis ignores partial event files.
                Atomic(attempt, ".summary.csv", writer =>
                {
                    writer.WriteLine(IdentityHeader + ",elapsed_s,wall_s,success,outcome,rank,peak_alert,kia,primaries,secondaries,extracted,entry_mask,first_entry,dropped");
                    Identity(writer, attempt); writer.Write(','); Number(writer, summary.Elapsed); writer.Write(',');
                    Number(writer, summary.WallSeconds); writer.Write(','); Number(writer, summary.Success); writer.Write(',');
                    Cell(writer, summary.Outcome); writer.Write(','); Cell(writer, summary.Rank); writer.Write(',');
                    Number(writer, summary.PeakAlert); writer.Write(','); Number(writer, summary.Kia); writer.Write(',');
                    Number(writer, summary.Primaries); writer.Write(','); Number(writer, summary.Secondaries); writer.Write(',');
                    Number(writer, summary.Extracted); writer.Write(','); Number(writer, summary.EntryMask); writer.Write(',');
                    Number(writer, summary.FirstEntry); writer.Write(','); Number(writer, summary.Dropped); writer.WriteLine();
                });
            }).ConfigureAwait(false);
        }

        public static async Task Feedback(Task completed, PlaytestAttempt attempt, int fairness)
        {
            if (fairness < 1 || fairness > 5) throw new ArgumentOutOfRangeException(nameof(fairness));
            await completed.ConfigureAwait(false);
            await Task.Run(() => Atomic(attempt, ".feedback.csv", writer =>
            {
                writer.WriteLine("attempt,fairness");
                Cell(writer, attempt.Id); writer.Write(','); Number(writer, fairness); writer.WriteLine();
            })).ConfigureAwait(false);
        }

        private static void Atomic(PlaytestAttempt attempt, string suffix, Action<StreamWriter> write)
        {
            System.IO.Directory.CreateDirectory(attempt.Directory);
            string destination = Path.Combine(attempt.Directory, attempt.Id + suffix), temporary = destination + ".tmp";
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, 16384))
            {
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 16384, true))
                { write(writer); writer.Flush(); }
                stream.Flush(true);
            }
            File.Move(temporary, destination);
        }

        private static void Identity(StreamWriter writer, PlaytestAttempt a)
        {
            writer.Write("1,"); Cell(writer, a.Id); writer.Write(','); Cell(writer, a.Session); writer.Write(',');
            Cell(writer, a.Participant); writer.Write(','); Cell(writer, a.Origin); writer.Write(',');
            Cell(writer, a.Difficulty); writer.Write(','); Cell(writer, a.Revision); writer.Write(',');
            Cell(writer, a.Build); writer.Write(','); Cell(writer, a.StartedUtc); writer.Write(','); Cell(writer, a.Tuning);
        }

        private static void Number(StreamWriter writer, double value) => writer.Write(value.ToString("0.######", Invariant));
        private static void Cell(StreamWriter writer, string value)
        {
            writer.Write('"');
            if (value != null)
                for (int i = 0; i < value.Length; i++)
                { if (value[i] == '"') writer.Write('"'); writer.Write(value[i]); }
            writer.Write('"');
        }
    }
}
