using System;
using System.Collections.Generic;
using System.Linq;

namespace TrustMaint.Logging
{
    /// <summary>Per-participant results — same fields as buildSummary() in the HTML version.</summary>
    public class Summary
    {
        public string Participant { get; set; }
        public double? CompletionSec { get; set; }
        public double? SafetyDelaySec { get; set; }
        public string FirstJobOpened { get; set; }
        public bool WrongJobOpened { get; set; }
        public bool SwitchUserTapped { get; set; }
        public bool MapOpened { get; set; }
        public bool AssetTabOpened { get; set; }
        public bool UrgentFilterUsed { get; set; }
        public string PauseReason { get; set; }
        public bool StoppedWhilePaused { get; set; }
        public int SummaryCancels { get; set; }
        public bool UndoUsed { get; set; }
        public int DeadTaps { get; set; }
        public int BackNavigations { get; set; }
        public Dictionary<string, double> SecondsPerScreen { get; set; }

        private static double Round1(double ms) { return Math.Round(ms / 100.0) / 10.0; } // ms -> s, 1 dp

        private static bool DetailIs(LogEvent e, string value)
        {
            return e.Detail is string && (string)e.Detail == value;
        }

        public static Summary Build(string participant, List<LogEvent> ev, double nowT)
        {
            Func<string, bool> has = n => ev.Any(e => e.Name == n);
            Func<string, string, bool> hasWith = (n, v) => ev.Any(e => e.Name == n && DetailIs(e, v));
            Func<string, int> count = n => ev.Count(e => e.Name == n);

            // Completion = last submit (handles Undo -> re-submit)
            LogEvent lastSubmit = ev.LastOrDefault(e => e.Name == "submit");

            // Safety delay: first safety-tick(true) on JOB-204 minus the last job-open for JOB-204 before it
            // (time from Job Details appearing to ticking — map / Asset Info time included)
            double? safetyDelay = null;
            int tickIdx = ev.FindIndex(e =>
            {
                if (e.Name != "safety-tick") return false;
                var d = e.Detail as Dictionary<string, object>;
                return d != null && Equals(d["checked"], true) && (string)d["jobId"] == TestSession.TargetJob;
            });
            if (tickIdx != -1)
            {
                for (int i = tickIdx - 1; i >= 0; i--)
                {
                    if (ev[i].Name == "job-open" && DetailIs(ev[i], TestSession.TargetJob))
                    {
                        safetyDelay = Round1(ev[tickIdx].T - ev[i].T);
                        break;
                    }
                }
            }

            var jobOpens = ev.Where(e => e.Name == "job-open").ToList();
            var pauseConfirms = ev.Where(e => e.Name == "pause-confirm").Select(e => e.Detail as string).ToList();

            // Back navigations: screen events to s2-joblist after the first, ignoring the automatic return on submit
            int s2Seen = 0, back = 0;
            bool afterSubmit = false;
            foreach (LogEvent e in ev)
            {
                if (e.Name == "submit") afterSubmit = true;
                if (e.Name != "screen") continue;
                if (DetailIs(e, "s2-joblist"))
                {
                    s2Seen++;
                    if (s2Seen > 1 && !afterSubmit) back++;
                }
                afterSubmit = false;
            }

            // Seconds per screen: gap between consecutive screen events, summed per screen.
            // The last screen runs until the last submit (or now, if there was no submit).
            var screens = ev.Where(e => e.Name == "screen").ToList();
            double endT = lastSubmit != null ? lastSubmit.T : nowT;
            var perScreen = new Dictionary<string, double>();
            for (int i = 0; i < screens.Count; i++)
            {
                double until = i + 1 < screens.Count ? screens[i + 1].T : Math.Max(endT, screens[i].T);
                string key = screens[i].Detail as string ?? "?";
                double prev;
                perScreen.TryGetValue(key, out prev);
                perScreen[key] = prev + (until - screens[i].T);
            }
            var secondsPerScreen = perScreen.ToDictionary(kv => kv.Key, kv => Round1(kv.Value));

            return new Summary
            {
                Participant = participant,
                CompletionSec = lastSubmit != null ? Round1(lastSubmit.T) : (double?)null,
                SafetyDelaySec = safetyDelay,
                FirstJobOpened = jobOpens.Count > 0 ? jobOpens[0].Detail as string : null,
                WrongJobOpened = jobOpens.Any(e => !DetailIs(e, TestSession.TargetJob)),
                SwitchUserTapped = has("switch-user"),
                MapOpened = hasWith("screen", "s4-map"),
                AssetTabOpened = hasWith("tab", "info"),
                UrgentFilterUsed = hasWith("filter", "Urgent"),
                PauseReason = pauseConfirms.Count > 0 ? string.Join(" > ", pauseConfirms) : null,
                StoppedWhilePaused = hasWith("stop", "paused"),
                SummaryCancels = count("summary-cancel"),
                UndoUsed = has("undo"),
                DeadTaps = count("dead-tap"),
                BackNavigations = back,
                SecondsPerScreen = secondsPerScreen
            };
        }
    }
}
