using System;
using System.Collections.Generic;
using TrustMaint.Logging;
using TrustMaint.Models;
using TrustMaint.UI;

namespace TrustMaint
{
    // =========================================================
    // SCREEN 3 + 4 LOGIC: LOCATION HEADER, MINI MAP, SAFETY GATE, FULL MAP
    // =========================================================
    public partial class MainForm
    {
        private string pauseModalJobRef = "JOB-204 (Ward 3B)";

        private void SwitchDetailsTab(string tabName)
        {
            // Only log real tab changes (RenderJobDetails resets to 'fault' on every job open)
            if (tabName != state.ActiveDetailsTab) LogEvent("tab", tabName);
            state.ActiveDetailsTab = tabName;
            bool isFault = tabName == "fault";

            s3.Tabs.ActiveTab = tabName;
            s3.Tabs.Invalidate();
            s3.FaultPanel.Visible = isFault;
            s3.InfoPanel.Visible = !isFault;
        }

        private void UpdateSafetyGateUI(Job job)
        {
            s3.SafetyRow.Checked = state.SafetyAcknowledged;
            TmButton startBtn = s3.StartButton;

            if (state.SafetyAcknowledged)
            {
                startBtn.Locked = false;
                startBtn.Icon = "▶";
                if (job.TimerState == TimerState.Paused) startBtn.Text = "Return to Paused Job Timer";
                else if (job.TimerState == TimerState.Running) startBtn.Text = "Return to Running Job Timer";
                else if (job.TimerState == TimerState.Stopped) startBtn.Text = "Open Job Timer (Stopped)";
                else startBtn.Text = "Start Timer & Begin Work";
            }
            else
            {
                // Looks disabled but stays clickable, so a tap on it can be logged and explained
                startBtn.Locked = true;
                startBtn.Icon = "\U0001F512";
                startBtn.Text = "Start Timer (Confirm Safety Isolation Above to Unlock)";
            }
            startBtn.Invalidate();
        }

        private void ToggleSafetyAcknowledgement(bool isChecked)
        {
            LogEvent("safety-tick", TestSession.D("checked", isChecked, "jobId", state.SelectedJobId));
            state.SafetyAcknowledged = isChecked;
            UpdateSafetyGateUI(SelectedJob);
        }

        private void RenderJobDetails(Job job)
        {
            SwitchDetailsTab("fault");

            s3.Header.SetTitle(job.Id + " — " + job.Priority + " Priority");
            var segments = new List<string> { job.Building, job.Floor, job.Ward };
            if (job.HasBed) segments.Add(job.Bed);
            string[] crumbs = segments.ToArray();
            s3.Breadcrumb.Set(crumbs, "Asset: " + job.AssetTag);
            s5.Breadcrumb.Set(crumbs, "✓ Safety Isolation Verified");

            s3.Badges.Job = job;
            s3.Badges.Invalidate();
            s3.DescLabel.Text = job.FaultDescription;
            s3.Submeta.Job = job;
            s3.Submeta.Invalidate();

            s3.MapPreview.Job = job;
            s3.MapPreview.Invalidate();

            s3.SafetyBanner.Text = job.SafetyNotes;
            s3.SafetyRow.Text = job.SafetyCheckLabel;
            s3.LayoutFaultPanel();

            UpdateSafetyGateUI(job);

            s3.InfoCards[0].Set("Equipment & Model Specification", job.EquipmentModel, "Asset Tag: " + job.AssetTag, Theme.Slate600);
            s3.InfoCards[1].Set("Clinical Ward Contact", job.ReportedBy,
                                "Reported at " + job.ReportedTime + " • " + job.Building + ", " + job.Floor, Theme.Slate600);
            s3.InfoCards[2].Set("Mandatory Permit & Isolation Protocol", job.PermitRequired, job.SafetyNotes, Theme.Red800);
            s3.InfoCards[3].Set("Recent Maintenance Log",
                                "Last Planned Preventive Maintenance (PPM): 14 Oct 2026 — Passed functional pressure & safety check.",
                                "", Theme.Slate600);

            // Screen 4 (full map)
            s4.Header.SetTitle(job.Building + " • " + job.Floor + " • " + job.WardAndBed);
            s4.Breadcrumb.Set(crumbs, "Asset: " + job.AssetTag);
            s4.Canvas.Job = job;
            s4.Canvas.Invalidate();
            int walkMeters = Math.Max(10, (int)Math.Round(((job.PinX - 42) + Math.Abs(job.PinY - 61)) * 0.12, MidpointRounding.AwayFromZero));
            s4.Legend.Distance = "Est. Walk: ~" + walkMeters + "m via " + job.Floor + " Main Corridor";
            s4.Legend.Invalidate();

            // Screens 5 and 8 + pause dialog
            s5.Header.SetTitle(job.Id + " • " + job.WardAndBed);
            s5.TimerCard.Ticket = job.Id + " (" + job.Priority + ")";
            s8.Header.SetTitle(job.Id + " • " + job.WardAndBed);
            pauseModalJobRef = job.Id + " (" + job.Ward + ")";
        }
    }
}
