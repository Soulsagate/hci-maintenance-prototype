using System;
using System.Drawing;
using System.Windows.Forms;

namespace TrustMaint.UI
{
    /// <summary>Persistent post-login header (78 px, dark, 3 px blue underline) with identity pill + one action button.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class HeaderBar : Painted
    {
        public string Badge = "TRUSTMAINT";
        public string Title = "Hospital Maintenance Portal";
        public bool ShowIdentity = true;
        public string UserName = "J. Mason";
        public string UserRole = "Tech #104";
        public string Initials = "JM";
        public readonly TmButton RightButton;

        public HeaderBar(string badge, string title, TmButton rightButton, bool showIdentity = true)
        {
            Badge = badge;
            Title = title;
            ShowIdentity = showIdentity;
            Height = 78;
            Dock = DockStyle.None;
            BackColor = Theme.Slate900;
            RightButton = rightButton;
            Controls.Add(rightButton);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.Slate900); }

        public void SetTitle(string title) { Title = title; Invalidate(); }

        public void SetUser(string name, string role, string initials)
        {
            UserName = name; UserRole = role; Initials = initials;
            Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (RightButton == null) return;
            RightButton.Location = new Point(Width - 28 - RightButton.Width, (75 - RightButton.Height) / 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            using (var b = new SolidBrush(Theme.Sky600))
                g.FillRectangle(b, 0, Height - 3, Width, 3);

            const int cy = 37;
            int x = 28;
            x += Draw.Pill(g, Badge, Theme.F(16, 800), Theme.Sky600, Color.White, Theme.Sky600, 0, x, cy, 12, 8, 8) + 14;
            int titleRight = (RightButton != null ? RightButton.Left : Width - 28) - 16;

            if (ShowIdentity)
            {
                Font nameF = Theme.F(16, 700), roleF = Theme.F(13, 600);
                int textW = Math.Max(Draw.Measure(UserName, nameF).Width, Draw.Measure(UserRole, roleF).Width);
                int idW = 16 + 40 + 12 + textW + 16 + 3;
                int idX = RightButton.Left - 16 - idW;
                var idRect = new RectangleF(idX, cy - 29, idW, 59);
                Draw.Box(g, idRect, 10, Theme.Slate800, Theme.Slate700, 1.5f);

                var av = new RectangleF(idX + 17.5f, cy - 20, 40, 40);
                using (var b = new SolidBrush(Theme.Sky600)) g.FillEllipse(b, av);
                Draw.Text(g, Initials, Theme.F(16, 800), Color.White, Rectangle.Round(av),
                          TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                int tx = idX + 17 + 40 + 12;
                Draw.TextAt(g, UserName, nameF, Theme.Slate50, tx, cy - 9);
                Draw.TextAt(g, UserRole, roleF, Theme.Slate400, tx, cy + 11);
                titleRight = idX - 16;
            }

            Draw.Text(g, Title, Theme.F(20, 700), Color.White, new Rectangle(x, 0, titleRight - x, 75));
        }
    }

    /// <summary>Location breadcrumb sub-bar: BUILDING A | FLOOR 3 | WARD 3B ... plus a tag on the right.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class BreadcrumbBar : Painted
    {
        public string[] Segments = new string[0];
        public string TagText = "";
        public Color TagColor = Theme.Sky900;

        public BreadcrumbBar()
        {
            Height = 54;
            BackColor = Theme.Sky100;
        }

        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.Sky100); }

