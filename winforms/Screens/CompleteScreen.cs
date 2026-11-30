using System;
using System.Drawing;
using System.Windows.Forms;
using TrustMaint.UI;

namespace TrustMaint.Screens
{
    /// <summary>Pinned job ID / fault / location strip (dark blue).</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class PinnedJobBar : Painted
    {
        public string JobId = "JOB-204", Fault = "Oxygen Valve Leak", LocationText = "", Asset = "";

        public PinnedJobBar() { BackColor = Theme.Sky900; }

        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.Sky900); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            using (var b = new SolidBrush(Theme.Sky600)) g.FillRectangle(b, 0, Height - 3, Width, 3);
            int cy = (Height - 3) / 2;
            int x = 28;
            x += Draw.Pill(g, JobId, Theme.F(15, 900), Color.White, Theme.Slate900, Color.White, 0, x, cy, 10, 4, 6) + 14;
            Font f = Theme.F(17, 800);
            x += Draw.TextAt(g, Fault, f, Color.White, x, cy) + 14;
            x += Draw.TextAt(g, "|", f, Theme.Hex("#7dd3fc"), x, cy) + 14;
            Draw.TextAt(g, LocationText, f, Color.White, x, cy);

            Font tf = Theme.F(14, 700);
            int w = Draw.PillWidth(Asset, tf, 12, 0);
            Draw.Pill(g, Asset, tf, Theme.Sky600, Color.White, Theme.Sky600, 0, Width - 28 - w, cy, 12, 5, 6);
        }
    }

    /// <summary>Frozen duration summary strip (amber when 00:00:00 is logged).</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class DurationStrip : Painted
    {
        public string Logged = "00:00:00", Paused = "00:00";
        public bool ZeroWarning;

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            Draw.Box(g, new RectangleF(0, 0, Width, Height), 12,
                     ZeroWarning ? Theme.Amber50 : Color.White, ZeroWarning ? Theme.Amber600 : Theme.Slate300, 2);
            int cy = Height / 2;
            int x = 2 + 20;
            Font lf = Theme.F(14, 800);
            x += Draw.TextAt(g, "LOGGED DURATION:", lf, Theme.Slate600, x, cy) + 10;
            x += Draw.TextAt(g, Logged, Theme.F(26, 900), ZeroWarning ? Theme.Amber700 : Theme.Slate900, x, cy) + 24;
            x += Draw.TextAt(g, "PAUSED EXCLUDED:", lf, Theme.Slate600, x, cy) + 10;
            Draw.TextAt(g, Paused, Theme.F(20, 900), ZeroWarning ? Theme.Amber700 : Theme.Slate600, x, cy);

            string pill = ZeroWarning ? "00:00:00 Logged — Override Required" : "Timer Stopped & Locked";
            string icon = ZeroWarning ? "⚠" : "■";
            Color fill = ZeroWarning ? Theme.Amber100 : Theme.Sky100;
            Color fore = ZeroWarning ? Theme.Amber900 : Theme.Sky900;
            Color border = ZeroWarning ? Theme.Amber600 : Theme.Sky600;
            Font pf = Theme.F(16, 800);
            int w = Draw.PillWidth(pill, pf, 20, 2, icon, Theme.Sym(16));
            Draw.Pill(g, pill, pf, fill, fore, border, 2, Width - 2 - 20 - w, cy, 20, 8, 19, icon, Theme.Sym(16));
        }
    }

    /// <summary>STATE 8: Complete job — notes, photo evidence, mandatory 00:00 override, submit gate.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class CompleteScreen : UserControl
    {
        public readonly HeaderBar Header;
        public readonly PinnedJobBar Pinned;
        public readonly DurationStrip Duration;

        public readonly Box OverridePanel;
        public readonly Label OverrideTitle;
        public readonly TmButton[] OverrideChips = new TmButton[3];
        public static readonly string[] OverrideReasons =
        {
            "Forgot to start timer (work completed)",
            "Quick visual inspection / under 1s",
            "Fault already cleared on arrival"
        };

        public readonly Box NotesCard;
        public readonly PillLabel NotesSavedBadge;
        public readonly InputBox NotesInput;
        public readonly Label NotesCharCount;
        public readonly TmButton NotesDone;

        public readonly Box PhotoCard;
        public readonly Label PhotoMeta;
        public readonly Box PhotoEmpty;
        public readonly TmButton CaptureButton;
        public readonly Panel PhotoAttached;
        public readonly PictureBox PhotoPreview;
        public readonly Box PhotoPreviewFrame;
        public readonly Box PhotoBadgeRow;
        public readonly Label PhotoBadgeText, PhotoFileMeta;
        public readonly TmButton RetakeButton, RemoveButton;

        public readonly TmButton SubmitButton;

        private readonly Label _notesHead, _photoHead, _photoIcon, _photoMsg, _photoMsgSub;
        private readonly PillLabel _requiredPill;

        public CompleteScreen()
        {
            Name = "s8-complete";
            Size = new Size(1280, 800);
            BackColor = Theme.Slate100;

            var back = new TmButton("← Back to Active Job", BtnStyle.HeaderSwitch, 16, 700) { Name = "btn-back-to-active" };
            back.Width = back.PreferredWidth(20);
            Header = new HeaderBar("COMPLETE JOB", "JOB-204 • Ward 3B - Bed 4", back);
            Header.SetBounds(0, 0, 1280, 78);

            Pinned = new PinnedJobBar();
            Pinned.SetBounds(0, 78, 1280, 56);

            Duration = new DurationStrip { Name = "s8-duration-strip" };
            Duration.SetBounds(28, 150, 1224, 66);

            // --- 00:00 override panel ---
            OverridePanel = new Box { Fill = Theme.Amber100, Border = Theme.Amber600, BorderWidth = 2.5f, LeftBorder = 10, Radius = 12, Visible = false, Name = "s8-zero-override-panel" };
            OverrideTitle = Ui.Label("", 16, 800, Theme.Amber900);
            OverrideTitle.Location = new Point(10 + 18, 2 + 12 + 2);
            _requiredPill = new PillLabel("4.1 / 4.2 (A8) CHECK", 13, 800) { PadX = 12, PadY = 5 };
            _requiredPill.Colors(Theme.Amber100, Theme.Amber800, Theme.Amber600, 1.5f);
            _requiredPill.FitSize();
            _requiredPill.Location = new Point(1224 - 3 - 18 - _requiredPill.Width, 2 + 12);
            OverridePanel.Controls.Add(OverrideTitle);
            OverridePanel.Controls.Add(_requiredPill);
            int chipW = (1224 - 10 - 3 - 36 - 24) / 3;
            for (int i = 0; i < 3; i++)
            {
                OverrideChips[i] = new TmButton(OverrideReasons[i], BtnStyle.OverrideChip, 15, 700) { WrapText = true, Name = "override-chip-" + (i + 1) };
                OverrideChips[i].SetBounds(10 + 18 + i * (chipW + 12), 2 + 12 + 28 + 10, chipW, 60);
                OverridePanel.Controls.Add(OverrideChips[i]);
            }

            // --- Notes card ---
            NotesCard = new Box { Fill = Color.White, Border = Theme.Slate300, BorderWidth = 2, Radius = 12, Name = "notes-card" };
            _notesHead = Ui.Label("Repair Notes & Parts Used", 17, 800, Theme.Slate900);
            NotesSavedBadge = new PillLabel("Notes Saved", 14, 800) { Icon = "✓", PadX = 10, PadY = 4, Visible = false, Name = "s8-notes-saved-badge" };
            NotesSavedBadge.Colors(Theme.Green100, Theme.Green700, Theme.Green600, 1.5f);
            NotesSavedBadge.FitSize();
            NotesInput = new InputBox(true, 18, 16, 14) { Name = "s8-notes-input" };
            NotesCharCount = Ui.Label("0 characters entered", 14, 600, Theme.Slate600);
            NotesDone = new TmButton("Done", BtnStyle.Secondary) { Icon = "✓", Name = "btn-notes-done" };
            NotesDone.Width = NotesDone.PreferredWidth();
            NotesCard.Controls.AddRange(new Control[] { _notesHead, NotesSavedBadge, NotesInput, NotesCharCount, NotesDone });

            // --- Photo card ---
            PhotoCard = new Box { Fill = Color.White, Border = Theme.Slate300, BorderWidth = 2, Radius = 12, Name = "photo-card" };
            _photoHead = Ui.Label("Photographic Evidence", 17, 800, Theme.Slate900);
            PhotoMeta = Ui.Label("Auto-attaches on capture", 14, 700, Theme.Slate600);

            PhotoEmpty = new Box { Fill = Theme.Slate50, Border = Theme.Slate400, BorderWidth = 2.5f, Radius = 12, Dashed = true, Name = "s8-photo-empty" };
            _photoIcon = new Label { Text = "\U0001F4F7", Font = Theme.Sym(42), ForeColor = Theme.Slate700, BackColor = Color.Transparent, AutoSize = true };
            _photoMsg = Ui.Label("No completion photo attached yet.", 16, 700, Theme.Slate700);
            _photoMsgSub = Ui.Label("Captured images auto-attach directly to this ticket.", 14, 600, Theme.Slate500);
            CaptureButton = new TmButton("Capture & Auto-Attach Photo", BtnStyle.Primary) { Icon = "\U0001F4F7", Name = "btn-capture-photo" };
            PhotoEmpty.Controls.AddRange(new Control[] { _photoIcon, _photoMsg, _photoMsgSub, CaptureButton });

            PhotoAttached = new Panel { BackColor = Color.White, Visible = false, Name = "s8-photo-attached" };
            PhotoPreviewFrame = new Box { Fill = Theme.Slate900, Border = Theme.Green600, BorderWidth = 2, Radius = 10 };
            PhotoPreview = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom, BackColor = Theme.Slate900, Name = "s8-photo-preview" };
            PhotoPreviewFrame.Controls.Add(PhotoPreview);
            PhotoBadgeRow = new Box { Fill = Theme.Green100, Border = Theme.Green600, BorderWidth = 2, Radius = 8 };
            PhotoBadgeText = Ui.Label("✓ 1 photo attached", 15, 800, Theme.Green900);
            PhotoFileMeta = Ui.Label("Auto-attached", 13, 400, Theme.Green800);
            PhotoBadgeRow.Controls.Add(PhotoBadgeText);
            PhotoBadgeRow.Controls.Add(PhotoFileMeta);
            RetakeButton = new TmButton("Retake", BtnStyle.Secondary) { Icon = "↻", Name = "btn-retake-photo" };
            RemoveButton = new TmButton("Remove", BtnStyle.Danger) { Icon = "✕", Name = "btn-remove-photo" };
            PhotoAttached.Controls.AddRange(new Control[] { PhotoPreviewFrame, PhotoBadgeRow, RetakeButton, RemoveButton });
            PhotoCard.Controls.AddRange(new Control[] { _photoHead, PhotoMeta, PhotoEmpty, PhotoAttached });

            // --- Submit gate ---
            SubmitButton = new TmButton("Review & Submit Job →", BtnStyle.Success, 20, 800) { Name = "btn-s8-submit-job" };
            SubmitButton.SetBounds(28, 712, 1224, 68);

            Controls.AddRange(new Control[] { Header, Pinned, Duration, OverridePanel, NotesCard, PhotoCard, SubmitButton });
            Relayout();
        }

        private bool _overrideShown;

        public bool OverrideShown
        {
            get { return _overrideShown; }
            set { _overrideShown = value; OverridePanel.Visible = value; Relayout(); }
        }

        public void Relayout()
        {
            int y = 150 + 66 + 14;
            if (_overrideShown)
            {
                OverridePanel.SetBounds(28, y, 1224, 2 + 12 + 28 + 10 + 60 + 12 + 3);
                y += OverridePanel.Height + 14;
            }
            int gridH = Math.Max(200, 712 - 14 - y);
            NotesCard.SetBounds(28, y, 644, gridH);
            PhotoCard.SetBounds(28 + 644 + 20, y, 560, gridH);
            LayoutNotes();
            LayoutPhoto();
        }

        private void LayoutNotes()
        {
            int w = NotesCard.Width, h = NotesCard.Height;
            const int px = 22;
            _notesHead.Location = new Point(px, 18);
            NotesSavedBadge.Location = new Point(w - px - NotesSavedBadge.Width, 16);
            int footerY = h - 18 - 60;
            NotesDone.SetBounds(w - px - NotesDone.Width, footerY, NotesDone.Width, 60);
            NotesCharCount.Location = new Point(px, footerY + (60 - NotesCharCount.PreferredHeight) / 2);
            int top = 18 + 24 + 12;
            NotesInput.SetBounds(px, top, w - px * 2, footerY - 12 - top);
        }

        private void LayoutPhoto()
        {
            int w = PhotoCard.Width, h = PhotoCard.Height;
            const int px = 22;
            int iw = w - px * 2;
            _photoHead.Location = new Point(px, 18);
            PhotoMeta.Location = new Point(w - px - PhotoMeta.PreferredWidth, 20);
            int top = 18 + 24 + 12;
            int bodyH = h - 18 - top;

            // Empty state, content centred
            PhotoEmpty.SetBounds(px, top, iw, bodyH);
            int btnW = Math.Min(iw - 44, 340);
            int contentH = _photoIcon.PreferredHeight + 14 + _photoMsg.PreferredHeight + 2 + _photoMsgSub.PreferredHeight + 14 + 60;
            int y = Math.Max(10, (bodyH - contentH) / 2);
            _photoIcon.Location = new Point((iw - _photoIcon.PreferredWidth) / 2, y);
            y += _photoIcon.PreferredHeight + 14;
            _photoMsg.Location = new Point((iw - _photoMsg.PreferredWidth) / 2, y);
            y += _photoMsg.PreferredHeight + 2;
            _photoMsgSub.Location = new Point((iw - _photoMsgSub.PreferredWidth) / 2, y);
            y += _photoMsgSub.PreferredHeight + 14;
            CaptureButton.SetBounds((iw - btnW) / 2, y, btnW, 60);

            // Attached state: preview, badge row, Retake / Remove
            PhotoAttached.SetBounds(px, top, iw, bodyH);
            int actionY = bodyH - 60;
            int half = (iw - 14) / 2;
            RetakeButton.SetBounds(0, actionY, half, 60);
            RemoveButton.SetBounds(half + 14, actionY, iw - half - 14, 60);
            int badgeH = 37;
            PhotoBadgeRow.SetBounds(0, actionY - 12 - badgeH, iw, badgeH);
            PhotoBadgeText.Location = new Point(16, (badgeH - PhotoBadgeText.PreferredHeight) / 2);
            PhotoFileMeta.Location = new Point(iw - 16 - PhotoFileMeta.PreferredWidth, (badgeH - PhotoFileMeta.PreferredHeight) / 2);
            PhotoPreviewFrame.SetBounds(0, 0, iw, PhotoBadgeRow.Top - 12);
            PhotoPreview.SetBounds(4, 4, iw - 8, PhotoPreviewFrame.Height - 8);
        }

        /// <summary>Re-align the right-hand labels after their text changes.</summary>
        public void RealignPhotoLabels()
        {
            PhotoMeta.Location = new Point(PhotoCard.Width - 22 - PhotoMeta.PreferredWidth, 20);
            PhotoFileMeta.Location = new Point(PhotoBadgeRow.Width - 16 - PhotoFileMeta.PreferredWidth,
                                               (PhotoBadgeRow.Height - PhotoFileMeta.PreferredHeight) / 2);
        }
    }
}
