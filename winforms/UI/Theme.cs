using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TrustMaint.UI
{
    /// <summary>Colours and fonts copied from the HTML prototype's CSS.</summary>
    public static class Theme
    {
        public static Color Hex(string hex)
        {
            hex = hex.TrimStart('#');
            return Color.FromArgb(
                Convert.ToInt32(hex.Substring(0, 2), 16),
                Convert.ToInt32(hex.Substring(2, 2), 16),
                Convert.ToInt32(hex.Substring(4, 2), 16));
        }

        public static Color Hex(string hex, double alpha)
        {
            Color c = Hex(hex);
            return Color.FromArgb((int)Math.Round(alpha * 255), c);
        }

        // Slate scale
        public static readonly Color Slate50 = Hex("#f8fafc");
        public static readonly Color Slate100 = Hex("#f1f5f9");
        public static readonly Color Slate200 = Hex("#e2e8f0");
        public static readonly Color Slate300 = Hex("#cbd5e1");
        public static readonly Color Slate400 = Hex("#94a3b8");
        public static readonly Color Slate500 = Hex("#64748b");
        public static readonly Color Slate600 = Hex("#475569");
        public static readonly Color Slate700 = Hex("#334155");
        public static readonly Color Slate800 = Hex("#1e293b");
        public static readonly Color Slate900 = Hex("#0f172a");
        public static readonly Color White = Color.White;

        // Brand / status colours
        public static readonly Color Sky600 = Hex("#0284c7");
        public static readonly Color Sky100 = Hex("#e0f2fe");
        public static readonly Color Sky900 = Hex("#0c4a6e");
        public static readonly Color Primary = Hex("#0f4761");
        public static readonly Color PrimaryHover = Hex("#155e7f");
        public static readonly Color Green700 = Hex("#15803d");
        public static readonly Color Green800 = Hex("#166534");
        public static readonly Color Green600 = Hex("#16a34a");
        public static readonly Color Green100 = Hex("#dcfce7");
        public static readonly Color Green900 = Hex("#14532d");
        public static readonly Color Amber600 = Hex("#d97706");
        public static readonly Color Amber700 = Hex("#b45309");
        public static readonly Color Amber800 = Hex("#92400e");
        public static readonly Color Amber900 = Hex("#78350f");
        public static readonly Color Amber100 = Hex("#fef3c7");
        public static readonly Color Amber50 = Hex("#fffbeb");
        public static readonly Color Red600 = Hex("#dc2626");
        public static readonly Color Red800 = Hex("#991b1b");
        public static readonly Color Red900 = Hex("#7f1d1d");
        public static readonly Color Red100 = Hex("#fee2e2");
        public static readonly Color Red50 = Hex("#fef2f2");
        public static readonly Color Blue600 = Hex("#2563eb");
        public static readonly Color Blue800 = Hex("#1e40af");
        public static readonly Color Blue100 = Hex("#dbeafe");

        public const string FontFamily = "Segoe UI";
        public const string SymbolFamily = "Segoe UI Symbol";

        private static readonly Dictionary<string, Font> FontCache = new Dictionary<string, Font>();

        /// <summary>
        /// Font sized in CSS pixels. Weight follows CSS: 600 = Semibold, 700/800 = Bold, 900 = Black.
        /// </summary>
        public static Font F(float px, int weight = 400)
        {
            string key = px + "|" + weight;
            Font f;
            if (FontCache.TryGetValue(key, out f)) return f;

            string family = FontFamily;
            FontStyle style = FontStyle.Regular;
            if (weight >= 900) family = "Segoe UI Black";
            else if (weight >= 700) style = FontStyle.Bold;
            else if (weight >= 600) family = "Segoe UI Semibold";

            f = new Font(family, px, style, GraphicsUnit.Pixel);
            FontCache[key] = f;
            return f;
        }

        /// <summary>Font for icon glyphs (⚠ ✓ ▶ ⏸ 🔒 📷 …) so they render on every Windows install.</summary>
        public static Font Sym(float px)
        {
            string key = "sym|" + px;
            Font f;
            if (FontCache.TryGetValue(key, out f)) return f;
            f = new Font(SymbolFamily, px, FontStyle.Regular, GraphicsUnit.Pixel);
            FontCache[key] = f;
            return f;
        }
    }

    /// <summary>Rounded-rectangle and text helpers shared by all custom-painted controls.</summary>
    public static class Draw
    {
        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>Path rounded only on the top corners (tabs).</summary>
        public static GraphicsPath TopRoundRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            path.CloseFigure();
            return path;
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color fill)
        {
            using (var path = RoundRect(r, radius))
            using (var b = new SolidBrush(fill))
                g.FillPath(b, path);
        }

        /// <summary>
        /// CSS-style box: rounded fill + border. leftBorder &gt; border gives the thick
        /// "border-left-width" accent used on cards and banners.
        /// </summary>
        public static void Box(Graphics g, RectangleF r, float radius, Color fill, Color border,
                               float borderWidth, float leftBorder = -1, bool dashed = false)
        {
            if (leftBorder < 0) leftBorder = borderWidth;

            if (borderWidth <= 0)
            {
                FillRound(g, r, radius, fill);
                return;
            }

            if (dashed)
            {
                FillRound(g, r, radius, fill);
                float half = borderWidth / 2f;
                var inner = new RectangleF(r.X + half, r.Y + half, r.Width - borderWidth, r.Height - borderWidth);
                using (var path = RoundRect(inner, Math.Max(0, radius - half)))
                using (var pen = new Pen(border, borderWidth))
                {
                    pen.DashPattern = new float[] { 3f, 2f };
                    g.DrawPath(pen, path);
                }
                return;
            }

            // Outer shape in the border colour, inner shape in the fill colour
            FillRound(g, r, radius, border);
            var innerRect = new RectangleF(r.X + leftBorder, r.Y + borderWidth,
                                           r.Width - leftBorder - borderWidth, r.Height - borderWidth * 2);
            FillRound(g, innerRect, Math.Max(0, radius - borderWidth), fill);
        }

        public static Size Measure(string text, Font font)
        {
            return TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue),
                                            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        public static Size MeasureWrapped(string text, Font font, int width)
        {
            return TextRenderer.MeasureText(text, font, new Size(width, int.MaxValue),
                                            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
        }

        public static void Text(Graphics g, string text, Font font, Color color, Rectangle bounds,
                                TextFormatFlags align = TextFormatFlags.Left | TextFormatFlags.VerticalCenter)
        {
            TextRenderer.DrawText(g, text, font, bounds, color,
                                  align | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        public static void WrappedText(Graphics g, string text, Font font, Color color, Rectangle bounds,
                                       TextFormatFlags extra = TextFormatFlags.Left)
        {
            TextRenderer.DrawText(g, text, font, bounds, color,
                                  extra | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
        }

        /// <summary>Draw text at a point, return its width (for laying out inline "runs").</summary>
        public static int TextAt(Graphics g, string text, Font font, Color color, int x, int centerY)
        {
            Size s = Measure(text, font);
            TextRenderer.DrawText(g, text, font, new Point(x, centerY - s.Height / 2), color,
                                  TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            return s.Width;
        }

        /// <summary>
        /// Small rounded "pill" (badges, tags, status pills). Returns the pill width.
        /// </summary>
        public static int Pill(Graphics g, string text, Font font, Color fill, Color fore, Color border,
                               float borderWidth, int x, int centerY, int padX, int padY, float radius,
                               string icon = null, Font iconFont = null)
        {
            Size ts = Measure(text, font);
            int iconW = 0;
            Size iconSize = Size.Empty;
            if (!string.IsNullOrEmpty(icon))
            {
                iconSize = Measure(icon, iconFont ?? font);
                iconW = iconSize.Width + 7;
            }
            int w = ts.Width + iconW + padX * 2 + (int)Math.Ceiling(borderWidth * 2);
            int h = ts.Height + padY * 2 + (int)Math.Ceiling(borderWidth * 2);
            var r = new RectangleF(x, centerY - h / 2f, w, h);
            Box(g, r, radius, fill, border, borderWidth);

            int tx = x + padX + (int)Math.Ceiling(borderWidth);
            if (iconW > 0)
            {
                TextRenderer.DrawText(g, icon, iconFont ?? font, new Point(tx, centerY - iconSize.Height / 2), fore,
                                      TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                tx += iconW;
            }
            TextRenderer.DrawText(g, text, font, new Point(tx, centerY - ts.Height / 2), fore,
                                  TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            return w;
        }

        public static int PillWidth(string text, Font font, int padX, float borderWidth, string icon = null, Font iconFont = null)
        {
            int iconW = string.IsNullOrEmpty(icon) ? 0 : Measure(icon, iconFont ?? font).Width + 7;
            return Measure(text, font).Width + iconW + padX * 2 + (int)Math.Ceiling(borderWidth * 2);
        }
    }

    /// <summary>Marker: controls a tester is meant to tap. Everything else counts as a dead tap.</summary>
    public interface ITappable { }
}
