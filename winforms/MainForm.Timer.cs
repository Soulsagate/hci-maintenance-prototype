using System;
using TrustMaint.Dialogs;
using TrustMaint.Logging;
using TrustMaint.Models;
using TrustMaint.Screens;
using TrustMaint.UI;

namespace TrustMaint
{
    // =========================================================
    // SCREEN 5 / STATE 7: TIMESTAMP-BASED TIMER ENGINE (+ STATE 6 PAUSE DIALOG)
    // Elapsed = now - start - paused, exactly like getElapsedActiveMs() in the HTML.
    // =========================================================
    public partial class MainForm
    {
        private PauseReasonForm pauseDialog;

        private void SyncJobTimerStateToRecord()
        {
            Job job = SelectedJob;
            job.TimerState = state.TimerState;
            job.StartTimestamp = state.StartTimestamp;
            job.TotalPausedMs = state.TotalPausedMs;
            job.PauseStartedAt = state.PauseStartedAt;
            job.FinalElapsedMs = state.FinalElapsedMs;
            job.TimerNeverStarted = state.TimerNeverStarted;
            job.PauseReason = state.PauseReason;
            job.ZeroDurationOverrideReason = state.ZeroDurationOverrideReason;
            job.Notes = state.Notes;
            job.PhotoAttached = state.PhotoAttached;
            job.PhotoTakeCount = state.PhotoTakeCount;
            job.PhotoCapturedAt = state.PhotoCapturedAt;
        }

        private long GetElapsedActiveMs()
        {
            if (state.TimerState == TimerState.Stopped) return state.FinalElapsedMs;
            if (state.TimerState == TimerState.Idle || state.StartTimestamp == null) return 0;
            if (state.TimerState == TimerState.Paused && state.PauseStartedAt != null)
                return Math.Max(0, state.PauseStartedAt.Value - state.StartTimestamp.Value - state.TotalPausedMs);
            return Math.Max(0, AppState.NowMs() - state.StartTimestamp.Value - state.TotalPausedMs);
        }

        private long GetCurrentPauseDurationMs()
        {
            if (state.TimerState == TimerState.Paused && state.PauseStartedAt != null)
                return Math.Max(0, AppState.NowMs() - state.PauseStartedAt.Value);
            return 0;
        }

        private static string FormatHHMMSS(long totalMs)
        {
            long totalSec = totalMs / 1000;
            return string.Format("{0:00}:{1:00}:{2:00}", totalSec / 3600, (totalSec % 3600) / 60, totalSec % 60);
        }

        private static string FormatMMSS(long totalMs)
        {
            long totalSec = totalMs / 1000;
            return string.Format("{0:00}:{1:00}", totalSec / 60, totalSec % 60);
        }

        private static string FormatClockTime(long? epochMs)
        {
            if (epochMs == null || epochMs == 0) return "--:--:--";
            return DateTimeOffset.FromUnixTimeMilliseconds(epochMs.Value).ToLocalTime().ToString("HH:mm:ss");
        }

        private void UpdateTimerTickUI()
        {
            long activeMs = GetElapsedActiveMs();
            state.ElapsedSeconds = activeMs / 1000;

            TimerCard card = s5.TimerCard;
            card.Clock = FormatHHMMSS(activeMs);
            card.StartedAt = FormatClockTime(state.StartTimestamp);

            long currentPauseMs = GetCurrentPauseDurationMs();
            long combinedPausedMs = state.TotalPausedMs + currentPauseMs;
            card.PausedTotal = FormatMMSS(combinedPausedMs);

            if (state.TimerState == TimerState.Paused)
            {
                ActionBanner banner = s5.PausedBanner;
                string currentPauseStr = FormatMMSS(currentPauseMs);
                string totalPauseStr = FormatMMSS(combinedPausedMs);
                if (currentPauseMs >= 30000)
                {
                    // Reminder pulse after 30 s paused
                    banner.Fill = Theme.Hex("#fde68a");
                    banner.Border = Theme.Amber700;
                    banner.Sub = "Reminder: Paused for " + currentPauseStr + " (Total excluded: " + totalPauseStr +
                                 ") — Tap Resume Timer when returning to work";
                }
                else
                {
                    banner.Fill = Theme.Amber100;
                    banner.Border = Theme.Amber600;
                    banner.Sub = "Current pause duration: " + currentPauseStr + " • Total paused excluded: " +
                                 totalPauseStr + " • Active work clock frozen";
                }
                if (s5.Visible) banner.Invalidate();
            }
            if (s5.Visible) card.Invalidate();
        }

