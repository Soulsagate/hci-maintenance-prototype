using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using TrustMaint.Dialogs;
using TrustMaint.Logging;
using TrustMaint.Models;
using TrustMaint.Screens;
using TrustMaint.UI;

namespace TrustMaint
{
    /// <summary>
    /// Fullscreen host. One fixed 1280x800 "tablet" frame centred on the screen holds the six screens
    /// (UserControls). Logic is split into partial files that mirror the HTML script sections:
    ///   MainForm.Login.cs    — Screen 1
    ///   MainForm.JobList.cs  — Screen 2
    ///   MainForm.Details.cs  — Screens 3 + 4
    ///   MainForm.Timer.cs    — Screen 5 / State 7 + pause dialog
    ///   MainForm.Complete.cs — Screen 8
    ///   MainForm.Submit.cs   — summary dialog + undo toast
    ///   MainForm.Logging.cs  — test logger, hotkeys, results
    /// </summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public partial class MainForm : Form
    {
        /// <summary>Open the results panel automatically when the 10 s Undo window ends (off: the tester would see it).</summary>
        private static readonly bool AutoOpenResultsAfterUndoWindow = false;

        // Single source of truth
        private readonly AppState state = new AppState();
        private readonly List<Job> jobs;

        private readonly Panel frame;
        private readonly LoginScreen s1;
        private readonly JobListScreen s2;
        private readonly DetailsScreen s3;
        private readonly MapScreen s4;
        private readonly ActiveScreen s5;
        private readonly CompleteScreen s8;
        private readonly UndoToast undoToast;
        private readonly Dictionary<string, Control> screens;
        private string currentScreenId = "s1-login";

        // 250 ms timestamp polling loop (computes purely from the clock, like setInterval in the HTML)
        private readonly Timer tickTimer = new Timer { Interval = 250 };
        private readonly HotkeyFilter hotkeyFilter;

        public MainForm()
        {
            Text = "TrustMaint 12\" Tablet — Hospital Maintenance System";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            BackColor = Theme.Slate800;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;

            jobs = JobData.CreateJobs();

            frame = new Panel { Name = "app", Size = new Size(1280, 800), BackColor = Theme.Slate100 };
            Controls.Add(frame);

            s1 = new LoginScreen();
            s2 = new JobListScreen();
            s3 = new DetailsScreen();
            s4 = new MapScreen();
            s5 = new ActiveScreen();
            s8 = new CompleteScreen();
            screens = new Dictionary<string, Control>
            {
                { "s1-login", s1 }, { "s2-joblist", s2 }, { "s3-details", s3 },
                { "s4-map", s4 }, { "s5-active", s5 }, { "s8-complete", s8 }
            };
            foreach (Control screen in screens.Values)
            {
                screen.Location = Point.Empty;
                screen.Visible = screen == s1;
                frame.Controls.Add(screen);
            }

            undoToast = new UndoToast { Location = new Point((1280 - 1080) / 2, 800 - 32 - 120), Visible = false };
            frame.Controls.Add(undoToast);
            undoToast.BringToFront();

            WireEvents();

            Load += delegate
            {
                // Borderless + maximised; also set the bounds explicitly so it is always truly fullscreen
                Bounds = Screen.FromControl(this).Bounds;
                CenterFrame();
            };
            Resize += delegate { CenterFrame(); };
            tickTimer.Tick += delegate { UpdateTimerTickUI(); };
            tickTimer.Start();

            TapTracker.Frame = frame;
            TapTracker.Attach(this);
            hotkeyFilter = new HotkeyFilter(HandleHotkey);
            Application.AddMessageFilter(hotkeyFilter);

            RenderJobList();
        }

        /// <summary>Keep the fixed 1280x800 design centred, so the px sizes from the research still hold.</summary>
        private void CenterFrame()
        {
            frame.Location = new Point(Math.Max(0, (ClientSize.Width - frame.Width) / 2),
                                       Math.Max(0, (ClientSize.Height - frame.Height) / 2));
            Invalidate();
        }

        /// <summary>Tablet bezel around the frame (3 px dark border, radius 12).</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Draw.Smooth(e.Graphics);
            var r = new RectangleF(frame.Left - 3, frame.Top - 3, frame.Width + 6, frame.Height + 6);
            using (var path = Draw.RoundRect(r, 12))
            using (var pen = new Pen(Theme.Slate900, 3))
                e.Graphics.DrawPath(pen, path);
        }

        // =========================================================
        // NAVIGATION & OVERLAY CONTROLLERS
        // =========================================================
        private void ShowScreen(string id)
        {
            LogEvent("screen", id);
            Control target;
            if (!screens.TryGetValue(id, out target)) return;
            foreach (Control screen in screens.Values)
                if (screen != target) screen.Visible = false;
            target.Visible = true;
            target.BringToFront();
            if (undoToast.Visible) undoToast.BringToFront();
            currentScreenId = id;
        }

        /// <summary>Show the non-blocking undo toast (the only overlay that is a panel, not a dialog).</summary>
        private void ShowToastOverlay()
        {
            if (!undoToast.Visible) LogEvent("overlay-open", undoToast.Name);
            undoToast.Visible = true;
            undoToast.BringToFront();
        }

        private void HideToastOverlay()
        {
            // Only log if it was actually open (CommitAndDismissUndoToast runs on every job open)
            if (undoToast.Visible) LogEvent("overlay-close", undoToast.Name);
            undoToast.Visible = false;
        }

