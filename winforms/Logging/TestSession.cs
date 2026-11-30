using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace TrustMaint.Logging
{
    /// <summary>One logged event: name, ms since the task started, optional detail.</summary>
    public class LogEvent
    {
        public string Name { get; set; }
        public double T { get; set; }
        public object Detail { get; set; }
    }

    /// <summary>
    /// Moderator-only usability-test logger (invisible to testers).
    /// Ctrl+Shift+S start · Ctrl+Shift+E end early · Ctrl+Shift+L results.
    /// </summary>
    public static class TestSession
    {
        public const string TargetJob = "JOB-204";

        public static string Participant = "";
        public static bool Active;
        public static List<LogEvent> Events = new List<LogEvent>();
        private static readonly Stopwatch Clock = new Stopwatch();

        /// <summary>Milliseconds since the session started (Stopwatch = high precision, unaffected by clock changes).</summary>
        public static double NowT { get { return Clock.Elapsed.TotalMilliseconds; } }

        public static bool Started { get { return Clock.IsRunning || Events.Count > 0; } }

        public static void Log(string name, object detail = null)
        {
            if (!Active) return;
            Events.Add(new LogEvent { Name = name, T = Math.Round(NowT, 1), Detail = detail });
        }

        public static void Reset(string participantId)
        {
            Participant = participantId;
            Active = true;
            Events = new List<LogEvent>();
            Clock.Restart();
        }

        /// <summary>Compact detail object: D("checked", true, "jobId", "JOB-204").</summary>
        public static Dictionary<string, object> D(params object[] kv)
        {
            var d = new Dictionary<string, object>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
            return d;
        }
    }
}
