using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using TrustMaint.Models;

namespace TrustMaint.UI
{
    /// <summary>
    /// Floor maps drawn with Graphics in SVG coordinates (a straight port of buildMiniFloorMapSVG /
    /// buildFullFloorMapSVG). The pin, route and highlighted room change per job.
    /// </summary>
    public static class MapDrawing
    {
        // ---------- helpers ----------

        /// <summary>Dashed pen. GDI+ dash lengths are multiples of the pen width, so convert from SVG units.</summary>
        public static Pen DashPen(Color c, float width, float dash, float gap)
        {
            var p = new Pen(c, width);
            p.DashPattern = new[] { dash / width, gap / width };
            return p;
        }

        /// <summary>Scale an SVG viewBox into the target rectangle (preserveAspectRatio="xMidYMid meet").</summary>
        private static GraphicsState Fit(Graphics g, RectangleF target, float vbW, float vbH)
        {
            GraphicsState state = g.Save();
            float s = Math.Min(target.Width / vbW, target.Height / vbH);
            g.TranslateTransform(target.X + (target.Width - vbW * s) / 2f, target.Y + (target.Height - vbH * s) / 2f);
            g.ScaleTransform(s, s);
            return state;
        }

        private static void Rect(Graphics g, float x, float y, float w, float h, float rx, Color fill, Color stroke, float strokeW)
        {
            var r = new RectangleF(x, y, w, h);
            using (var path = Draw.RoundRect(r, rx))
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                if (strokeW > 0)
                    using (var p = new Pen(stroke, strokeW)) g.DrawPath(p, path);
            }
        }

        private static void Circle(Graphics g, float cx, float cy, float r, Color fill, Color stroke, float strokeW)
        {
            using (var b = new SolidBrush(fill)) g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
            if (strokeW > 0)
                using (var p = new Pen(stroke, strokeW)) g.DrawEllipse(p, cx - r, cy - r, r * 2, r * 2);
        }

        /// <summary>SVG &lt;text&gt;: y is the baseline; anchor is start / middle.</summary>
        private static void SvgText(Graphics g, string text, float size, int weight, Color color, float x, float y, bool middle)
        {
            Font f = Theme.F(size, weight);
            FontFamily fam = f.FontFamily;
            float ascent = size * fam.GetCellAscent(f.Style) / fam.GetEmHeight(f.Style);
            using (var b = new SolidBrush(color))
            using (var sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.Alignment = middle ? StringAlignment.Center : StringAlignment.Near;
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                g.DrawString(text, f, b, new PointF(x, y - ascent), sf);
            }
        }

        private static string TargetLabel(Job job)
        {
            return job.HasBed ? job.Ward + " (" + job.Bed + ")" : job.Ward;
        }

        // ---------- collapsed mini-map (viewBox 340 x 120) ----------

        public static void DrawMini(Graphics g, RectangleF target, Job job)
        {
            GraphicsState st = Fit(g, target, 340, 120);
            string label = TargetLabel(job);
            float badgeW = Math.Max(92, Math.Min(132, label.Length * 5.6f + 16));
            float badgeX = Math.Max(16, Math.Min(job.PinX - badgeW / 2, 324 - badgeW));
            float badgeY = job.PinY > 60 ? job.PinY - 24 : job.PinY + 11;

            Rect(g, 8, 8, 324, 104, 6, Theme.Slate50, Theme.Slate500, 2);
            using (var b = new SolidBrush(Theme.Slate200)) g.FillRectangle(b, 12, 52, 316, 18);

            MiniRoom(g, job, 18, 14, 90, 34);
            MiniRoom(g, job, 118, 14, 90, 34);
            MiniRoom(g, job, 218, 14, 104, 34);
            MiniRoom(g, job, 18, 74, 138, 32);
            MiniRoom(g, job, 168, 74, 154, 32);

            if (job.PinY >= 50 && job.PinY <= 72)
            {
                float hx = Math.Max(70, Math.Min(job.PinX - 30, 264));
                using (var path = Draw.RoundRect(new RectangleF(hx, 53, 60, 16), 3))
                {
                    using (var b = new SolidBrush(Theme.Hex("#dc2626", 0.16))) g.FillPath(b, path);
                    using (var p = DashPen(Theme.Red600, 1.8f, 4, 2)) g.DrawPath(p, path);
                }
            }

            using (var p = DashPen(Theme.Sky600, 2.2f, 4, 3))
            {
                g.DrawLine(p, 68, 61, job.PinX, 61);
                g.DrawLine(p, job.PinX, 61, job.PinX, job.PinY);
            }

            Circle(g, 32, 61, 5.5f, Theme.Sky600, Color.White, 1.8f);
            Rect(g, 41, 54, 24, 14, 3, Theme.Sky900, Color.Empty, 0);
            SvgText(g, "You", 8.5f, 800, Color.White, 53, 64, true);

            Circle(g, job.PinX, job.PinY, 9, Theme.Hex("#dc2626", 0.22), Color.Empty, 0);
            Circle(g, job.PinX, job.PinY, 5, Theme.Red600, Color.White, 1.5f);
            Rect(g, badgeX, badgeY, badgeW, 15, 3, Theme.Red800, Color.White, 1.2f);
            SvgText(g, label, 8.5f, 800, Color.White, badgeX + badgeW / 2, badgeY + 10.5f, true);

            g.Restore(st);
        }

