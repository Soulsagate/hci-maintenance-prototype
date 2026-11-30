using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using TrustMaint.UI;

namespace TrustMaint.Dialogs
{
    /// <summary>Dark translucent layer behind a modal dialog (the HTML overlay background).</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class Backdrop : Form
    {
        public Backdrop(Rectangle screenBounds)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Theme.Slate900;
            Opacity = 0.72;
            Bounds = screenBounds;
            Name = "overlay-backdrop";
        }
    }

    /// <summary>Borderless rounded dialog card (3 px dark border, radius 16). Opened with ShowDialog().</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class DialogCard : Form
    {
        public DialogCard()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Color.White;
            DoubleBuffered = true;
        }

        /// <summary>Centre on the 1280x800 frame and round the corners.</summary>
        public void Place(Rectangle frameScreenBounds)
        {
            Location = new Point(frameScreenBounds.X + (frameScreenBounds.Width - Width) / 2,
                                 frameScreenBounds.Y + (frameScreenBounds.Height - Height) / 2);
            using (var path = Draw.RoundRect(new RectangleF(0, 0, Width, Height), 16))
                Region = new Region(path);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Draw.Smooth(e.Graphics);
            using (var path = Draw.RoundRect(new RectangleF(1.5f, 1.5f, Width - 3, Height - 3), 15))
            using (var pen = new Pen(Theme.Slate900, 3))
                e.Graphics.DrawPath(pen, path);
            base.OnPaint(e);
        }

        protected static PillLabel RequiredPill(string text, Color fill, Color fore, Color border)
        {
            var p = new PillLabel(text.ToUpperInvariant(), 13, 800) { PadX = 12, PadY = 5 };
            p.Colors(fill, fore, border, 1.5f);
            p.FitSize();
            return p;
        }

        /// <summary>Title + pill + 2 px divider, like .pause-modal-header. Returns the y below it.</summary>
        protected int AddHeader(string title, PillLabel pill, int x, int y, int w)
        {
            var t = Ui.Label(title, 24, 900, Theme.Slate900);
            t.Location = new Point(x, y);
            Controls.Add(t);
            int h = Math.Max(t.PreferredHeight, pill.Height);
            pill.Location = new Point(x + w - pill.Width, y + (h - pill.Height) / 2);
            Controls.Add(pill);
            var line = new Panel { BackColor = Theme.Slate200, Bounds = new Rectangle(x, y + h + 14, w, 2) };
            Controls.Add(line);
            return line.Bottom;
        }
    }

    /// <summary>OVERLAY 1 (STATE 6): mandatory pause reason. Confirm stays locked until a reason is picked.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class PauseReasonForm : DialogCard
    {
        public readonly List<PauseChip> Chips = new List<PauseChip>();
        public readonly TmButton ConfirmButton;
        public event Action<string> ReasonPicked;
        public event Action ConfirmClicked;

        public PauseReasonForm(string jobRef)
        {
            Name = "overlay-pause-modal";
            const int x = 37, w = 686;
            Width = 760;

            int y = AddHeader("PAUSE TIMER — Select Reason (Required)",
                              RequiredPill("Mandatory Selection", Theme.Amber100, Theme.Amber800, Theme.Amber600), x, 33, w);
            y += 22;

            var intro = Ui.Wrapped("Choose the reason for pausing active work on " + jobRef +
                                   ". Downtime is logged separately from repair duration:", 16, 600, Theme.Slate700, w);
            intro.Location = new Point(x, y);
            Controls.Add(intro);
            y += intro.Height + 22;

            string[,] reasons =
            {
                { "Collecting parts", "Estates stores / valve spare retrieval", "\U0001F527" },
                { "Awaiting access", "Clinical procedure / ward bay occupied", "\U0001F6AA" },
                { "Break", "Scheduled shift rest or meal break", "☕" },
                { "Other", "Supervisor call or unlisted delay", "•••" }
            };
            int chipW = (w - 18) / 2;
            for (int i = 0; i < 4; i++)
            {
                var chip = new PauseChip(reasons[i, 0], reasons[i, 1], reasons[i, 2]);
                chip.SetBounds(x + (i % 2) * (chipW + 18), y + (i / 2) * (92 + 18), chipW, 92);
                string reason = reasons[i, 0];
                chip.Click += delegate { if (ReasonPicked != null) ReasonPicked(reason); };
                Chips.Add(chip);
                Controls.Add(chip);
            }
            y += 92 * 2 + 18 + 22;

            ConfirmButton = new TmButton("Confirm Pause (Select a Reason Above)", BtnStyle.Warning, 20, 800) { Name = "btn-confirm-pause" };
            ConfirmButton.SetBounds(x, y, w, 68);
            ConfirmButton.Click += delegate { if (ConfirmClicked != null) ConfirmClicked(); };
            Controls.Add(ConfirmButton);
            Height = y + 68 + 33;
        }

        /// <summary>updatePauseModalSelectionUI()</summary>
        public void UpdateSelection(string pending)
        {
            foreach (PauseChip c in Chips)
            {
                c.Selected = c.Reason == pending;
                c.Invalidate();
            }
            ConfirmButton.Locked = string.IsNullOrEmpty(pending);
            ConfirmButton.Text = string.IsNullOrEmpty(pending)
                ? "Confirm Pause (Select a Reason Above)"
                : "Confirm Pause — " + pending;
        }
    }

    /// <summary>Value cell of a summary row: text runs, an optional second line, or an amber/green flag.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class SummaryValue : Painted
    {
        private string _bold = "", _rest = "", _sub = "";
        private string _flagIcon, _flagText;
        private bool _flagGreen, _restSmall;

        /// <summary>Bold run + normal run on one line, optional grey second line. restSmall = 15 px grey run.</summary>
        public void SetText(string bold, string rest, string sub, bool restSmall = false)
        {
            _bold = bold ?? ""; _rest = rest ?? ""; _sub = sub ?? ""; _restSmall = restSmall; _flagText = null;
            Invalidate();
        }

        public void SetFlag(bool green, string icon, string text)
        {
            _flagGreen = green; _flagIcon = icon; _flagText = text;
            Invalidate();
        }

        private bool RunsFit()
        {
            return Draw.Measure(_bold, Theme.F(17, 800)).Width + Draw.Measure(_rest, RestFont).Width <= Width;
        }

        private Font RestFont { get { return _restSmall ? Theme.F(15, 600) : Theme.F(17, 700); } }

        public int MeasureHeight(int width)
        {
            Width = width;
            if (_flagText != null)
                return Draw.MeasureWrapped(_flagText, Theme.F(16, 800), width - 28 - 4 - 24).Height + 16 + 4;
            int h = RunsFit()
                ? Draw.Measure("Ag", Theme.F(17, 700)).Height
                : Draw.MeasureWrapped(_bold + _rest, Theme.F(17, 700), width).Height;
            if (_sub.Length > 0) h += 2 + Draw.MeasureWrapped(_sub, Theme.F(14, 400), width).Height;
            return h + 2;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            if (_flagText != null)
            {
                Color fill = _flagGreen ? Theme.Green100 : Theme.Amber100;
                Color border = _flagGreen ? Theme.Green600 : Theme.Amber600;
                Color fore = _flagGreen ? Theme.Green900 : Theme.Amber800;
                Font f = Theme.F(16, 800);
                int textW = Draw.MeasureWrapped(_flagText, f, Width - 28 - 4 - 24).Width;
                int boxW = Math.Min(Width, 14 + 24 + textW + 14 + 4);
                Draw.Box(g, new RectangleF(0, 0, boxW, Height), 8, fill, border, 2);
                Draw.TextAt(g, _flagIcon, Theme.Sym(16), fore, 16, 8 + 11);
                Draw.WrappedText(g, _flagText, f, fore, new Rectangle(16 + 24, 8 + 2, boxW - 40 - 14, Height - 12));
                return;
            }
            int lineH = Draw.Measure("Ag", Theme.F(17, 700)).Height;
            int y;
            if (RunsFit())
            {
                int x = Draw.TextAt(g, _bold, Theme.F(17, 800), Theme.Slate900, 0, lineH / 2 + 1);
                Draw.TextAt(g, _rest, RestFont, _restSmall ? Theme.Slate600 : Theme.Slate900, x, lineH / 2 + 1);
                y = lineH + 2;
            }
            else
            {
                Size s = Draw.MeasureWrapped(_bold + _rest, Theme.F(17, 700), Width);
                Draw.WrappedText(g, _bold + _rest, Theme.F(17, 700), Theme.Slate900, new Rectangle(0, 0, Width, s.Height + 2));
                y = s.Height + 2;
            }
            if (_sub.Length > 0)
                Draw.WrappedText(g, _sub, Theme.F(14, 400), Theme.Slate600, new Rectangle(0, y, Width, Height - y));
        }
    }

    /// <summary>OVERLAY 2 (STATE 9): pre-submit review — job, duration, notes, photo — then Cancel &amp; Edit / Confirm.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class SubmitSummaryForm : DialogCard
    {
        public readonly SummaryValue JobValue = new SummaryValue();
        public readonly SummaryValue DurationValue = new SummaryValue();
        public readonly SummaryValue NotesValue = new SummaryValue();
        public readonly SummaryValue PhotoValue = new SummaryValue();
        public readonly TmButton CancelEditButton, ConfirmButton;
        private readonly Box _rows;
        private readonly int _rowsTop;
        private const int X = 37, W = 706;

        public SubmitSummaryForm()
        {
            Name = "overlay-submit-summary";
            Width = 780;
            int y = AddHeader("CONFIRM SUBMISSION — Review Record",
                              RequiredPill("Pre-Submit Gate", Theme.Sky100, Theme.Sky900, Theme.Sky600), X, 31, W);
            _rowsTop = y + 18;
            _rows = new Box { Fill = Color.White, Border = Theme.Slate300, BorderWidth = 2, Radius = 12 };
            Controls.Add(_rows);

            CancelEditButton = new TmButton("← Cancel & Edit", BtnStyle.Secondary, 18, 700) { Name = "btn-summary-cancel" };
            ConfirmButton = new TmButton("Confirm Submit", BtnStyle.Success, 19, 700) { Icon = "✓", Name = "btn-confirm-submit" };
            Controls.Add(CancelEditButton);
            Controls.Add(ConfirmButton);
        }

        /// <summary>Lay out the four rows after their values are set.</summary>
        public void LayoutRows()
        {
            _rows.Controls.Clear();
            var items = new[]
            {
                Tuple.Create("JOB & LOCATION", JobValue),
                Tuple.Create("LOGGED DURATION", DurationValue),
                Tuple.Create("REPAIR NOTES", NotesValue),
                Tuple.Create("PHOTO EVIDENCE", PhotoValue)
            };
            int valueX = 2 + 18 + 180 + 16;
            int valueW = W - valueX - 2 - 18;
            int y = 2;
            for (int i = 0; i < items.Length; i++)
            {
                int vh = items[i].Item2.MeasureHeight(valueW);
                int rowH = Math.Max(vh, 20) + 28;
                var label = Ui.Label(items[i].Item1, 14, 800, Theme.Slate600);
                label.Location = new Point(2 + 18, y + (rowH - label.PreferredHeight) / 2);
                items[i].Item2.SetBounds(valueX, y + (rowH - vh) / 2, valueW, vh);
                _rows.Controls.Add(label);
                _rows.Controls.Add(items[i].Item2);
                y += rowH;
                if (i < items.Length - 1)
                {
                    _rows.Controls.Add(new Panel { BackColor = Theme.Slate200, Bounds = new Rectangle(2, y, W - 4, 2) });
                    y += 2;
                }
            }
            _rows.SetBounds(X, _rowsTop, W, y + 2);

            int by = _rows.Bottom + 18 + 4;
            int cancelW = (int)Math.Round((W - 18) / 2.35);
            CancelEditButton.SetBounds(X, by, cancelW, 66);
            ConfirmButton.SetBounds(X + cancelW + 18, by, W - cancelW - 18, 66);
            Height = by + 66 + 31;
        }
    }

    /// <summary>Moderator prompt for the participant ID (WinForms has no built-in input box).</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class ParticipantPromptForm : Form
    {
        public string ParticipantId { get { return _box.Text.Trim(); } }
        private readonly TextBox _box;

        public ParticipantPromptForm()
        {
            Text = "Start test session";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            ClientSize = new Size(380, 140);
            Font = Theme.F(15, 400);

            var label = new Label { Text = "Participant ID (e.g. P3)", AutoSize = true, Location = new Point(16, 16) };
            _box = new TextBox { Location = new Point(16, 46), Width = 348 };
            var ok = new Button { Text = "Start", DialogResult = DialogResult.OK, Location = new Point(188, 90), Size = new Size(84, 34) };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(280, 90), Size = new Size(84, 34) };
            Controls.AddRange(new Control[] { label, _box, ok, cancel });
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }
}
