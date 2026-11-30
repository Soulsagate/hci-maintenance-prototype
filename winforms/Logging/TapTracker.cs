using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using TrustMaint.UI;

namespace TrustMaint.Logging
{
    /// <summary>
    /// Dead-tap detection: every control that is NOT a tap target (buttons, cards, inputs, checkbox row)
    /// gets a MouseClick handler that logs "dead-tap". Windows sends no click after a finger
    /// scroll, so scrolling the job list is not miscounted. Controls created later (job cards,
    /// dialogs) are hooked automatically through ControlAdded.
    /// </summary>
    public static class TapTracker
    {
        public static Control Frame; // the 1280x800 tablet frame, for frame-relative coordinates
        private static readonly HashSet<Control> Hooked = new HashSet<Control>();

        public static void Attach(Control root)
        {
            Hook(root);
        }

        private static void Hook(Control c)
        {
            if (Hooked.Contains(c)) return;
            Hooked.Add(c);
            c.Disposed += delegate { Hooked.Remove(c); };

            if (!(c is ITappable) && !(c is TextBoxBase))
            {
                c.MouseClick += OnDeadClick;
                c.MouseDoubleClick += OnDeadClick; // quick second tap arrives as a double-click
            }

            c.ControlAdded += (s, e) => Hook(e.Control);
            foreach (Control child in c.Controls) Hook(child);
        }

        private static void OnDeadClick(object sender, MouseEventArgs e)
        {
            if (!TestSession.Active) return;
            var c = (Control)sender;
            var hit = c as IHitTappable;
            if (hit != null && hit.IsControlAt(e.Location)) return;

            Dictionary<string, object> pos = Position(c.PointToScreen(e.Location));
            pos["target"] = string.IsNullOrEmpty(c.Name) ? c.GetType().Name : c.Name;
            TestSession.Log("dead-tap", pos);
        }

        /// <summary>Dead tap reported by a custom view (e.g. the gap between job cards).</summary>
        public static void LogDeadTap(Control c, Point clientPoint)
        {
            if (!TestSession.Active) return;
            Dictionary<string, object> pos = Position(c.PointToScreen(clientPoint));
            pos["target"] = c.Name;
            TestSession.Log("dead-tap", pos);
        }

        /// <summary>{x, y} on screen plus {ax, ay} relative to the 1280x800 frame.</summary>
        public static Dictionary<string, object> Position(Point screen)
        {
            Point f = Frame != null ? Frame.PointToClient(screen) : screen;
            return TestSession.D("x", screen.X, "y", screen.Y, "ax", f.X, "ay", f.Y);
        }

        /// <summary>Detail for a tap on a locked (disabled-looking) button.</summary>
        public static Dictionary<string, object> DisabledTap(string id)
        {
            Dictionary<string, object> d = Position(Cursor.Position);
            d["id"] = id;
            return d;
        }
    }
}
