namespace TrustMaint.Models
{
    public enum TimerState { Idle, Running, Paused, Stopped }

    /// <summary>One maintenance ticket. Mirrors the job objects in the HTML prototype.</summary>
    public class Job
    {
        public string Id;
        public string Priority;          // "Urgent" | "Routine"
        public string Status;            // "Open" | "In Progress" | "Completed"
        public string Building;
        public string Floor;
        public string Ward;
        public string Bed;
        public string ReportedTime;
        public string ReportedBy;
        public string AssetTag;
        public string EquipmentModel;
        public string PermitRequired;
        public string FaultDescription;
        public string SafetyNotes;
        public string SafetyCheckLabel;
        public int PinX;                 // pin position in the 340x120 mini-map coordinates
        public int PinY;

        // Per-job saved timer / completion progress
        public TimerState TimerState = TimerState.Idle;
        public long? StartTimestamp;
        public long TotalPausedMs;
        public long? PauseStartedAt;
        public long FinalElapsedMs;
        public bool TimerNeverStarted;
        public string PauseReason;
        public string ZeroDurationOverrideReason = "";
        public string Notes = "";
        public bool PhotoAttached;
        public int PhotoTakeCount;
        public string PhotoCapturedAt;

        public bool IsUrgent { get { return Priority == "Urgent"; } }
        public bool HasBed { get { return !string.IsNullOrEmpty(Bed) && Bed != "N/A"; } }

        /// <summary>"Ward 3B - Bed 4" or just "Corridor B".</summary>
        public string WardAndBed { get { return HasBed ? Ward + " - " + Bed : Ward; } }

        /// <summary>First sentence of the fault description (card title).</summary>
        public string ShortFault { get { return FaultDescription.Split('.')[0]; } }
    }
}
