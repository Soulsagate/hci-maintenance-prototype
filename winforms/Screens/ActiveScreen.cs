using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using TrustMaint.UI;

namespace TrustMaint.Screens
{
    /// <summary>Banner with an optional icon box, title / subtitle, and buttons on the right.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class ActionBanner : Painted
    {
        public Color Fill, Border;
        public float BorderW, LeftW;
        public string IconBox;            // "!" box (stopped banner)
        public Color IconBoxColor = Theme.Sky600;
        public string TitleIcon;          // ⚠ before the title (paused banner)
        public string Title = "", Sub = "";
        public Font TitleFont, SubFont;
        public Color TitleColor, SubColor;
        public int PadX = 22;
        public readonly List<TmButton> Buttons = new List<TmButton>();

        public void AddButton(TmButton b)
        {
            Buttons.Add(b);
            Controls.Add(b);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int x = Width - (int)BorderW - PadX;
            for (int i = Buttons.Count - 1; i >= 0; i--)
            {
                TmButton b = Buttons[i];
                b.Width = b.PreferredWidth();
                x -= b.Width;
                b.Location = new Point(x, (Height - b.Height) / 2);
                x -= 14;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            Draw.Box(g, new RectangleF(0, 0, Width, Height), 12, Fill, Border, BorderW, LeftW);

            int x = (int)LeftW + PadX;
            int cy = Height / 2;
            if (!string.IsNullOrEmpty(IconBox))
            {
                var r = new RectangleF(x, cy - 21, 42, 42);
                Draw.FillRound(g, r, 8, IconBoxColor);
                Draw.Text(g, IconBox, Theme.F(22, 900), Color.White, Rectangle.Round(r),
                          TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                x += 42 + 14;
            }

            int right = (Buttons.Count > 0 ? Buttons[0].Left : Width - PadX) - 20;
            int titleH = Draw.Measure("A", TitleFont).Height;
            int subH = string.IsNullOrEmpty(Sub) ? 0 : Draw.Measure("A", SubFont).Height + 4;
            int ty = cy - (titleH + subH) / 2;
            int tx = x;
            if (!string.IsNullOrEmpty(TitleIcon))
                tx += Draw.TextAt(g, TitleIcon, Theme.Sym(TitleFont.Size), TitleColor, tx, ty + titleH / 2) + 10;
            Draw.Text(g, Title, TitleFont, TitleColor, new Rectangle(tx, ty, right - tx, titleH));
            if (subH > 0)
                Draw.Text(g, Sub, SubFont, SubColor, new Rectangle(x, ty + titleH + 4, right - x, subH));
        }
    }

    /// <summary>STATE 5 / STATE 7: Active job timer — running, paused (amber banner), stopped.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class ActiveScreen : UserControl
    {
        public readonly HeaderBar Header;
        public readonly BreadcrumbBar Breadcrumb;
        public readonly ActionBanner StoppedBanner;
        public readonly TmButton BannerStartButton;
        public readonly ActionBanner PausedBanner;
        public readonly TmButton ChangeReasonButton, ResumeButton;
        public readonly TimerCard TimerCard;
        public readonly TmButton PrimaryToggle, StopComplete;

        public ActiveScreen()
        {
            Name = "s5-active";
            Size = new Size(1280, 800);
            BackColor = Theme.Slate100;

            var back = new TmButton("← Job Details", BtnStyle.HeaderSwitch, 16, 700) { Name = "btn-back-to-details" };
            back.Width = back.PreferredWidth(20);
            Header = new HeaderBar("ACTIVE REPAIR", "JOB-204 • Ward 3B - Bed 4", back);
            Header.SetBounds(0, 0, 1280, 78);

            Breadcrumb = new BreadcrumbBar { TagColor = Theme.Green700 };
            Breadcrumb.SetBounds(0, 78, 1280, 54);

            StoppedBanner = new ActionBanner
            {
                Name = "s5-stopped-banner",
                Fill = Theme.Sky100, Border = Theme.Sky600, BorderW = 2.5f, LeftW = 10,
                IconBox = "!", IconBoxColor = Theme.Sky600,
                TitleFont = Theme.F(17, 800), TitleColor = Theme.Sky900,
                Visible = false
            };
            BannerStartButton = new TmButton("Start Timer", BtnStyle.Success) { Icon = "▶", Name = "btn-s5-banner-start" };
            StoppedBanner.AddButton(BannerStartButton);

            PausedBanner = new ActionBanner
            {
                Name = "s5-paused-banner",
                Fill = Theme.Amber100, Border = Theme.Amber600, BorderW = 3, LeftW = 12,
                TitleIcon = "⚠",
                TitleFont = Theme.F(19, 900), TitleColor = Theme.Amber900,
                SubFont = Theme.F(15, 700), SubColor = Theme.Amber800,
                Visible = false
            };
            ChangeReasonButton = new TmButton("Change Reason", BtnStyle.Secondary) { Name = "btn-change-reason" };
            ResumeButton = new TmButton("Resume Timer", BtnStyle.Success) { Icon = "▶", Name = "btn-resume-timer" };
            PausedBanner.AddButton(ChangeReasonButton);
            PausedBanner.AddButton(ResumeButton);

            TimerCard = new TimerCard();

            PrimaryToggle = new TmButton("Pause Timer", BtnStyle.Warning, 21, 800) { Icon = "⏸", Name = "btn-s5-primary-toggle", Radius = 12 };
            StopComplete = new TmButton("Stop Timer & Complete Job", BtnStyle.Primary, 21, 800) { Icon = "■", Name = "btn-s5-stop-complete", Radius = 12 };
            PrimaryToggle.SetBounds(28, 700, 598, 76);
            StopComplete.SetBounds(28 + 598 + 28, 700, 598, 76);

            Controls.AddRange(new Control[] { Header, Breadcrumb, StoppedBanner, PausedBanner, TimerCard, PrimaryToggle, StopComplete });
            Relayout();
        }

        private bool _stoppedShown, _pausedShown;

        /// <summary>Show/hide the two banners (flags, because Visible reads false on a hidden screen).</summary>
        public void ShowBanners(bool stopped, bool paused)
        {
            _stoppedShown = stopped;
            _pausedShown = paused;
            StoppedBanner.Visible = stopped;
            PausedBanner.Visible = paused;
            Relayout();
        }

        public void Relayout()
        {
            int y = 132 + 20;
            if (_stoppedShown)
            {
                StoppedBanner.SetBounds(28, y, 1224, 89);
                y += 89 + 18;
            }
            if (_pausedShown)
            {
                PausedBanner.SetBounds(28, y, 1224, 94);
                y += 94 + 18;
            }
            TimerCard.SetBounds(28, y, 1224, 700 - 18 - y);
        }
    }
}