        public void Set(string[] segments, string tag)
        {
            Segments = segments;
            TagText = tag;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            using (var b = new SolidBrush(Theme.Sky600))
                g.FillRectangle(b, 0, Height - 2.5f, Width, 2.5f);

            int cy = 26;
            int x = 28;
            Font segF = Theme.F(18, 800), sepF = Theme.F(18, 900);
            for (int i = 0; i < Segments.Length; i++)
            {
                if (i > 0)
                {
                    x += 12;
                    x += Draw.TextAt(g, "|", sepF, Theme.Sky600, x, cy) + 12;
                }
                x += Draw.TextAt(g, Segments[i].ToUpperInvariant(), segF, Theme.Sky900, x, cy);
            }

            if (!string.IsNullOrEmpty(TagText))
            {
                Font tf = Theme.F(14, 700);
                int w = Draw.PillWidth(TagText, tf, 12, 0);
                Draw.Pill(g, TagText, tf, TagColor, Color.White, TagColor, 0, Width - 28 - w, cy, 12, 5, 6);
            }
        }
    }

    /// <summary>Login screen "Currently signed in" amber bar (turns blue once cleared).</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class SessionBar : Painted
    {
        public bool Cleared;
        public string Message = "Currently signed in: A. Hassan (Tech #089) — Verify your identity before starting a shift";
        public readonly TmButton SwitchButton;

        public SessionBar()
        {
            Height = 82;
            BackColor = Theme.Amber100;
            SwitchButton = new TmButton("Switch User", BtnStyle.Warning) { Name = "btn-login-switch-user" };
            SwitchButton.Width = SwitchButton.PreferredWidth();
            Controls.Add(SwitchButton);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Cleared ? Theme.Sky100 : Theme.Amber100);
        }

        public void SetState(bool cleared, string message)
        {
            Cleared = cleared;
            Message = message;
            BackColor = cleared ? Theme.Sky100 : Theme.Amber100;
            SwitchButton.Visible = !cleared;
            Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (SwitchButton == null) return;
            SwitchButton.Location = new Point(Width - 32 - SwitchButton.Width, (79 - SwitchButton.Height) / 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            Color line = Cleared ? Theme.Sky600 : Theme.Amber600;
            using (var b = new SolidBrush(line)) g.FillRectangle(b, 0, Height - 3, Width, 3);

            int cy = 40;
            var icon = new RectangleF(32, cy - 21, 42, 42);
            Draw.FillRound(g, icon, 8, Cleared ? Theme.Sky600 : Theme.Amber600);
            Draw.Text(g, Cleared ? "✓" : "!", Cleared ? Theme.Sym(22) : Theme.F(22, 900), Color.White,
                      Rectangle.Round(icon), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int right = SwitchButton != null && SwitchButton.Visible ? SwitchButton.Left - 20 : Width - 32;
            Draw.Text(g, Message, Theme.F(18, 700), Cleared ? Theme.Sky900 : Theme.Amber900,
                      new Rectangle(32 + 42 + 14, 0, right - (32 + 42 + 14), 79));
        }
    }

    /// <summary>Job List arrival banner (green) / Undo-restored banner (amber) with Re-open + × buttons.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class ToastBanner : Painted
    {
        public bool UndoRestored;
        public string Message = "";
        public readonly TmButton ReopenButton;
        public readonly TmButton CloseButton;

        public ToastBanner()
        {
            Height = 79;
            BackColor = Theme.Green100;
            ReopenButton = new TmButton("Re-open Completion Form", BtnStyle.Warning) { Name = "btn-reopen-undone", Visible = false };
            ReopenButton.Width = ReopenButton.PreferredWidth();
            CloseButton = new TmButton("×", BtnStyle.ToastClose, 22, 800) { Width = 60, Name = "btn-toast-close" };
            Controls.Add(ReopenButton);
            Controls.Add(CloseButton);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(UndoRestored ? Theme.Amber100 : Theme.Green100);
        }

        public void SetState(bool undoRestored, string message)
        {
            UndoRestored = undoRestored;
            Message = message;
            BackColor = undoRestored ? Theme.Amber100 : Theme.Green100;
            ReopenButton.Visible = undoRestored;
            CloseButton.ApplyStyle(undoRestored ? BtnStyle.ToastCloseAmber : BtnStyle.ToastClose);
            PerformLayout();
            Invalidate(true);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (CloseButton == null || ReopenButton == null) return;
            int y = (76 - 60) / 2 + 1;
            CloseButton.Location = new Point(Width - 28 - CloseButton.Width, y);
            ReopenButton.Location = new Point(CloseButton.Left - 12 - ReopenButton.Width, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            Color line = UndoRestored ? Theme.Amber600 : Theme.Green600;
            using (var b = new SolidBrush(line)) g.FillRectangle(b, 0, Height - 2.5f, Width, 2.5f);

            int cy = 38;
            var circle = new RectangleF(28, cy - 15, 30, 30);
            using (var b = new SolidBrush(line)) g.FillEllipse(b, circle);
            Draw.Text(g, UndoRestored ? "↶" : "✓", Theme.Sym(16), Color.White, Rectangle.Round(circle),
                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int right = (ReopenButton.Visible ? ReopenButton.Left : CloseButton.Left) - 16;
            Draw.Text(g, Message, Theme.F(17, 700), UndoRestored ? Theme.Amber900 : Theme.Green900,
                      new Rectangle(28 + 30 + 12, 0, right - 70, 76));
        }
    }
}
