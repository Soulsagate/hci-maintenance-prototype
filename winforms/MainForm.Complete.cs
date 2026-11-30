using System;
using TrustMaint.Models;
using TrustMaint.Screens;
using TrustMaint.UI;

namespace TrustMaint
{
    // =========================================================
    // STOP TIMER & SCREEN 8: COMPLETE JOB (NOTES + PHOTO + 00:00 OVERRIDE)
    // =========================================================
    public partial class MainForm
    {
        private bool suppressNotesEvent;

        private void StopTimerAndProceedToComplete()
        {
            LogEvent("stop", state.TimerState.ToString().ToLowerInvariant());
            if (state.TimerState != TimerState.Stopped)
            {
                bool wasNeverStarted = state.TimerState == TimerState.Idle || state.StartTimestamp == null;
                state.TimerNeverStarted = wasNeverStarted;
                state.FinalElapsedMs = wasNeverStarted ? 0 : GetElapsedActiveMs();

                if (state.TimerState == TimerState.Paused && state.PauseStartedAt != null)
                {
                    state.TotalPausedMs += Math.Max(0, AppState.NowMs() - state.PauseStartedAt.Value);
                    state.PauseStartedAt = null;
                }
                state.PauseReason = null;
                state.TimerState = TimerState.Stopped;
                state.ElapsedSeconds = state.FinalElapsedMs / 1000;
                SyncJobTimerStateToRecord();
            }
            else
            {
                state.ElapsedSeconds = state.FinalElapsedMs / 1000;
            }

            RenderCompleteJobScreen();
            ShowScreen("s8-complete");
        }

        private void ReturnToActiveFromComplete()
        {
            SyncJobTimerStateToRecord();
            RenderActiveJobScreen();
            ShowScreen("s5-active");
        }

        private void UpdateCompleteSubmitGate()
        {
            TmButton submitBtn = s8.SubmitButton;
            bool needsOverride = state.ElapsedSeconds == 0;

            if (needsOverride && string.IsNullOrEmpty(state.ZeroDurationOverrideReason))
            {
                submitBtn.Locked = true;
                submitBtn.Icon = "\U0001F512";
                submitBtn.Text = "Select 00:00 Duration Override Reason Above to Submit";
            }
            else
            {
                submitBtn.Locked = false;
                submitBtn.Icon = null;
                submitBtn.Text = "Review & Submit Job →";
            }
        }

        private void RenderCompleteJobScreen()
        {
            Job job = SelectedJob;
            string shortFault = job.ShortFault;

            // Pinned job ID & location header
            s8.Header.SetTitle(job.Id + " • " + job.WardAndBed);
            s8.Pinned.JobId = job.Id;
            s8.Pinned.Fault = shortFault.Length > 44 ? shortFault.Substring(0, 44) + "..." : shortFault;
            s8.Pinned.LocationText = (job.Building + " • " + job.Floor + " • " + job.WardAndBed).ToUpperInvariant();
            s8.Pinned.Asset = "Asset: " + job.AssetTag;
            s8.Pinned.Invalidate();

            // Frozen duration readout
            long finalMs = state.FinalElapsedMs;
            state.ElapsedSeconds = finalMs / 1000;
            s8.Duration.Logged = FormatHHMMSS(finalMs);
            s8.Duration.Paused = FormatMMSS(state.TotalPausedMs);

            // 00:00 duration override prompt (distinguishes never-started vs stopped-at-0)
            bool zero = state.ElapsedSeconds == 0;
            s8.Duration.ZeroWarning = zero;
            s8.Duration.Invalidate();
            if (zero)
            {
                s8.OverrideTitle.Text = state.TimerNeverStarted
                    ? "⚠ Timer Was Never Started (00:00:00) — Select Mandatory Override Reason:"
                    : "⚠ Timer Stopped at 00:00:00 (<1s Logged) — Select Mandatory Override Reason:";
                UpdateOverrideChips();
            }
            s8.OverrideShown = zero;

            // Repair notes
            suppressNotesEvent = true;
            s8.NotesInput.TextBox.Text = state.Notes ?? "";
            suppressNotesEvent = false;
            s8.NotesCharCount.Text = s8.NotesInput.TextBox.Text.Length + " characters entered";
            s8.NotesSavedBadge.Visible = false;

            RenderPhotoAttachmentUI(job);
            UpdateCompleteSubmitGate();
        }