        private static void MiniRoom(Graphics g, Job job, float x, float y, float w, float h)
        {
            bool active = job.PinX >= x && job.PinX <= x + w && job.PinY >= y && job.PinY <= y + h;
            if (active) Rect(g, x, y, w, h, 3, Theme.Red50, Theme.Red600, 2);
            else Rect(g, x, y, w, h, 3, Color.White, Theme.Slate400, 1.5f);
        }

        // ---------- full-screen map (viewBox 1160 x 470) ----------

        public static void DrawFull(Graphics g, RectangleF target, Job job)
        {
            GraphicsState st = Fit(g, target, 1160, 470);
            string label = TargetLabel(job);

            string zone = "corridor";
            if (job.PinY < 50 && job.PinX < 115) zone = "r1";
            else if (job.PinY < 50 && job.PinX >= 115 && job.PinX < 215) zone = "r2";
            else if (job.PinY < 50 && job.PinX >= 215) zone = "r3";
            else if (job.PinY > 72 && job.PinX < 162) zone = "r4";
            else if (job.PinY > 72 && job.PinX >= 162) zone = "r5";

            float tx = (float)Math.Round(job.PinX / 340.0 * 1160);
            float ty = (float)Math.Round(job.PinY / 120.0 * 470);
            const float youX = 112, youY = 235;

            // Outer shell with blueprint grid
            var shell = new RectangleF(14, 14, 1132, 442);
            using (var path = Draw.RoundRect(shell, 12))
            {
                using (var b = new SolidBrush(Color.White)) g.FillPath(b, path);
                GraphicsState clip = g.Save();
                g.SetClip(path, CombineMode.Intersect);
                using (var gp = new Pen(Theme.Slate200, 1))
                {
                    for (float gx = 0; gx <= 1160; gx += 28) g.DrawLine(gp, gx, 0, gx, 470);
                    for (float gy = 0; gy <= 470; gy += 28) g.DrawLine(gp, 0, gy, 1160, gy);
                }
                g.Restore(clip);
                using (var p = new Pen(Theme.Slate800, 6)) g.DrawPath(p, path);
            }

            // Main corridor
            using (var b = new SolidBrush(Theme.Slate200)) g.FillRectangle(b, 20, 192, 1120, 86);
            using (var p = new Pen(Theme.Slate400, 2)) g.DrawRectangle(p, 20, 192, 1120, 86);
            Rect(g, 378, 250, 444, 22, 4, Color.FromArgb(235, Theme.Slate200), Color.Empty, 0);
            SvgText(g, (job.Building + " • " + job.Floor + " MAIN CORRIDOR").ToUpperInvariant(), 14, 800, Theme.Slate600, 600, 266, true);

            // Lift lobby
            using (var path = Draw.RoundRect(new RectangleF(24, 196, 166, 78), 6))
            {
                using (var b = new SolidBrush(Theme.Blue100)) g.FillPath(b, path);
                using (var p = DashPen(Theme.Sky600, 2.5f, 6, 4)) g.DrawPath(p, path);
            }
            SvgText(g, "MAIN LIFT LOBBY", 12, 800, Theme.Sky900, 107, 214, true);

            // Top row rooms
            FullRoom(g, zone == "r1", 38, 32, 324, 148);
            SvgText(g, zone == "r1" ? job.Ward.ToUpperInvariant() : "CLINICAL BAY WEST", 15, 800, zone == "r1" ? Theme.Red800 : Theme.Slate700, 200, 64, true);
            Door(g, 230, 180, 278, 180);
            DoorSwing(g, 278, 180, 180, 90);

            FullRoom(g, zone == "r2", 384, 32, 320, 148);
            SvgText(g, zone == "r2" ? job.Ward.ToUpperInvariant() : "NURSES STATION & UTILITY", 15, 800, zone == "r2" ? Theme.Red800 : Theme.Slate700, 544, 64, true);
            Rect(g, 466, 88, 156, 34, 6, Theme.Slate200, Theme.Slate400, 2);
            SvgText(g, "AVSU / Riser Panel", 12, 700, Theme.Slate600, 544, 110, true);
            Door(g, 520, 180, 568, 180);

            FullRoom(g, zone == "r3", 726, 32, 396, 148);
            SvgText(g, zone == "r3" ? job.Ward.ToUpperInvariant() : "WARD BAY EAST", 15, 800, zone == "r3" ? Theme.Red800 : Theme.Slate700, 924, 64, true);
            Door(g, 852, 180, 900, 180);
            DoorSwing(g, 900, 180, 180, 90);

            // Bottom row rooms
            FullRoom(g, zone == "r4", 38, 290, 474, 148);
            SvgText(g, zone == "r4" ? job.Ward.ToUpperInvariant() : "PATIENT WING SOUTH-WEST", 15, 800, zone == "r4" ? Theme.Red800 : Theme.Slate700, 275, 416, true);
            Door(g, 340, 290, 388, 290);
            DoorSwing(g, 388, 290, 180, -90);

            FullRoom(g, zone == "r5", 534, 290, 588, 148);
            SvgText(g, zone == "r5" ? job.Ward.ToUpperInvariant() : "RECOVERY / TREATMENT WING", 15, 800, zone == "r5" ? Theme.Red800 : Theme.Slate700, 828, 416, true);
            Door(g, 744, 290, 792, 290);
            DoorSwing(g, 792, 290, 180, -90);

            // Corridor highlight (e.g. JOB-215)
            if (zone == "corridor")
            {
                using (var path = Draw.RoundRect(new RectangleF(tx - 95, 200, 190, 70), 8))
                {
                    using (var b = new SolidBrush(Theme.Hex("#dc2626", 0.14))) g.FillPath(b, path);
                    using (var p = DashPen(Theme.Red600, 4, 10, 6)) g.DrawPath(p, path);
                }
            }

            // Dashed walking route
            using (var p = DashPen(Theme.Sky600, 5.5f, 14, 9))
            {
                p.LineJoin = LineJoin.Round;
                p.DashCap = DashCap.Round;
                g.DrawLines(p, new[] { new PointF(youX + 20, youY), new PointF(tx, youY), new PointF(tx, ty) });
            }

            // You are here
            Circle(g, youX, youY, 22, Theme.Hex("#0284c7", 0.2), Color.Empty, 0);
            Circle(g, youX, youY, 12, Theme.Sky600, Color.White, 3.5f);
            Rect(g, 40, 253, 134, 24, 6, Theme.Sky900, Color.Empty, 0);
            SvgText(g, "You are here", 13, 800, Color.White, 107, 269, true);

            // Fault pin
            Circle(g, tx, ty, 26, Theme.Hex("#dc2626", 0.22), Color.Empty, 0);
            Circle(g, tx, ty, 16, Theme.Red600, Color.White, 3.5f);
            SvgText(g, "!", 18, 900, Color.White, tx, ty + 6, true);

            // Callout badge
            float pillW = Math.Max(210, (job.Id.Length + label.Length + 4) * 10);
            float pillX = Math.Max(36, Math.Min(tx - (float)Math.Round(pillW / 2), 1124 - pillW));
            float pillY = ty > 235 ? ty - 62 : ty + 24;
            Rect(g, pillX, pillY, pillW, 34, 8, Theme.Red800, Color.White, 2.5f);
            SvgText(g, job.Id + ": " + label, 14, 800, Color.White, pillX + (float)Math.Round(pillW / 2), pillY + 22, true);

            g.Restore(st);
        }

