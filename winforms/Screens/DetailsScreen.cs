using System;
using System.Drawing;
using System.Windows.Forms;
using TrustMaint.Models;
using TrustMaint.UI;

namespace TrustMaint.Screens
{
    /// <summary>Badge row (priority + job id + status) drawn as one non-interactive strip.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class JobBadges : Painted
    {
        public Job Job;

        protected override void OnPaint(PaintEventArgs e)
        {
            Draw.Smooth(e.Graphics);
            if (Job != null) StatusStyle.DrawBadgeRow(e.Graphics, Job, 0, Height / 2, true);
        }
    }

    /// <summary>"Reported: 08:15   By: ..." footer with a top divider.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class FaultSubmeta : Painted
    {
        public Job Job;

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var b = new SolidBrush(Theme.Slate200)) g.FillRectangle(b, 0, 0, Width, 1.5f);
            if (Job == null) return;
            int cy = 8 + (Height - 8) / 2;
            Font bold = Theme.F(15, 700), semi = Theme.F(15, 600);
            int x = 0;
            x += Draw.TextAt(g, "Reported:", bold, Theme.Slate700, x, cy);
            x += Draw.TextAt(g, " " + Job.ReportedTime, semi, Theme.Slate700, x, cy) + 20;
            x += Draw.TextAt(g, "By:", bold, Theme.Slate700, x, cy);
            Draw.TextAt(g, " " + Job.ReportedBy, semi, Theme.Slate700, x, cy);
        }
    }

    /// <summary>STATE 3: Job details — location breadcrumb, fault/info tabs, mini map, safety gate.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class DetailsScreen : UserControl
    {
        public readonly HeaderBar Header;
        public readonly BreadcrumbBar Breadcrumb;
        public readonly TabStrip Tabs;
        public readonly Panel Body;
        public readonly Panel FaultPanel, InfoPanel;

        public readonly Box FaultBox;
        public readonly JobBadges Badges;
        public readonly Panel DescScroll;
        public readonly Label DescLabel;
        public readonly FaultSubmeta Submeta;
        public readonly MapPreviewCard MapPreview;
        public readonly SafetyBanner SafetyBanner;
        public readonly CheckRow SafetyRow;
        public readonly TmButton StartButton;

        public readonly InfoCard[] InfoCards = new InfoCard[4];
        public readonly TmButton ReturnButton;

        private readonly Label _descHeading;

        public DetailsScreen()
        {
            Name = "s3-details";
            Size = new Size(1280, 800);
            BackColor = Color.White;

            var back = new TmButton("← Back to List", BtnStyle.HeaderSwitch, 16, 700) { Name = "btn-back-to-list" };
            back.Width = back.PreferredWidth(20);
            Header = new HeaderBar("JOB DETAILS", "JOB-204 — Urgent Priority", back);
            Header.SetBounds(0, 0, 1280, 78);

            Breadcrumb = new BreadcrumbBar();
            Breadcrumb.SetBounds(0, 78, 1280, 54);

            Tabs = new TabStrip { Name = "details-tab-bar" };
            Tabs.SetBounds(0, 132, 1280, 70);

            Body = new Panel { BackColor = Color.White, Name = "details-body" };
            Body.SetBounds(0, 202, 1280, 598);

            FaultPanel = new Panel { BackColor = Color.White, Name = "tab-panel-fault" };
            FaultPanel.SetBounds(28, 18, 1224, 560);
            InfoPanel = new Panel { BackColor = Color.White, Name = "tab-panel-info", Visible = false };
            InfoPanel.SetBounds(28, 18, 1224, 560);
            Body.Controls.Add(FaultPanel);
            Body.Controls.Add(InfoPanel);

            // --- Fault & Safety Gate tab ---
            FaultBox = new Box { Fill = Theme.Slate50, Border = Theme.Slate300, BorderWidth = 2, Radius = 12, Name = "fault-box" };
            Badges = new JobBadges();
            _descHeading = Ui.Label("REPORTED FAULT DESCRIPTION (SCROLLABLE)", 13, 800, Theme.Slate600);
            DescScroll = new Panel { AutoScroll = true, BackColor = Theme.Slate50, Name = "s3-fault-desc" };
            DescLabel = Ui.Label("", 17, 700, Theme.Slate900, false);
            DescScroll.Controls.Add(DescLabel);
            Submeta = new FaultSubmeta();
            FaultBox.Controls.AddRange(new Control[] { Badges, _descHeading, DescScroll, Submeta });

            MapPreview = new MapPreviewCard();
            SafetyBanner = new SafetyBanner { Name = "safety-warning-banner" };
            SafetyRow = new CheckRow { Name = "s3-safety-row" };
            StartButton = new TmButton("Start Timer (Confirm Safety Isolation Above to Unlock)", BtnStyle.Success, 20, 800)
            {
                Name = "btn-s3-start-timer",
                Height = 68,
                LockedFore = Theme.Slate600 // CSS: .btn-start-gate:disabled { color: #475569; opacity: 1 }
            };
            FaultPanel.Controls.AddRange(new Control[] { FaultBox, MapPreview, SafetyBanner, SafetyRow, StartButton });

            // --- Additional Asset Info tab ---
            for (int i = 0; i < 4; i++)
            {
                InfoCards[i] = new InfoCard();
                InfoCards[i].SetBounds((i % 2) * (604 + 16), (i / 2) * (233 + 16), 604, 233);
                InfoPanel.Controls.Add(InfoCards[i]);
            }
            ReturnButton = new TmButton("← Return to Fault & Safety Gate", BtnStyle.Primary) { Name = "btn-return-to-fault" };
            ReturnButton.SetBounds(0, 496, 1224, 64);
            InfoPanel.Controls.Add(ReturnButton);

            Controls.AddRange(new Control[] { Header, Breadcrumb, Tabs, Body });
        }

        /// <summary>Stack the fault tab bottom-up (CSS justify-content: space-between) for this job's text lengths.</summary>
        public void LayoutFaultPanel()
        {
            const int w = 1224;
            StartButton.SetBounds(0, 560 - 68, w, 68);
            SafetyRow.SetBounds(0, StartButton.Top - 14 - 68, w, 68);
            int bannerH = SafetyBanner.MeasureHeight(w);
            SafetyBanner.SetBounds(0, SafetyRow.Top - 14 - bannerH, w, bannerH);
            int gridH = SafetyBanner.Top - 14;

            FaultBox.SetBounds(0, 0, 692, gridH);
            MapPreview.SetBounds(712, 0, 512, gridH);

            // Fault box contents (padding 16 x 22 + 2 px border)
            const int ix = 24, iw = 692 - 48;
            Badges.SetBounds(ix, 18, iw, 32);
            _descHeading.Location = new Point(ix, 18 + 32 + 10);
            int descTop = _descHeading.Bottom + 4;
            int submetaH = 8 + 24;
            Submeta.SetBounds(ix, gridH - 2 - 16 - submetaH, iw, submetaH);

            DescLabel.Location = new Point(0, 0);
            Ui.FitWrapped(DescLabel, iw - 8 - SystemInformation.VerticalScrollBarWidth);
            int available = Submeta.Top - 8 - descTop;
            DescScroll.SetBounds(ix, descTop, iw, Math.Min(130, Math.Max(40, available)));
            DescScroll.AutoScrollPosition = new Point(0, 0);
        }
    }
}