        private void UpdateOverrideChips()
        {
            for (int i = 0; i < s8.OverrideChips.Length; i++)
            {
                bool selected = CompleteScreen.OverrideReasons[i] == state.ZeroDurationOverrideReason;
                s8.OverrideChips[i].ApplyStyle(selected ? BtnStyle.OverrideChipSelected : BtnStyle.OverrideChip);
            }
        }

        private void SelectZeroOverrideReason(string reason)
        {
            LogEvent("override", reason);
            state.ZeroDurationOverrideReason = reason;
            SyncJobTimerStateToRecord();
            UpdateOverrideChips();
            UpdateCompleteSubmitGate();
        }

        private void HandleNotesInput(string val)
        {
            state.Notes = val;
            s8.NotesCharCount.Text = val.Length + " characters entered";
            s8.NotesSavedBadge.Visible = false;
            SyncJobTimerStateToRecord();
        }

        private void ConfirmNotesDone()
        {
            state.Notes = s8.NotesInput.TextBox.Text.Trim();
            LogEvent("notes-done", state.Notes.Length);
            suppressNotesEvent = true;
            s8.NotesInput.TextBox.Text = state.Notes;
            suppressNotesEvent = false;
            s8.NotesDone.Focus(); // like blur(): closes the on-screen keyboard
            s8.NotesCharCount.Text = state.Notes.Length + " characters entered";
            SyncJobTimerStateToRecord();
            s8.NotesSavedBadge.Visible = true;
        }

        private void RenderPhotoAttachmentUI(Job job)
        {
            if (state.PhotoAttached)
            {
                s8.PhotoEmpty.Visible = false;
                s8.PhotoAttached.Visible = true;
                var old = s8.PhotoPreview.Image;
                s8.PhotoPreview.Image = PhotoRenderer.Render(job, state.PhotoTakeCount, state.PhotoCapturedAt);
                if (old != null) old.Dispose();
                s8.PhotoBadgeText.Text = "✓ 1 photo attached";
                s8.PhotoFileMeta.Text = "IMG_" + job.Id.Replace("-", "") + "_T" + state.PhotoTakeCount +
                                        ".jpg • Auto-attached (" + state.PhotoCapturedAt + ")";
            }
            else
            {
                s8.PhotoEmpty.Visible = true;
                s8.PhotoAttached.Visible = false;
            }
            s8.RealignPhotoLabels();
        }

        // Shared capture logic (kept separate so Retake doesn't also log a 'photo-capture')
        private void DoCapturePhoto()
        {
            state.PhotoAttached = true;
            state.PhotoTakeCount = state.PhotoTakeCount + 1;
            state.PhotoCapturedAt = FormatClockTime(AppState.NowMs());
            SyncJobTimerStateToRecord();
            RenderPhotoAttachmentUI(SelectedJob);
        }

        private void CaptureRepairPhoto()
        {
            DoCapturePhoto();
            LogEvent("photo-capture", state.PhotoTakeCount);
        }

        private void RetakeRepairPhoto()
        {
            DoCapturePhoto();
            LogEvent("photo-retake", state.PhotoTakeCount);
        }

        private void RemoveRepairPhoto()
        {
            LogEvent("photo-remove", state.PhotoTakeCount);
            state.PhotoAttached = false;
            state.PhotoCapturedAt = null;
            SyncJobTimerStateToRecord();
            RenderPhotoAttachmentUI(SelectedJob);
        }
    }
}
