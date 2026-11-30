using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TrustMaint.Models;

namespace TrustMaint.UI
{
    public static class StatusStyle
    {
        public static void Colors(string status, out Color fill, out Color fore, out Color border)
        {
            if (status == "In Progress") { fill = Theme.Amber100; fore = Theme.Amber800; border = Theme.Amber600; }
            else if (status == "Completed") { fill = Theme.Green100; fore = Theme.Green900; border = Theme.Green600; }
            else { fill = Theme.Slate100; fore = Theme.Slate900; border = Theme.Slate400; }
        }

        public static void Priority(bool urgent, out Color fill, out Color fore, out Color border, out string icon)
        {
            if (urgent) { fill = Theme.Red100; fore = Theme.Red800; border = Theme.Red600; icon = "⚠"; }
            else { fill = Theme.Blue100; fore = Theme.Blue800; border = Theme.Blue600; icon = "●"; }
        }

        /// <summary>Priority badge, job-id tag and status pill in a row. Returns the x after the last item.</summary>
        public static int DrawBadgeRow(Graphics g, Job job, int x, int cy, bool includeStatus)
        {
            Color f, fo, b; string icon;
            Priority(job.IsUrgent, out f, out fo, out b, out icon);
            x += Draw.Pill(g, job.Priority.ToUpperInvariant(), Theme.F(14, 800), f, fo, b, 1.5f, x, cy, 12, 5, 6, icon, Theme.Sym(14)) + 14;
            x += Draw.Pill(g, job.Id, Theme.F(16, 800), Theme.Slate100, Theme.Slate700, Theme.Slate300, 1f, x, cy, 10, 4, 6) + 14;
            if (includeStatus)
            {
                Colors(job.Status, out f, out fo, out b);
                x += Draw.Pill(g, "Status: " + job.Status, Theme.F(15, 700), f, fo, b, 1.5f, x, cy, 12, 4, 6) + 14;
            }
            return x;
        }
    }

