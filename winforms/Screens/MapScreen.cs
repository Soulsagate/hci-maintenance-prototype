using System;
using System.Drawing;
using System.Windows.Forms;
using TrustMaint.UI;

namespace TrustMaint.Screens
{
    /// <summary>STATE 4: Full-screen hospital floor map with oversized Close button.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class MapScreen : UserControl
    {
        public readonly HeaderBar Header;
        public readonly BreadcrumbBar Breadcrumb;
        public readonly MapCanvas Canvas;
        public readonly LegendBar Legend;
        public readonly TmButton CloseButton;

        public MapScreen()
        {
            Name = "s4-map";
            Size = new Size(1280, 800);
            BackColor = Color.White;

            CloseButton = new TmButton("Close Map", BtnStyle.Warning, 18, 800) { Icon = "×", Name = "btn-close-map" };
            CloseButton.Width = Math.Max(196, CloseButton.PreferredWidth());
            Header = new HeaderBar("FLOOR MAP", "Building A • Floor 3 • Ward 3B - Bed 4", CloseButton, false);
            Header.SetBounds(0, 0, 1280, 78);

            Breadcrumb = new BreadcrumbBar();
            Breadcrumb.SetBounds(0, 78, 1280, 54);

            var canvasBox = new Box { Fill = Theme.Slate50, Border = Theme.Slate400, BorderWidth = 2.5f, Radius = 14, Name = "map-canvas-box" };
            canvasBox.SetBounds(28, 132 + 16, 1224, 562);
            Canvas = new MapCanvas { Name = "s4-full-map-container" };
            Canvas.SetBounds(3 + 16, 3 + 12, 1224 - 6 - 32, 562 - 6 - 24);
            canvasBox.Controls.Add(Canvas);

            Legend = new LegendBar { Name = "map-legend-bar" };
            Legend.SetBounds(28, 800 - 18 - 58, 1224, 58);

            Controls.AddRange(new Control[] { Header, Breadcrumb, canvasBox, Legend });
        }
    }
}