        private static void FullRoom(Graphics g, bool active, float x, float y, float w, float h)
        {
            if (active) Rect(g, x, y, w, h, 6, Theme.Red50, Theme.Red600, 5);
            else Rect(g, x, y, w, h, 6, Color.White, Theme.Slate600, 3.5f);
        }

        private static void Door(Graphics g, float x1, float y1, float x2, float y2)
        {
            using (var p = new Pen(Theme.Slate50, 6)) g.DrawLine(p, x1, y1, x2, y2);
        }

        /// <summary>Quarter-circle door swing (SVG "A 48 48" arc), centre (cx, cy).</summary>
        private static void DoorSwing(Graphics g, float cx, float cy, float start, float sweep)
        {
            using (var p = DashPen(Theme.Slate500, 2.5f, 4, 3))
                g.DrawArc(p, cx - 48, cy - 48, 96, 96, start, sweep);
        }
    }

    /// <summary>Placeholder evidence photo drawn in code (port of buildEvidencePhotoSVG).</summary>
    public static class PhotoRenderer
    {
        public static Bitmap Render(Job job, int takeCount, string capturedAt)
        {
            var bmp = new Bitmap(840, 340); // 2x the 420x170 design for sharpness
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Draw.Smooth(g);
                g.ScaleTransform(2, 2);
                using (var lg = new LinearGradientBrush(new Rectangle(0, 0, 420, 170), Theme.Slate700, Theme.Slate800, 90f))
                    g.FillRectangle(lg, 0, 0, 420, 170);

                Rect(g, 48, 24, 324, 106, 10, Theme.Slate300, Theme.Slate500, 3);
                Rect(g, 70, 42, 105, 70, 6, Theme.Slate50, Theme.Slate400, 2);
                using (var b = new SolidBrush(Theme.Slate200)) g.FillEllipse(b, 100, 55, 44, 44);
                using (var p = new Pen(Theme.Primary, 4)) g.DrawEllipse(p, 100, 55, 44, 44);
                using (var b = new SolidBrush(Theme.Green600)) g.FillEllipse(b, 113, 68, 18, 18);
                Text(g, "SEAL OK", 9, 800, Theme.Slate900, 122, 106, true);

                Rect(g, 195, 42, 155, 70, 6, Theme.Slate900, Theme.Slate600, 2);
                Text(g, job.AssetTag, 11, 800, Theme.Hex("#38bdf8"), 272, 64, true);
                Text(g, "POST-REPAIR VERIFIED", 10, 700, Theme.Hex("#22c55e"), 272, 83, true);
                Text(g, job.Ward + " • " + job.Building, 9, 600, Theme.Slate300, 272, 100, true);

                using (var b = new SolidBrush(Theme.Hex("#0f172a", 0.9))) g.FillRectangle(b, 0, 142, 420, 28);
                string take = takeCount > 1 ? "RETAKE #" + takeCount : "CAPTURE #1";
                Text(g, job.Id + " • " + take, 11, 800, Theme.Hex("#4ade80"), 14, 160, false);
                string stamp = "STAMP: " + DateTime.Now.ToString("dd MMM yyyy").ToUpperInvariant() + " " + capturedAt;
                SizeF sz;
                Font f = Theme.F(11, 700);
                using (var sf = new StringFormat(StringFormat.GenericTypographic)) sz = g.MeasureString(stamp, f, 1000, sf);
                Text(g, stamp, 11, 700, Theme.Slate200, 406 - sz.Width, 160, false);
            }
            return bmp;
        }

        private static void Rect(Graphics g, float x, float y, float w, float h, float rx, Color fill, Color stroke, float sw)
        {
            using (var path = Draw.RoundRect(new RectangleF(x, y, w, h), rx))
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                using (var p = new Pen(stroke, sw)) g.DrawPath(p, path);
            }
        }

        private static void Text(Graphics g, string text, float size, int weight, Color c, float x, float baseline, bool middle)
        {
            Font f = Theme.F(size, weight);
            float ascent = size * f.FontFamily.GetCellAscent(f.Style) / f.FontFamily.GetEmHeight(f.Style);
            using (var b = new SolidBrush(c))
            using (var sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.Alignment = middle ? StringAlignment.Center : StringAlignment.Near;
                g.DrawString(text, f, b, new PointF(x, baseline - ascent), sf);
            }
        }
    }
}