        /// <summary>Modal overlays: dimmed backdrop + ShowDialog() — blocks the screen behind until closed.</summary>
        private void RunDialog(DialogCard dialog)
        {
            LogEvent("overlay-open", dialog.Name);
            Rectangle frameBounds = frame.RectangleToScreen(frame.ClientRectangle);
            using (var backdrop = new Backdrop(frameBounds))
            {
                TapTracker.Attach(dialog);
                backdrop.Show(this);
                dialog.Place(frameBounds);
                dialog.ShowDialog(backdrop);
                backdrop.Close();
            }
            if (!Equals(dialog.Tag, "closed")) LogEvent("overlay-close", dialog.Name);
            Activate();
        }

        private void HideDialog(DialogCard dialog)
        {
            if (dialog == null || Equals(dialog.Tag, "closed")) return;
            LogEvent("overlay-close", dialog.Name);
            dialog.Tag = "closed";
            dialog.Close();
        }

        private void HideAllOverlays()
        {
            CommitAndDismissUndoToast();
            HideDialog(pauseDialog);
            HideDialog(summaryDialog);
        }

        // =========================================================
        // EVENT WIRING (the HTML onclick="" attributes)
        // =========================================================
        private void WireEvents()
        {
            // Screen 1
            s1.SessionBar.SwitchButton.Click += delegate { HandleLoginSwitchUser(); };
            s1.TogglePw.Click += delegate { TogglePasswordVisibility(); };
            s1.LoginButton.Click += delegate { HandleLoginSubmit(); };
            KeyEventHandler enterSubmits = (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; HandleLoginSubmit(); }
            };
            s1.UserInput.TextBox.KeyDown += enterSubmits;
            s1.PwInput.TextBox.KeyDown += enterSubmits;

            // Screen 2
            s2.Header.RightButton.Click += delegate { HandleSignOutToLogin(); };
            s2.Toast.CloseButton.Click += delegate { DismissLoginToast(); };
            s2.Toast.ReopenButton.Click += delegate { ReopenUndoneCompletion(); };
            s2.ChipAll.Click += delegate { SetJobFilter("All"); };
            s2.ChipUrgent.Click += delegate { SetJobFilter("Urgent"); };
            s2.ChipRoutine.Click += delegate { SetJobFilter("Routine"); };
            s2.List.JobTapped += SelectJob;
            s2.List.EmptyTapped += p => TapTracker.LogDeadTap(s2.List, p);

            // Screen 3
            s3.Header.RightButton.Click += delegate { ReturnToJobList(); };
            s3.Tabs.TabClicked += SwitchDetailsTab;
            s3.ReturnButton.Click += delegate { SwitchDetailsTab("fault"); };
            s3.MapPreview.Click += delegate { ShowScreen("s4-map"); };
            s3.Desc.EmptyTapped += p => TapTracker.LogDeadTap(s3.Desc, p);
            s3.SafetyRow.CheckedChanged += delegate { ToggleSafetyAcknowledgement(s3.SafetyRow.Checked); };
            s3.StartButton.Click += delegate { StartSelectedJob(); };

            // Screen 4
            s4.CloseButton.Click += delegate { ShowScreen("s3-details"); };

            // Screen 5
            s5.Header.RightButton.Click += delegate { BackToDetailsFromActive(); };
            s5.BannerStartButton.Click += delegate { StartOrResumeTimer(); };
            s5.ChangeReasonButton.Click += delegate { OpenPauseReasonModal(true); };
            s5.ResumeButton.Click += delegate { ResumeFromPaused(); };
            s5.PrimaryToggle.Click += delegate { HandlePrimaryTimerToggle(); };
            s5.StopComplete.Click += delegate { StopTimerAndProceedToComplete(); };

            // Screen 8
            s8.Header.RightButton.Click += delegate { ReturnToActiveFromComplete(); };
            for (int i = 0; i < s8.OverrideChips.Length; i++)
            {
                string reason = CompleteScreen.OverrideReasons[i];
                s8.OverrideChips[i].Click += delegate { SelectZeroOverrideReason(reason); };
            }
            s8.NotesInput.TextBox.TextChanged += delegate
            {
                if (!suppressNotesEvent) HandleNotesInput(s8.NotesInput.TextBox.Text);
            };
            s8.NotesDone.Click += delegate { ConfirmNotesDone(); };
            s8.CaptureButton.Click += delegate { CaptureRepairPhoto(); };
            s8.RetakeButton.Click += delegate { RetakeRepairPhoto(); };
            s8.RemoveButton.Click += delegate { RemoveRepairPhoto(); };
            s8.SubmitButton.Click += delegate { OpenSubmitSummaryOverlay(); };

            // Undo toast
            undoToast.UndoButton.Click += delegate { UndoJobSubmission(); };
            undoToast.DismissButton.Click += delegate { CommitAndDismissUndoToast(); };
        }

        // =========================================================
        // KEYBOARD: Esc exits (never get stuck) and moderator hotkeys — both via HotkeyFilter.
        // =========================================================
        /// <summary>Second route for the moderator hotkeys when a control in this form has focus.</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys code = keyData & Keys.KeyCode;
            bool ctrlShift = (keyData & Keys.Modifiers) == (Keys.Control | Keys.Shift);
            if (ctrlShift && (code == Keys.S || code == Keys.E || code == Keys.L))
            {
                HandleHotkey(code);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Don't lose an in-progress session if the app is closed mid-test
            if (TestSession.Active)
            {
                LogEvent("app-exit");
                SaveSession();
            }
            Application.RemoveMessageFilter(hotkeyFilter);
            base.OnFormClosing(e);
        }

        private Job SelectedJob
        {
            get { return jobs.FirstOrDefault(j => j.Id == state.SelectedJobId) ?? jobs[0]; }
        }
    }
}
