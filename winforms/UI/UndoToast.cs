using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TrustMaint.UI
{
    /// <summary>
    /// OVERLAY 3 (STATE 10): non-blocking confirmation toast with a big UNDO button and a 10-second
    /// draining progress bar. It is only a panel at the bottom, so the Job List stays usable.
    /// </summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class UndoToast : Painted
    {
        public string Title = "JOB-204 Completed (10s...)";
        public string Sub = "Record queued for hospital audit log • Tap UNDO within 10s to revert closure";
        public double Progress = 1.0; // 1 -> 0
        public readonly TmButton UndoButton;
        public readonly TmButton DismissButton;

        public UndoToast()
        {
            Name = "overlay-undo-toast";
            Size = new Size(1080, 120);
            UndoButton = new TmButton("UNDO", BtnStyle.Undo, 19, 900) { Icon = "↶", Name = "btn-undo", Height = 68 };
            UndoButton.Width = System.Math.Max(156, UndoButton.PreferredWidth());
            DismissButton = new TmButton("Dismiss", BtnStyle.Secondary) { Name = "btn-undo-dismiss" };
            DismissButton.Width = DismissButton.PreferredWidth();
            Controls.Add(UndoButton);
            Controls.Add(DismissButton);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (UndoButton == null || DismissButton == null) return;
            int cy = 3 + 52;
            DismissButton.Location = new Point(Width - 3 - 26 - DismissButton.Width, cy - DismissButton.Height / 2);
            UndoButton.Location = new Point(DismissButton.Left - 14 - UndoButton.Width, cy - UndoButton.Height / 2);
        }

        public void SetProgress(string title, double progress)
        {
            Title = title;
            Progress = progress;
            Invalidate(new Rectangle(0, 0, UndoButton.Left, Height));
            Invalidate(new Rectangle(0, Height - 16, Width, 16));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            var r = new RectangleF(0, 0, Width, Height);
            Draw.Box(g, r, 14, Theme.Slate900, Theme.Hex("#22c55e"), 3);

            // Progress track + gradient fill, clipped to the card's rounded inner shape
            using (var clip = Draw.RoundRect(new RectangleF(3, 3, Width - 6, Height - 6), 11))
            {
                g.SetClip(clip);
                var track = new RectangleF(3, 3 + 104, Width - 6, 10);
                using (var b = new SolidBrush(Theme.Slate800)) g.FillRectangle(b, track);
                float fw = (float)(track.Width * System.Math.Max(0, System.Math.Min(1, Progress)));
                if (fw > 1)
                {
                    using (var lg = new LinearGradientBrush(new RectangleF(track.X, track.Y, track.Width, track.Height),
                                                            Theme.Hex("#22c55e"), Theme.Hex("#f59e0b"), LinearGradientMode.Horizontal))
                        g.FillRectangle(lg, track.X, track.Y, fw, track.Height);
                }
                g.ResetClip();
            }

            int cy = 3 + 52;
            var circle = new RectangleF(3 + 26, cy - 22, 44, 44);
            using (var b = new SolidBrush(Theme.Hex("#22c55e"))) g.FillEllipse(b, circle);
            Draw.Text(g, "✓", Theme.Sym(24), Theme.Hex("#052e16"), Rectangle.Round(circle),
                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int tx = (int)circle.Right + 16;
            int right = UndoButton.Left - 20;
            Draw.Text(g, Title, Theme.F(20, 800), Color.White, new Rectangle(tx, cy - 26, right - tx, 28));
            Draw.Text(g, Sub, Theme.F(15, 600), Theme.Slate300, new Rectangle(tx, cy + 4, right - tx, 22));
        }
    }
}