    /// <summary>
    /// Job list card — the whole card is ONE tap target (no nested icons), redundant priority
    /// coding (colour + icon + text), urgent jobs get a red 10 px left border.
    /// </summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class JobCard : Painted, ITappable
    {
        public readonly Job Job;
        private bool _hover;
        private bool _titleInline;
        private int _topH;

        public JobCard(Job job, int width)
        {
            Job = job;
            Name = job.Id;
            Cursor = Cursors.Hand;
            Width = width;
            Height = MeasureHeight();
        }

        /// <summary>Re-measure for a new width (e.g. when the list gets a scrollbar).</summary>
        public void FitWidth(int width)
        {
            Width = width;
            Height = MeasureHeight();
        }

        private string Title { get { return Job.ShortFault + "."; } }
        private int ContentX { get { return 10 + 24; } }
        private int MainRight
        {
            get { return Width - 2 - 24 - (12 + Draw.Measure("›", Theme.F(32, 700)).Width) - 20; }
        }

        private int BadgesWidth()
        {
            Color f, fo, b; string icon;
            StatusStyle.Priority(Job.IsUrgent, out f, out fo, out b, out icon);
            return Draw.PillWidth(Job.Priority.ToUpperInvariant(), Theme.F(14, 800), 12, 1.5f, icon, Theme.Sym(14)) + 14 +
                   Draw.PillWidth(Job.Id, Theme.F(16, 800), 10, 1f) + 14;
        }

        private int MeasureHeight()
        {
            Font tf = Theme.F(19, 700);
            int titleX = ContentX + BadgesWidth();
            _titleInline = Draw.Measure(Title, tf).Width <= MainRight - titleX;
            _topH = 32;
            if (!_titleInline)
                _topH = 32 + 14 + Draw.MeasureWrapped(Title, tf, MainRight - ContentX).Height;
            int h = 2 + 18 + _topH + 10 + 31 + 18 + 2;
            return Math.Max(112, h);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);

            Color left = Job.IsUrgent ? Theme.Red600 : Theme.Blue600;
            Color fill = Job.IsUrgent ? Theme.Hex("#fffafa") : Color.White;
            Color border = _hover ? Theme.Slate500 : Theme.Slate300;

            // Outer shape: left accent colour, then the normal border, then the fill
            var r = new RectangleF(0, 0, Width, Height);
            Draw.FillRound(g, r, 12, border);
            using (var clip = Draw.RoundRect(r, 12))
            {
                g.SetClip(clip);
                g.SetClip(new RectangleF(0, 0, 14, Height), CombineMode.Intersect);
                using (var b = new SolidBrush(left)) g.FillRectangle(b, 0, 0, 14, Height);
                g.ResetClip();
            }
            using (var inner = Draw.RoundRect(new RectangleF(10, 2, Width - 12, Height - 4), 10))
            using (var b = new SolidBrush(fill))
                g.FillPath(b, inner);

            int top = 20;
            int cy = top + 16;
            int x = StatusStyle.DrawBadgeRow(g, Job, ContentX, cy, false);

            Font tf = Theme.F(19, 700);
            if (_titleInline)
                Draw.TextAt(g, Title, tf, Theme.Slate900, x, cy);
            else
                Draw.WrappedText(g, Title, tf, Theme.Slate900,
                                 new Rectangle(ContentX, top + 32 + 14, MainRight - ContentX, _topH - 46));

            // Bottom row: location, reported time, status pill
            int by = top + _topH + 10 + 15;
            Font bold = Theme.F(16, 700), semi = Theme.F(16, 600);
            string loc = Job.Building + " • " + Job.Floor + " • " + Job.Ward + (Job.HasBed ? " — " + Job.Bed : "");
            int bx = ContentX;
            bx += Draw.TextAt(g, "Location:", bold, Theme.Slate700, bx, by);
            bx += Draw.TextAt(g, " " + loc, semi, Theme.Slate700, bx, by) + 24;
            bx += Draw.TextAt(g, "Reported:", bold, Theme.Slate700, bx, by);
            bx += Draw.TextAt(g, " " + Job.ReportedTime, semi, Theme.Slate700, bx, by) + 24;
            Color sf, sfo, sb;
            StatusStyle.Colors(Job.Status, out sf, out sfo, out sb);
            Draw.Pill(g, "Status: " + Job.Status, Theme.F(15, 700), sf, sfo, sb, 1.5f, bx, by, 12, 4, 6);

            // Chevron
            Font chev = Theme.F(32, 700);
            Size cs = Draw.Measure("›", chev);
            Draw.TextAt(g, "›", chev, Theme.Slate600, Width - 2 - 24 - cs.Width, Height / 2 - 3);
        }
    }

    /// <summary>Collapsed floor-plan preview on Job Details — the whole card is one button.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class MapPreviewCard : Painted, ITappable
    {
        public Job Job;
        private bool _hover;

        public MapPreviewCard()
        {
            Cursor = Cursors.Hand;
            Name = "map-preview-card";
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            Draw.Box(g, new RectangleF(0, 0, Width, Height), 12, _hover ? Theme.Hex("#f0f9ff") : Theme.Slate50, Theme.Sky600, 2.5f);
            if (Job == null) return;

            int pad = 3 + 13; // border + 12/16 padding
            Font hf = Theme.F(14, 800);
            int headerY = 3 + 12;
            int headerH = Draw.Measure("A", hf).Height;
            Draw.TextAt(g, "FLOOR PLAN PREVIEW (COLLAPSED)", hf, Theme.Sky900, pad, headerY + headerH / 2);
            string right = Job.Floor + " • " + Job.Ward;
            int rw = Draw.Measure(right, hf).Width;
            Draw.TextAt(g, right, hf, Theme.Sky900, Width - pad - rw, headerY + headerH / 2);

            // CTA bar
            int ctaH = 8 + Draw.Measure("A", Theme.F(15, 800)).Height + 8;
            var cta = new RectangleF(pad, Height - 3 - 12 - ctaH, Width - pad * 2, ctaH);
            Draw.FillRound(g, cta, 8, Theme.Sky600);
            const string ctaText = "Tap to Expand Full-Screen Map";
            Font cf = Theme.F(15, 800);
            int iconW = Draw.Measure("⤢", Theme.Sym(16)).Width;
            int tw = iconW + 8 + Draw.Measure(ctaText, cf).Width;
            int cx = (int)(cta.X + (cta.Width - tw) / 2);
            int ccy = (int)(cta.Y + cta.Height / 2);
            cx += Draw.TextAt(g, "⤢", Theme.Sym(16), Color.White, cx, ccy) + 8;
            Draw.TextAt(g, ctaText, cf, Color.White, cx, ccy);

            // Map area
            int mapTop = headerY + headerH + 8;
            var mapRect = new RectangleF(pad, mapTop, Width - pad * 2, cta.Y - 8 - mapTop);
            Draw.Box(g, mapRect, 8, Color.White, Theme.Slate300, 1.5f);
            var inner = RectangleF.Inflate(mapRect, -6, -6);
            MapDrawing.DrawMini(g, inner, Job);
        }
    }

    /// <summary>Full-screen floor map canvas (not a tap target).</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class MapCanvas : Painted
    {
        public Job Job;

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            if (Job != null) MapDrawing.DrawFull(g, new RectangleF(0, 0, Width, Height), Job);
        }
    }

    /// <summary>"Additional Asset Info" tab cards.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class InfoCard : Painted
    {
        public string Title = "", Line1 = "", Line2 = "";
        public Color Line2Color = Theme.Slate600;

        public void Set(string title, string line1, string line2, Color line2Color)
        {
            Title = title; Line1 = line1; Line2 = line2; Line2Color = line2Color;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            Draw.Box(g, new RectangleF(0, 0, Width, Height), 12, Theme.Slate50, Theme.Slate300, 2);
            int x = 2 + 22, w = Width - 4 - 44, y = 2 + 18;
            Font tf = Theme.F(14, 800);
            Draw.TextAt(g, Title.ToUpperInvariant(), tf, Theme.Sky600, x, y + 10);
            y += Draw.Measure("A", tf).Height + 8;
            Font f1 = Theme.F(17, 600);
            Size s1 = Draw.MeasureWrapped(Line1, f1, w);
            Draw.WrappedText(g, Line1, f1, Theme.Slate900, new Rectangle(x, y, w, s1.Height + 2));
            y += s1.Height + 4;
            if (!string.IsNullOrEmpty(Line2))
                Draw.WrappedText(g, Line2, Theme.F(15, 600), Line2Color, new Rectangle(x, y, w, Height - y - 10));
        }
    }

    /// <summary>Red hazard isolation banner: badge + safety notes text.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class SafetyBanner : Painted
    {
        private const string BadgeText = "HAZARD ISOLATION";

        public SafetyBanner() { Text = ""; }

        private int BadgeWidth()
        {
            return Draw.PillWidth(BadgeText, Theme.F(15, 900), 12, 0, "⚠", Theme.Sym(15));
        }

        public int MeasureHeight(int width)
        {
            int textW = width - 15 - 20 - BadgeWidth() - 16 - 20;
            int th = Draw.MeasureWrapped(Text ?? "", Theme.F(17, 800), textW).Height;
            return Math.Max(36, th) + 28 + 6;
        }

        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            Draw.Box(g, new RectangleF(0, 0, Width, Height), 10, Theme.Red50, Theme.Red600, 3, 12);
            int x = 12 + 20;
            int cy = Height / 2;
            int bw = Draw.Pill(g, BadgeText, Theme.F(15, 900), Theme.Red600, Color.White, Theme.Red600, 0, x, cy, 12, 8, 8, "⚠", Theme.Sym(15));
            int tx = x + bw + 16;
            int tw = Width - 3 - 20 - tx;
            Size ts = Draw.MeasureWrapped(Text ?? "", Theme.F(17, 800), tw);
            Draw.WrappedText(g, Text ?? "", Theme.F(17, 800), Theme.Red900, new Rectangle(tx, cy - ts.Height / 2, tw, ts.Height + 2));
        }
    }

    public enum TimerLook { Idle, Running, Paused, Stopped }

    /// <summary>Central high-contrast elapsed timer readout + status pill + telemetry strip.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class TimerCard : Painted
    {
        public TimerLook Look = TimerLook.Running;
        public string Clock = "00:00:00";
        public string StartedAt = "--:--:--";
        public string PausedTotal = "00:00";
        public string Ticket = "JOB-204 (Urgent)";

        public TimerCard()
        {
            Name = "s5-timer-card";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);

            Color border = Theme.Slate300, fill = Color.White, clockColor = Theme.Slate900;
            if (Look == TimerLook.Running) border = Theme.Green600;
            if (Look == TimerLook.Paused) { border = Theme.Amber600; fill = Theme.Hex("#fffdf7"); clockColor = Theme.Amber800; }
            if (Look == TimerLook.Stopped) { border = Theme.Sky600; fill = Theme.Slate50; }
            Draw.Box(g, new RectangleF(0, 0, Width, Height), 16, fill, border, 2.5f);

            Font kickerF = Theme.F(15, 800);
            Font clockF = Theme.F(84, 900);
            int kickerH = Draw.Measure("A", kickerF).Height;
            int clockH = 92;
            int pillH = 38;
            int stripH = 6 + 2 + 14 + 69;
            int total = kickerH + 16 + clockH + 16 + pillH + 16 + stripH;
            int y = (Height - total) / 2;
            int cx = Width / 2;

            Draw.Text(g, "ACTIVE REPAIR ELAPSED TIME", kickerF, Theme.Slate600, new Rectangle(0, y, Width, kickerH),
                      TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);
            y += kickerH + 16;

            Size cs = Draw.Measure(Clock, clockF);
            TextRenderer.DrawText(g, Clock, clockF, new Point(cx - cs.Width / 2, y + clockH / 2 - cs.Height / 2), clockColor,
                                  TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            y += clockH + 16;

            DrawStatusPill(g, cx, y + pillH / 2);
            y += pillH + 16;

            // Telemetry strip
            int stripW = Math.Min(820, Width - 64 - 5);
            int sx = cx - stripW / 2;
            y += 6;
            using (var b = new SolidBrush(Theme.Slate200)) g.FillRectangle(b, sx, y, stripW, 2);
            y += 2 + 14;
            int cellW = (stripW - 32) / 3;
            DrawCell(g, new Rectangle(sx, y, cellW, 69), "TIMER STARTED AT", StartedAt);
            DrawCell(g, new Rectangle(sx + cellW + 16, y, cellW, 69), "EXCLUDED PAUSED TIME", PausedTotal);
            DrawCell(g, new Rectangle(sx + (cellW + 16) * 2, y, cellW, 69), "CURRENT FAULT TICKET", Ticket);
        }

        private void DrawStatusPill(Graphics g, int cx, int cy)
        {
            string text; Color fill, fore, border; bool dot = false; string icon = null;
            switch (Look)
            {
                case TimerLook.Running:
                    text = "RUNNING — LOGGING ACTIVE WORK"; fill = Theme.Green100; fore = Theme.Green900; border = Theme.Green600; dot = true; break;
                case TimerLook.Paused:
                    text = "PAUSED — ACTIVE WORK CLOCK FROZEN"; fill = Theme.Amber100; fore = Theme.Amber900; border = Theme.Amber600; icon = "⏸"; break;
                case TimerLook.Stopped:
                    text = "STOPPED — FINAL DURATION FROZEN"; fill = Theme.Sky100; fore = Theme.Sky900; border = Theme.Sky600; icon = "■"; break;
                default:
                    text = "NOT STARTED — AWAITING TIMER START"; fill = Theme.Slate100; fore = Theme.Slate700; border = Theme.Slate400; icon = "■"; break;
            }
            Font f = Theme.F(16, 800);
            int textW = Draw.Measure(text, f).Width;
            int lead = dot ? 12 + 10 : (icon != null ? Draw.Measure(icon, Theme.Sym(16)).Width + 8 : 0);
            int w = 20 + lead + textW + 20 + 4;
            var r = new RectangleF(cx - w / 2f, cy - 19, w, 38);
            Draw.Box(g, r, 19, fill, border, 2);
            int x = (int)r.X + 22;
            if (dot)
            {
                // pulsing live dot (CSS pulseDot 1.2s)
                double phase = (Environment.TickCount % 1200) / 1200.0;
                double k = (Math.Cos(phase * Math.PI * 2) + 1) / 2; // 1 -> 0 -> 1
                int alpha = (int)(255 * (0.35 + 0.65 * k));
                float size = (float)(12 * (0.85 + 0.15 * k));
                using (var b = new SolidBrush(Color.FromArgb(alpha, Theme.Green600)))
                    g.FillEllipse(b, x + (12 - size) / 2, cy - size / 2, size, size);
                x += 12 + 10;
            }
            else if (icon != null)
            {
                x += Draw.TextAt(g, icon, Theme.Sym(16), fore, x, cy) + 8;
            }
            Draw.TextAt(g, text, f, fore, x, cy);
        }

        private static void DrawCell(Graphics g, Rectangle r, string label, string value)
        {
            Draw.Box(g, r, 10, Theme.Slate50, Theme.Slate300, 1.5f);
            Draw.Text(g, label, Theme.F(13, 700), Theme.Slate500, new Rectangle(r.X, r.Y + 11, r.Width, 18),
                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            Draw.Text(g, value, Theme.F(18, 800), Theme.Slate900, new Rectangle(r.X, r.Y + 33, r.Width, 26),
                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    /// <summary>Pause-reason choice (92 px tall): icon box + title + subtitle.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class PauseChip : Painted, ITappable
    {
        public readonly string Reason, Sub, Icon;
        public bool Selected;
        private bool _hover;

        public PauseChip(string reason, string sub, string icon)
        {
            Reason = reason; Sub = sub; Icon = icon;
            Name = "pause-chip-" + reason;
            Cursor = Cursors.Hand;
            Height = 92;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            Color fill = Theme.Slate50, border = Theme.Slate400;
            if (_hover) { fill = Theme.Slate200; border = Theme.Slate600; }
            var r = new RectangleF(0, 0, Width, Height);
            if (Selected)
            {
                fill = Theme.Amber100; border = Theme.Amber600;
                Draw.FillRound(g, r, 14, Theme.Hex("#d97706", 0.24)); // focus ring
                r.Inflate(-3, -3);
            }
            Draw.Box(g, r, 12, fill, border, 2.5f);

            int cy = Height / 2;
            var ib = new RectangleF(r.X + 2.5f + 20, cy - 24, 48, 48);
            Draw.FillRound(g, ib, 10, Selected ? Theme.Amber600 : Theme.Slate200);
            Draw.Text(g, Icon, Theme.Sym(24), Selected ? Color.White : Theme.Slate900, Rectangle.Round(ib),
                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            // Title + subtitle (subtitle wraps like the HTML), centred vertically
            int tx = (int)ib.Right + 16;
            int tw = (int)(r.Right - 2.5f - 20) - tx;
            Font tf = Theme.F(19, 800), sf = Theme.F(14, 600);
            int th = Draw.Measure(Reason, tf).Height;
            int sh = Draw.MeasureWrapped(Sub, sf, tw).Height;
            int ty = cy - (th + 3 + sh) / 2;
            Draw.Text(g, Reason, tf, Theme.Slate900, new Rectangle(tx, ty, tw, th));
            Draw.WrappedText(g, Sub, sf, Theme.Slate600, new Rectangle(tx, ty + th + 3, tw, sh + 2));
        }
    }

    /// <summary>Map legend bar with the estimated walking distance pill.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class LegendBar : Painted
    {
        public string Distance = "Est. Walk: ~24m via Main Corridor";

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            Draw.Box(g, new RectangleF(0, 0, Width, Height), 12, Theme.Slate50, Theme.Slate300, 2);
            int cy = Height / 2;
            int x = 2 + 18;
            Font f = Theme.F(14, 700);

            // You are here dot
            using (var b = new SolidBrush(Theme.Hex("#bae6fd"))) g.FillEllipse(b, x, cy - 8, 16, 16);
            using (var b = new SolidBrush(Theme.Sky600)) g.FillEllipse(b, x + 3, cy - 5, 10, 10);
            x += 16 + 7;
            x += Draw.TextAt(g, "You are here (Lift Lobby)", f, Theme.Slate800, x, cy) + 16;

            using (var b = new SolidBrush(Theme.Hex("#fecaca"))) g.FillEllipse(b, x, cy - 8, 16, 16);
            using (var b = new SolidBrush(Theme.Red600)) g.FillEllipse(b, x + 3, cy - 5, 10, 10);
            x += 16 + 7;
            x += Draw.TextAt(g, "Fault Location Pin", f, Theme.Slate800, x, cy) + 16;

            using (var pen = MapDrawing.DashPen(Theme.Sky600, 4, 6, 4)) g.DrawLine(pen, x, cy, x + 28, cy);
            x += 28 + 7;
            x += Draw.TextAt(g, "Recommended Corridor Route", f, Theme.Slate800, x, cy) + 16;

            Draw.Box(g, new RectangleF(x, cy - 8, 22, 16), 4, Theme.Red50, Theme.Red600, 2.5f);
            x += 22 + 7;
            Draw.TextAt(g, "Highlighted Target Zone", f, Theme.Slate800, x, cy);

            Font pf = Theme.F(15, 800);
            int pw = Draw.PillWidth(Distance, pf, 14, 1.5f);
            Draw.Pill(g, Distance, pf, Theme.Sky100, Theme.Sky900, Theme.Sky600, 1.5f, Width - 2 - 18 - pw, cy, 14, 6, 8);
        }
    }
}