        private void RenderActiveJobScreen()
        {
            bool stopped = state.TimerState == TimerState.Stopped || state.TimerState == TimerState.Idle;
            bool paused = state.TimerState == TimerState.Paused;
            TimerCard card = s5.TimerCard;

            if (state.TimerState == TimerState.Paused)
            {
                s5.PausedBanner.Title = "TIMER PAUSED — Reason: " + (state.PauseReason ?? "Collecting parts");
                card.Look = TimerLook.Paused;
                SetButton(s5.PrimaryToggle, BtnStyle.Success, "▶", "Resume Timer");
                SetButton(s5.StopComplete, BtnStyle.Primary, "■", "Stop Timer & Complete Job");
            }
            else if (state.TimerState == TimerState.Running)
            {
                card.Look = TimerLook.Running;
                SetButton(s5.PrimaryToggle, BtnStyle.Warning, "⏸", "Pause Timer");
                SetButton(s5.StopComplete, BtnStyle.Primary, "■", "Stop Timer & Complete Job");
            }
            else if (state.TimerState == TimerState.Stopped)
            {
                // Terminal stopped state — frozen duration preserved until explicitly resumed
                s5.StoppedBanner.Title = "Timer stopped & locked at " + FormatHHMMSS(state.FinalElapsedMs) +
                                         ". Tap Resume Timer to add more time or continue to Complete Job.";
                SetButton(s5.BannerStartButton, BtnStyle.Success, "▶", "Resume Timer");
                card.Look = TimerLook.Stopped;
                SetButton(s5.PrimaryToggle, BtnStyle.Success, "▶", "Resume Timer");
                SetButton(s5.StopComplete, BtnStyle.Primary, null, "Proceed to Complete Job →");
            }
            else
            {
                // Idle (timer never started)
                s5.StoppedBanner.Title = "Safety confirmed — Timer is currently stopped. Tap Start Timer to log active work.";
                SetButton(s5.BannerStartButton, BtnStyle.Success, "▶", "Start Timer");
                card.Look = TimerLook.Idle;
                SetButton(s5.PrimaryToggle, BtnStyle.Success, "▶", "Start Timer");
                SetButton(s5.StopComplete, BtnStyle.Primary, "■", "Stop Timer & Complete Job");
            }

            s5.ShowBanners(stopped, paused);
            s5.StoppedBanner.PerformLayout();
            s5.StoppedBanner.Invalidate();
            s5.PausedBanner.Invalidate();
            UpdateTimerTickUI();
            card.Invalidate();
        }

        private static void SetButton(TmButton b, BtnStyle style, string icon, string text)
        {
            b.ApplyStyle(style);
            b.Icon = icon;
            b.Text = text;
        }

        private void StartSelectedJob()
        {
            if (!state.SafetyAcknowledged)
            {
                // Locked Start button: log the tap and point the technician at the safety check
                LogEvent("disabled-tap", TapTracker.DisabledTap(s3.StartButton.Name));
                s3.SafetyRow.Nudge();
                return;
            }
            LogEvent("timer-start", state.SelectedJobId);
            Job job = SelectedJob;
            if (job.Status == "Open") job.Status = "In Progress";

            if (state.TimerState == TimerState.Idle)
            {
                state.StartTimestamp = AppState.NowMs();
                state.TotalPausedMs = 0;
                state.PauseStartedAt = null;
                state.FinalElapsedMs = 0;
                state.TimerNeverStarted = false;
                state.PauseReason = null;
                state.TimerState = TimerState.Running;
            }

            SyncJobTimerStateToRecord();
            RenderActiveJobScreen();
            ShowScreen("s5-active");
        }

