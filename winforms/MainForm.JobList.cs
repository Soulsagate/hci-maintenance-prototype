using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using TrustMaint.Models;
using TrustMaint.UI;

namespace TrustMaint
{
    // =========================================================
    // SCREEN 2 LOGIC: FILTERING, PRIORITY PINNING, CARD RENDER
    // =========================================================
    public partial class MainForm
    {
        private void DismissLoginToast()
        {
            state.LoginToastVisible = false;
            s2.ToastShown = false;
        }

        private void SetJobFilter(string filterName)
        {
            LogEvent("filter", filterName);
            state.ActiveFilter = filterName;
            state.JobListScrollTop = 0;
            RenderJobList();
        }

        private void RenderJobList()
        {
            int urgentCount = jobs.Count(j => j.Priority == "Urgent");
            int routineCount = jobs.Count(j => j.Priority == "Routine");
            s2.ChipAll.Text = "All (" + jobs.Count + ")";
            s2.ChipUrgent.Text = "Urgent (" + urgentCount + ")";
            s2.ChipRoutine.Text = "Routine (" + routineCount + ")";
            s2.ChipAll.ApplyStyle(state.ActiveFilter == "All" ? BtnStyle.ChipActive : BtnStyle.Chip);
            s2.ChipUrgent.ApplyStyle(state.ActiveFilter == "Urgent" ? BtnStyle.ChipActive : BtnStyle.Chip);
            s2.ChipRoutine.ApplyStyle(state.ActiveFilter == "Routine" ? BtnStyle.ChipActive : BtnStyle.Chip);

            // Urgent pinned to top (OrderBy is stable, so the original order is kept within a priority)
            var priorityWeight = new Dictionary<string, int> { { "Urgent", 0 }, { "Routine", 1 } };
            List<Job> sorted = jobs
                .Where(j => state.ActiveFilter == "All" || j.Priority == state.ActiveFilter)
                .OrderBy(j => priorityWeight[j.Priority])
                .ToList();

            FlowLayoutPanel list = s2.List;
            list.SuspendLayout();
            while (list.Controls.Count > 0) list.Controls[0].Dispose();

            // Card width: full width minus 28 px padding each side (and the scrollbar if the list overflows)
            int width = list.ClientSize.Width - 56;
            var cards = sorted.Select(j => new JobCard(j, width)).ToList();
            int total = 18 + cards.Sum(c => c.Height + 18) + 10;
            if (total > list.Height)
                foreach (JobCard c in cards) c.FitWidth(width - SystemInformation.VerticalScrollBarWidth);

            for (int i = 0; i < cards.Count; i++)
            {
                JobCard card = cards[i];
                card.Margin = new Padding(0, 0, 0, i == cards.Count - 1 ? 28 : 18);
                string id = card.Job.Id;
                card.Click += delegate { SelectJob(id); };
                list.Controls.Add(card);
            }
            list.ResumeLayout(true);
            list.AutoScrollPosition = new Point(0, state.JobListScrollTop);
        }

        private void LoadJobIntoState(Job job)
        {
            state.SelectedJobId = job.Id;
            state.TimerState = job.TimerState;
            state.StartTimestamp = job.StartTimestamp;
            state.TotalPausedMs = job.TotalPausedMs;
            state.PauseStartedAt = job.PauseStartedAt;
            state.FinalElapsedMs = job.FinalElapsedMs;
            state.TimerNeverStarted = job.TimerNeverStarted;
            state.PauseReason = job.PauseReason;
            state.ZeroDurationOverrideReason = job.ZeroDurationOverrideReason ?? "";
            state.Notes = job.Notes ?? "";
            state.PhotoAttached = job.PhotoAttached;
            state.PhotoTakeCount = job.PhotoTakeCount;
            state.PhotoCapturedAt = job.PhotoCapturedAt;
        }

        private void SelectJob(string jobId)
        {
            LogEvent("job-open", jobId);
            // Commit & close non-blocking undo toast if user moves straight onto another job
            CommitAndDismissUndoToast();
            state.JobListScrollTop = -s2.List.AutoScrollPosition.Y;
            state.ActiveDetailsTab = "fault";

            // Strict: reset safety acknowledgement on every entry
            state.SafetyAcknowledged = false;

            Job job = jobs.FirstOrDefault(j => j.Id == jobId) ?? jobs[0];
            LoadJobIntoState(job);

            RenderJobDetails(job);
            ShowScreen("s3-details");
        }

        private void ReturnToJobList()
        {
            ShowScreen("s2-joblist");
            RenderJobList();
        }
    }
}
