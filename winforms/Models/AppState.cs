using System;

namespace TrustMaint.Models
{
    public class TechUser
    {
        public string Name;
        public string Id;
        public string Initials;
    }

    /// <summary>Single source of truth — same fields as the HTML `state` object.</summary>
    public class AppState
    {
        public TechUser CurrentUser;
        public string PreviousSessionUser = "A. Hassan (Tech #089)";
        public string SelectedJobId = "JOB-204";
        public string ActiveFilter = "All";
        public string ActiveDetailsTab = "fault";
        public int JobListScrollTop;

        public TimerState TimerState = TimerState.Idle;
        public long? StartTimestamp;
        public long TotalPausedMs;
        public long? PauseStartedAt;
        public long FinalElapsedMs;
        public bool TimerNeverStarted;
        public long ElapsedSeconds;
        public string PauseReason;
        public string PendingPauseReason;
        public string ZeroDurationOverrideReason = "";
        public string Notes = "";
        public bool PhotoAttached;
        public int PhotoTakeCount;
        public string PhotoCapturedAt;
        public bool SafetyAcknowledged;
        public bool LoginToastVisible;
        public string LastSubmittedJobId;
        public string PreviousJobStatusBeforeSubmit;

        /// <summary>Equivalent of JavaScript Date.now() (epoch milliseconds).</summary>
        public static long NowMs()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }
    }
}
