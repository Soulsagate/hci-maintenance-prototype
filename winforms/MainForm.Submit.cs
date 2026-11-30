using System;
using System.Windows.Forms;
using TrustMaint.Dialogs;
using TrustMaint.Logging;
using TrustMaint.Models;

namespace TrustMaint
{
    // =========================================================
    // OVERLAY 2 (STATE 9): PRE-SUBMIT SUMMARY DIALOG
    // OVERLAY 3 (STATE 10): CONFIRMATION + 10s UNDO BUFFER
    // =========================================================
    public partial class MainForm
    {
        private SubmitSummaryForm summaryDialog;
        private readonly Timer undoCountdownTimer = new Timer { Interval = 80 };
        private long? undoExpiresAt;
        private const long UndoDurationMs = 10000;
        private bool undoTimerWired;

        private void OpenSubmitSummaryOverlay()
        {
            if (state.ElapsedSeconds == 0 && string.IsNullOrEmpty(state.ZeroDurationOverrideReason))
            {
                LogEvent("disabled-tap", TapTracker.DisabledTap(s8.SubmitButton.Name));
                return;
            }
            LogEvent("summary-open");

            Job job = SelectedJob;
            string bedText = job.HasBed ? " - " + job.Bed : "";
            summaryDialog = new SubmitSummaryForm();

            // Row 1: Job & location
            summaryDialog.JobValue.SetText(job.Id + " (" + job.Priority + ")",
                " — " + job.Building + " • " + job.Floor + " • " + job.Ward + bedText,
                "Asset: " + job.AssetTag + " • " + job.EquipmentModel);

            // Row 2: Duration (including 00:00 override reason if applicable)
            string dur = FormatHHMMSS(state.FinalElapsedMs);
            if (state.ElapsedSeconds == 0)
                summaryDialog.DurationValue.SetFlag(false, "⚠", dur + " — Override: " + state.ZeroDurationOverrideReason);
            else
                summaryDialog.DurationValue.SetText(dur, "  (Excluded paused time: " + FormatMMSS(state.TotalPausedMs) + ")", "", true);

            // Row 3: Repair notes preview
            string trimmed = (state.Notes ?? "").Trim().Replace("\r\n", " ").Replace('\n', ' ');
            if (trimmed.Length > 0)
                summaryDialog.NotesValue.SetText("", trimmed.Length > 140 ? trimmed.Substring(0, 140) + "..." : trimmed, "");
            else
                summaryDialog.NotesValue.SetFlag(false, "⚠", "No repair notes entered");

            // Row 4: Photo evidence status (explicit missing-photo flag)
            if (state.PhotoAttached)
                summaryDialog.PhotoValue.SetFlag(true, "✓", "1 photo attached — IMG_" + job.Id.Replace("-", "") +
                                                 "_T" + state.PhotoTakeCount + ".jpg (" + state.PhotoCapturedAt + ")");
            else
                summaryDialog.PhotoValue.SetFlag(false, "⚠", "No photo attached — Tap Cancel & Edit to capture evidence");

            summaryDialog.LayoutRows();
            summaryDialog.CancelEditButton.Click += delegate
            {
                LogEvent("summary-cancel");
                HideDialog(summaryDialog);
            };
            summaryDialog.ConfirmButton.Click += delegate { ConfirmFinalSubmission(); };

            RunDialog(summaryDialog);
            summaryDialog.Dispose();
            summaryDialog = null;
        }

        private void StopUndoCountdown()
        {
            undoCountdownTimer.Stop();
            undoExpiresAt = null;
        }

        private void UpdateUndoCountdownUI()
        {
            if (undoExpiresAt == null) return;
            long remainingMs = Math.Max(0, undoExpiresAt.Value - AppState.NowMs());
            long remainingSec = (long)Math.Ceiling(remainingMs / 1000.0);
            string jobRef = state.LastSubmittedJobId ?? state.SelectedJobId;
            undoToast.SetProgress(jobRef + " Completed (" + remainingSec + "s...)", remainingMs / (double)UndoDurationMs);

            if (remainingMs <= 0)
            {
                CommitAndDismissUndoToast();
                if (AutoOpenResultsAfterUndoWindow) ShowSavedResults();
            }
        }

        private void ConfirmFinalSubmission()
        {
            Job job = SelectedJob;
            LogEvent("submit", state.SelectedJobId);
            state.LastSubmittedJobId = job.Id;
            state.PreviousJobStatusBeforeSubmit = job.Status == "Completed" ? "In Progress" : job.Status;
            job.Status = "Completed";

            HideDialog(summaryDialog);
            DismissLoginToast();

            // Switch to Screen 2 BEFORE rendering so scroll restore works properly
            ShowScreen("s2-joblist");
            RenderJobList();

            // Launch 10-second post-submit Undo buffer
            StopUndoCountdown();
            undoExpiresAt = AppState.NowMs() + UndoDurationMs;
            UpdateUndoCountdownUI();
            ShowToastOverlay();
            if (!undoTimerWired)
            {
                undoCountdownTimer.Tick += delegate { UpdateUndoCountdownUI(); };
                undoTimerWired = true;
            }
            undoCountdownTimer.Start();

            // End of task — save now (re-saved if they Undo)
            SaveSession();
        }

        private void CommitAndDismissUndoToast()
        {
            StopUndoCountdown();
            HideToastOverlay();
        }

        private void UndoJobSubmission()
        {
            LogEvent("undo");
            StopUndoCountdown();
            string targetId = state.LastSubmittedJobId ?? state.SelectedJobId;
            Job job = jobs.Find(j => j.Id == targetId);
            if (job != null)
            {
                job.Status = state.PreviousJobStatusBeforeSubmit ?? "In Progress";
                LoadJobIntoState(job);
            }

            HideToastOverlay();
            RenderJobList();

            // Visible confirmation of Undo on Screen 2 + one-tap return to Screen 8
            s2.Toast.SetState(true, "Submission undone — " + targetId + " restored to \"" +
                                    (job != null ? job.Status : "In Progress") + "\" with notes, photo & timer preserved.");
            s2.ToastShown = true;

            // Update the saved record so undoUsed = true
            SaveSession();
        }

        private void ReopenUndoneCompletion()
        {
            string targetId = state.LastSubmittedJobId ?? state.SelectedJobId;
            Job job = jobs.Find(j => j.Id == targetId) ?? jobs[0];
            LoadJobIntoState(job);
            DismissLoginToast();
            RenderCompleteJobScreen();
            ShowScreen("s8-complete");
        }
    }
}
