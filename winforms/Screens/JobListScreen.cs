using System.Drawing;
using System.Windows.Forms;
using TrustMaint.UI;

namespace TrustMaint.Screens
{
    /// <summary>STATE 2: Assigned job list — header, arrival/undo banner, filter chips, card list.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class JobListScreen : UserControl
    {
        public readonly HeaderBar Header;
        public readonly ToastBanner Toast;
        public readonly Panel Toolbar;
        public readonly TmButton ChipAll, ChipUrgent, ChipRoutine;
        public readonly FlowLayoutPanel List;

        public JobListScreen()
        {
            Name = "s2-joblist";
            Size = new Size(1280, 800);
            BackColor = Theme.Slate100;

            var switchBtn = new TmButton("Switch User", BtnStyle.HeaderSwitch, 16, 700) { Name = "btn-header-switch" };
            switchBtn.Width = switchBtn.PreferredWidth(20);
            Header = new HeaderBar("TRUSTMAINT", "Hospital Maintenance Portal", switchBtn) { Width = 1280 };
            Header.UserRole = "Tech #104 • Estates & Medical Gas";

            Toast = new ToastBanner { Width = 1280, Name = "joblist-login-toast" };

            Toolbar = new Panel { Width = 1280, Height = 90, BackColor = Theme.Slate50, Name = "joblist-toolbar" };
            Toolbar.Paint += (s, e) =>
            {
                using (var b = new SolidBrush(Theme.Slate300)) e.Graphics.FillRectangle(b, 0, Toolbar.Height - 2, Toolbar.Width, 2);
            };
            var heading = Ui.Label("Assigned Maintenance Queue", 22, 800, Theme.Slate900);
            var sub = Ui.Label("Urgent faults pinned to top • Tap any card to inspect details & safety notes", 14, 600, Theme.Slate600);
            heading.Location = new Point(28, 17);
            sub.Location = new Point(28, 17 + heading.PreferredHeight + 2);
            Toolbar.Controls.Add(heading);
            Toolbar.Controls.Add(sub);

            ChipAll = MakeChip("All (7)", null, "chip-All");
            ChipUrgent = MakeChip("Urgent (3)", "⚠", "chip-Urgent");
            ChipRoutine = MakeChip("Routine (4)", "●", "chip-Routine");
            int cx = 1280 - 28;
            foreach (TmButton chip in new[] { ChipRoutine, ChipUrgent, ChipAll })
            {
                cx -= chip.Width;
                chip.Location = new Point(cx, 14);
                cx -= 14;
                Toolbar.Controls.Add(chip);
            }

            List = new FlowLayoutPanel
            {
                Name = "joblist-container",
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Theme.Slate100,
                Padding = new Padding(28, 18, 0, 0)
            };

            Controls.AddRange(new Control[] { Header, Toast, Toolbar, List });
            Relayout();
        }

        private static TmButton MakeChip(string text, string icon, string name)
        {
            var chip = new TmButton(text, BtnStyle.Chip, 17, 700) { Icon = icon, Name = name };
            chip.Width = System.Math.Max(148, chip.PreferredWidth(22));
            return chip;
        }

        private bool _toastShown = true;

        /// <summary>Show/hide the banner. (Control.Visible reads false while the screen itself is hidden,
        /// so layout uses this flag instead.)</summary>
        public bool ToastShown
        {
            get { return _toastShown; }
            set { _toastShown = value; Toast.Visible = value; Relayout(); }
        }

        public void Relayout()
        {
            int y = 0;
            Header.SetBounds(0, y, 1280, 78);
            y += 78;
            if (_toastShown)
            {
                Toast.SetBounds(0, y, 1280, 79);
                y += 79;
            }
            Toolbar.SetBounds(0, y, 1280, 90);
            y += 90;
            List.SetBounds(0, y, 1280, 800 - y);
        }
    }
}