        private void StartOrResumeTimer()
        {
            if (state.TimerState == TimerState.Idle)
            {
                state.StartTimestamp = AppState.NowMs();
                state.TotalPausedMs = 0;
                state.PauseStartedAt = null;
                state.FinalElapsedMs = 0;
                state.TimerNeverStarted = false;
                state.PauseReason = null;
                state.TimerState = TimerState.Running;
            }
            else if (state.TimerState == TimerState.Stopped)
            {
                // Resume seamlessly from previously frozen FinalElapsedMs
                LogEvent("resume", "from-stopped");
                long prevActive = state.FinalElapsedMs;
                state.StartTimestamp = AppState.NowMs() - prevActive - state.TotalPausedMs;
                state.PauseStartedAt = null;
                state.TimerNeverStarted = false;
                state.TimerState = TimerState.Running;
            }
            else if (state.TimerState == TimerState.Paused)
            {
                ResumeFromPaused();
                return;
            }
            SyncJobTimerStateToRecord();
            RenderActiveJobScreen();
        }

        private void HandlePrimaryTimerToggle()
        {
            if (state.TimerState == TimerState.Running) OpenPauseReasonModal(false);
            else if (state.TimerState == TimerState.Paused) ResumeFromPaused();
            else StartOrResumeTimer();
        }

        private void BackToDetailsFromActive()
        {
            state.SafetyAcknowledged = false;
            RenderJobDetails(SelectedJob);
            ShowScreen("s3-details");
        }

        // ---------- OVERLAY 1 (STATE 6): PAUSE REASON DIALOG ----------

        private void OpenPauseReasonModal(bool isChangingExistingReason)
        {
            state.PendingPauseReason = isChangingExistingReason ? state.PauseReason : null;
            pauseDialog = new PauseReasonForm(pauseModalJobRef);
            pauseDialog.ReasonPicked += SelectPauseReasonChip;
            pauseDialog.ConfirmClicked += ConfirmPauseSelection;
            UpdatePauseModalSelectionUI();
            RunDialog(pauseDialog);
            pauseDialog.Dispose();
            pauseDialog = null;
        }

        private void SelectPauseReasonChip(string reason)
        {
            LogEvent("pause-reason-pick", reason);
            state.PendingPauseReason = reason;
            UpdatePauseModalSelectionUI();
        }

        private void UpdatePauseModalSelectionUI()
        {
            if (pauseDialog != null) pauseDialog.UpdateSelection(state.PendingPauseReason);
        }

        private void ConfirmPauseSelection()
        {
            if (string.IsNullOrEmpty(state.PendingPauseReason))
            {
                LogEvent("disabled-tap", TapTracker.DisabledTap("btn-confirm-pause"));
                return;
            }
            LogEvent("pause-confirm", state.PendingPauseReason);

            if (state.TimerState != TimerState.Paused) state.PauseStartedAt = AppState.NowMs();
            state.PauseReason = state.PendingPauseReason;
            state.TimerState = TimerState.Paused;
            state.PendingPauseReason = null;

            SyncJobTimerStateToRecord();
            HideDialog(pauseDialog);
            RenderActiveJobScreen();
        }

        private void ResumeFromPaused()
        {
            LogEvent("resume");
            if (state.TimerState == TimerState.Paused && state.PauseStartedAt != null)
                state.TotalPausedMs += Math.Max(0, AppState.NowMs() - state.PauseStartedAt.Value);
            state.PauseStartedAt = null;
            state.PauseReason = null;
            state.TimerState = TimerState.Running;

            SyncJobTimerStateToRecord();
            RenderActiveJobScreen();
        }
    }
}
