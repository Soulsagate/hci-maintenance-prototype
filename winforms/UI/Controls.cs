using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TrustMaint.UI
{
    /// <summary>Base for fully custom-painted controls: double-buffered, corners show the parent colour.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class Painted : Control
    {
        public Painted()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            // Every tap raises Click — a quick second tap must not be swallowed as a double-click
            // (repeat taps are exactly what the PHEA analysis needs to see).
            SetStyle(ControlStyles.StandardDoubleClick, false);
        }

        protected Color ParentBack
        {
            get { return Parent != null ? Parent.BackColor : Theme.Slate100; }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(ParentBack);
        }
    }

    /// <summary>Rounded container panel (CSS box with border / radius / thick left border).</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class Box : Panel
    {
        private Color _fill = Color.White;
        public Color Border = Theme.Slate300;
        public float BorderWidth = 2f;
        public float LeftBorder = -1f;
        public float Radius = 12f;
        public bool Dashed;

        public Box()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = _fill;
        }

        public Color Fill
        {
            get { return _fill; }
            set { _fill = value; BackColor = value; Invalidate(true); }
        }

        public void SetColors(Color fill, Color border)
        {
            Border = border;
            Fill = fill;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Slate100);
            Draw.Smooth(g);
            Draw.Box(g, new RectangleF(0, 0, Width, Height), Radius, _fill, Border, BorderWidth, LeftBorder, Dashed);
        }
    }

    public enum BtnStyle
    {
        Primary, Success, Secondary, Warning, Danger, HeaderSwitch, Undo,
        Chip, ChipActive, OverrideChip, OverrideChipSelected, TogglePw, TogglePwRevealed,
        ToastClose, ToastCloseAmber
    }

    /// <summary>
    /// Large gloved-touch button (all targets &gt;= 60 px). Painted by hand so it looks like the HTML.
    /// Locked = looks disabled but still raises Click, so taps on it can be logged
    /// (a real disabled WinForms control receives no clicks at all).
    /// </summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class TmButton : Painted, ITappable
    {
        public string Icon;
        public Font IconFont;
        public float Radius = 10f;
        public float BorderWidth = 2f;
        public Color Fill, Fore, Border, HoverFill;
        public Color LockedFill = Theme.Slate300, LockedFore = Theme.Slate500, LockedBorder = Theme.Slate400;
        public bool WrapText;
        public TextFormatFlags HAlign = TextFormatFlags.HorizontalCenter;

        private bool _locked, _busy, _hover, _pressed;
        private Timer _spinTimer;
        private float _spinAngle;

        public TmButton(string text, BtnStyle style, float fontPx = 17, int weight = 700)
        {
            Text = text;
            Font = Theme.F(fontPx, weight);
            Cursor = Cursors.Hand;
            Height = 60;
            ApplyStyle(style);
        }

        public bool Locked
        {
            get { return _locked; }
            set { _locked = value; Cursor = value ? Cursors.No : Cursors.Hand; Invalidate(); }
        }

        /// <summary>Shows a spinner instead of the icon (LOG IN "Signing in...").</summary>
        public bool Busy
        {
            get { return _busy; }
            set
            {
                _busy = value;
                if (value)
                {
                    if (_spinTimer == null)
                    {
                        _spinTimer = new Timer { Interval = 30 };
                        _spinTimer.Tick += delegate { _spinAngle = (_spinAngle + 15) % 360; Invalidate(); };
                    }
                    _spinTimer.Start();
                }
                else if (_spinTimer != null)
                {
                    _spinTimer.Stop();
                }
                Invalidate();
            }
        }

        public void ApplyStyle(BtnStyle style)
        {
            BorderWidth = 2f;
            switch (style)
            {
                case BtnStyle.Primary:
                    Set(Theme.Primary, Color.White, Theme.Primary, Theme.PrimaryHover); break;
                case BtnStyle.Success:
                    Set(Theme.Green700, Color.White, Theme.Green800, Theme.Green800); break;
                case BtnStyle.Secondary:
                    Set(Color.White, Theme.Slate900, Theme.Slate400, Theme.Slate200); break;
                case BtnStyle.Warning:
                    Set(Theme.Amber700, Color.White, Theme.Amber800, Theme.Amber800); break;
                case BtnStyle.Danger:
                    Set(Theme.Red100, Theme.Red800, Theme.Red600, Theme.Hex("#fecaca")); break;
                case BtnStyle.HeaderSwitch:
                    Set(Theme.Slate700, Theme.Slate50, Theme.Slate500, Theme.Slate600);
                    BorderWidth = 1.5f; break;
                case BtnStyle.Undo:
                    Set(Theme.Hex("#f59e0b"), Theme.Slate900, Theme.Hex("#fbbf24"), Theme.Hex("#fbbf24")); break;
                case BtnStyle.Chip:
                    Set(Color.White, Theme.Slate800, Theme.Slate400, Theme.Slate200); break;
                case BtnStyle.ChipActive:
                    Set(Theme.Primary, Color.White, Theme.Primary, Theme.Primary); break;
                case BtnStyle.OverrideChip:
                    Set(Color.White, Theme.Amber900, Theme.Amber600, Theme.Hex("#fde68a")); break;
                case BtnStyle.OverrideChipSelected:
                    Set(Theme.Amber700, Color.White, Theme.Amber900, Theme.Amber700); break;
                case BtnStyle.TogglePw:
                    Set(Theme.Slate200, Theme.Slate900, Theme.Slate400, Theme.Slate300);
                    BorderWidth = 1.5f; Radius = 8; break;
                case BtnStyle.TogglePwRevealed:
                    Set(Theme.Amber100, Theme.Amber800, Theme.Amber600, Theme.Amber100);
                    BorderWidth = 1.5f; Radius = 8; break;
                case BtnStyle.ToastClose:
                    Set(Color.White, Theme.Green900, Theme.Green600, Theme.Hex("#bbf7d0")); break;
                case BtnStyle.ToastCloseAmber:
                    Set(Color.White, Theme.Amber900, Theme.Amber600, Theme.Hex("#bbf7d0")); break;
            }
            Invalidate();
        }

        private void Set(Color fill, Color fore, Color border, Color hover)
        {
            Fill = fill; Fore = fore; Border = border; HoverFill = hover;
        }

        /// <summary>Width that fits the content with the CSS horizontal padding (default 24 px).</summary>
        public int PreferredWidth(int padX = 24)
        {
            int w = Draw.Measure(Text ?? "", Font).Width + padX * 2 + 4;
            if (!string.IsNullOrEmpty(Icon)) w += Draw.Measure(Icon, IconFont ?? Theme.Sym(Font.Size)).Width + 10;
            return w;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);

            bool off = _locked || !Enabled;
            Color fill = off ? LockedFill : (_hover ? HoverFill : Fill);
            Color fore = off ? LockedFore : Fore;
            Color border = off ? LockedBorder : Border;

            var r = new RectangleF(0, 0, Width, Height);
            if (_pressed && !off) r.Inflate(-1, -1); // CSS transform: scale(0.99)
            Draw.Box(g, r, Radius, fill, border, BorderWidth);

            Font iconFont = IconFont ?? Theme.Sym(Font.Size + 1);
            bool hasIcon = !string.IsNullOrEmpty(Icon) || _busy;
            Size iconSize = _busy ? new Size(22, 22) : (hasIcon ? Draw.Measure(Icon, iconFont) : Size.Empty);
            int gap = hasIcon ? 10 : 0;

            if (WrapText)
            {
                var tb = new Rectangle(10, 4, Width - 20, Height - 8);
                Draw.WrappedText(g, Text, Font, fore, tb,
                                 TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            Size ts = Draw.Measure(Text ?? "", Font);
            int total = iconSize.Width + gap + ts.Width;
            int x = HAlign == TextFormatFlags.Left ? 16 : (Width - total) / 2;
            int cy = Height / 2;

            if (_busy)
            {
                var sr = new Rectangle(x, cy - 11, 22, 22);
                using (var p1 = new Pen(Color.FromArgb(90, fore), 3))
                    g.DrawEllipse(p1, sr);
                using (var p2 = new Pen(fore, 3))
                    g.DrawArc(p2, sr, _spinAngle, 90);
            }
            else if (hasIcon)
            {
                TextRenderer.DrawText(g, Icon, iconFont, new Point(x, cy - iconSize.Height / 2), fore,
                                      TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
            TextRenderer.DrawText(g, Text, Font, new Point(x + iconSize.Width + gap, cy - ts.Height / 2), fore,
                                  TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _spinTimer != null) _spinTimer.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>Static badge / tag / status pill that sizes itself to its text.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class PillLabel : Painted
    {
        public string Icon;
        public Color Fill = Theme.Slate100, Fore = Theme.Slate900, Border = Theme.Slate400;
        public float BorderWidth = 1.5f, Radius = 6f;
        public int PadX = 12, PadY = 4;

        public PillLabel(string text, float fontPx, int weight)
        {
            Text = text;
            Font = Theme.F(fontPx, weight);
            FitSize();
        }

        public PillLabel Colors(Color fill, Color fore, Color border, float borderWidth)
        {
            Fill = fill; Fore = fore; Border = border; BorderWidth = borderWidth;
            Invalidate();
            return this;
        }

        public void FitSize()
        {
            Font iconFont = Theme.Sym(Font.Size);
            Width = Draw.PillWidth(Text ?? "", Font, PadX, BorderWidth, Icon, iconFont);
            Height = Draw.Measure("Ag", Font).Height + PadY * 2 + (int)Math.Ceiling(BorderWidth * 2);
        }

        public void SetText(string text, string icon = null)
        {
            Text = text;
            Icon = icon;
            FitSize();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Draw.Smooth(e.Graphics);
            Draw.Pill(e.Graphics, Text ?? "", Font, Fill, Fore, Border, BorderWidth, 0, Height / 2,
                      PadX, PadY, Radius, Icon, Theme.Sym(Font.Size));
        }
    }

    /// <summary>Tall (70 px) text input: borderless TextBox inside a rounded box. Focus ring like the CSS.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class InputBox : Box, ITappable
    {
        public readonly TextBox TextBox;
        private readonly Color _idleFill, _focusFill;
        private readonly int _padX, _padY;
        public int RightInset; // room for a button inside (password Show/Hide)

        public InputBox(bool multiline, float fontPx, int padX = 18, int padY = 14)
        {
            _idleFill = Theme.Slate50;
            _focusFill = Color.White;
            _padX = padX;
            _padY = padY;
            BorderWidth = 2.5f;
            Radius = 10f;
            Border = Theme.Slate400;
            Fill = _idleFill;

            TextBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Theme.F(fontPx, 600),
                ForeColor = Theme.Slate900,
                BackColor = _idleFill,
                Multiline = multiline
            };
            if (multiline)
            {
                // Show the scrollbar only when the text overflows (like a CSS textarea)
                TextBox.TextChanged += delegate { UpdateScrollBars(); };
                TextBox.Resize += delegate { UpdateScrollBars(); };
            }
            TextBox.GotFocus += delegate { SetFocusLook(true); };
            TextBox.LostFocus += delegate { SetFocusLook(false); };
            Controls.Add(TextBox);
            Cursor = Cursors.IBeam;
            Click += delegate { TextBox.Focus(); };
        }

        private void UpdateScrollBars()
        {
            int textH = TextRenderer.MeasureText(TextBox.Text + "\n", TextBox.Font, new Size(TextBox.ClientSize.Width, int.MaxValue),
                                                 TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
            ScrollBars wanted = textH > TextBox.ClientSize.Height ? ScrollBars.Vertical : ScrollBars.None;
            if (TextBox.ScrollBars != wanted) TextBox.ScrollBars = wanted;
        }

        private void SetFocusLook(bool focused)
        {
            Border = focused ? Theme.Primary : Theme.Slate400;
            Fill = focused ? _focusFill : _idleFill;
            TextBox.BackColor = Fill;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (TextBox.Multiline)
            {
                TextBox.SetBounds(_padX, _padY, Width - _padX * 2 - RightInset, Height - _padY * 2);
            }
            else
            {
                int h = TextBox.PreferredHeight;
                TextBox.SetBounds(_padX, (Height - h) / 2, Width - _padX * 2 - RightInset, h);
            }
        }
    }

    /// <summary>Form label that focuses its input when tapped (like an HTML &lt;label for&gt;).</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class FieldLabel : Label, ITappable
    {
        public Control Target;

        public FieldLabel(string text)
        {
            Text = text;
            Font = Theme.F(16, 700);
            ForeColor = Theme.Slate800;
            BackColor = Color.Transparent;
            AutoSize = true;
            UseMnemonic = false;
            Click += delegate { if (Target != null) Target.Focus(); };
        }
    }

    /// <summary>The whole safety-gate row is one 68 px tap target with a 32 px checkbox drawn inside.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class CheckRow : Painted, ITappable
    {
        private bool _checked;
        private DateTime _nudgeUntil = DateTime.MinValue;
        private readonly Timer _nudgeTimer;
        public event EventHandler CheckedChanged;

        public CheckRow()
        {
            Font = Theme.F(18, 800);
            Cursor = Cursors.Hand;
            Height = 68;
            _nudgeTimer = new Timer { Interval = 2500 };
            _nudgeTimer.Tick += delegate { _nudgeTimer.Stop(); Invalidate(); };
        }

        public bool Checked
        {
            get { return _checked; }
            set { _checked = value; Invalidate(); }
        }

        /// <summary>Flash a "Tick the safety check first" message (tap on the locked Start button).</summary>
        public void Nudge()
        {
            _nudgeUntil = DateTime.Now.AddMilliseconds(2500);
            _nudgeTimer.Stop();
            _nudgeTimer.Start();
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            _checked = !_checked;
            _nudgeUntil = DateTime.MinValue;
            Invalidate();
            base.OnClick(e);
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            bool nudging = !_checked && DateTime.Now < _nudgeUntil;

            Color fill = _checked ? Theme.Green100 : Theme.Amber50;
            Color border = _checked ? Theme.Green600 : (nudging ? Theme.Red600 : Theme.Amber600);
            Color fore = _checked ? Theme.Green900 : Theme.Amber900;
            Draw.Box(g, new RectangleF(0, 0, Width, Height), 10, fill, border, nudging ? 3.5f : 2.5f);

            // 32 px checkbox
            var cb = new RectangleF(22, Height / 2f - 16, 32, 32);
            if (_checked)
            {
                Draw.FillRound(g, cb, 5, Theme.Green700);
                using (var pen = new Pen(Color.White, 4f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] { new PointF(cb.X + 8, cb.Y + 17), new PointF(cb.X + 14, cb.Y + 23), new PointF(cb.X + 25, cb.Y + 10) });
            }
            else
            {
                Draw.Box(g, cb, 5, Color.White, Theme.Slate500, 2f);
            }

            int textX = 22 + 32 + 16;
            int rightLimit = Width - 22;
            if (nudging)
            {
                const string msg = "⚠ Tick the safety check first";
                Size ms = Draw.Measure(msg, Theme.F(16, 800));
                rightLimit = Width - 22 - ms.Width - 16;
                Draw.Text(g, msg, Theme.F(16, 800), Theme.Red600, new Rectangle(Width - 22 - ms.Width, 0, ms.Width, Height));
            }
            Draw.Text(g, Text, Font, fore, new Rectangle(textX, 0, rightLimit - textX, Height));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _nudgeTimer.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>Controls with tappable regions inside them (gaps elsewhere count as dead taps).</summary>
    public interface IHitTappable
    {
        bool IsControlAt(Point p);
    }

    /// <summary>Details screen tab bar: "Fault &amp; Safety Gate" / "Additional Asset Info".</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class TabStrip : Painted, IHitTappable
    {
        public string ActiveTab = "fault";
        public event Action<string> TabClicked;

        private Rectangle _faultRect, _infoRect;
        private const string FaultText = "Fault & Safety Gate";
        private const string InfoText = "Additional Asset Info";

        public TabStrip()
        {
            Height = 70;
            Font = Theme.F(17, 800);
            BackColor = Theme.Slate50;
        }

        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.Slate50); }

        public bool IsControlAt(Point p) { return _faultRect.Contains(p) || _infoRect.Contains(p); }

        private void LayoutTabs()
        {
            int w1 = Draw.Measure(FaultText, Font).Width + Draw.Measure("⚠", Theme.Sym(18)).Width + 10 + 56 + 4;
            int w2 = Draw.Measure(InfoText, Font).Width + Draw.Measure("ⓘ", Theme.Sym(18)).Width + 10 + 56 + 4;
            _faultRect = new Rectangle(28, 8, w1, 60);
            _infoRect = new Rectangle(28 + w1 + 14, 8, w2, 60);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            LayoutTabs();
            if (_faultRect.Contains(e.Location) && TabClicked != null) TabClicked("fault");
            else if (_infoRect.Contains(e.Location) && TabClicked != null) TabClicked("info");
            base.OnMouseClick(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            LayoutTabs();
            Cursor = IsControlAt(e.Location) ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            LayoutTabs();

            // bottom border line
            using (var b = new SolidBrush(Theme.Slate300))
                g.FillRectangle(b, 0, Height - 2, Width, 2);

            PaintTab(g, _faultRect, "⚠", FaultText, ActiveTab == "fault");
            PaintTab(g, _infoRect, "ⓘ", InfoText, ActiveTab == "info");
        }

        private void PaintTab(Graphics g, Rectangle r, string icon, string text, bool active)
        {
            Color fill = active ? Color.White : Theme.Slate200;
            Color border = active ? Theme.Slate400 : Theme.Slate300;
            Color fore = active ? Theme.Slate900 : Theme.Slate700;

            var outer = new RectangleF(r.X, r.Y, r.Width, r.Height + (active ? 2 : 0));
            using (var path = Draw.TopRoundRect(outer, 10))
            using (var b = new SolidBrush(border))
                g.FillPath(b, path);
            var inner = new RectangleF(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 2 + (active ? 2 : 0));
            using (var path = Draw.TopRoundRect(inner, 8))
            using (var b = new SolidBrush(fill))
                g.FillPath(b, path);

            int x = r.X + 28;
            x += Draw.TextAt(g, icon, Theme.Sym(18), fore, x, r.Y + r.Height / 2) + 10;
            Draw.TextAt(g, text, Font, fore, x, r.Y + r.Height / 2);
        }
    }

    /// <summary>Small factory helpers for transparent text labels.</summary>
    public static class Ui
    {
        public static Label Label(string text, float px, int weight, Color color, bool autoSize = true)
        {
            return new Label
            {
                Text = text,
                Font = Theme.F(px, weight),
                ForeColor = color,
                BackColor = Color.Transparent,
                AutoSize = autoSize,
                UseMnemonic = false
            };
        }

        /// <summary>Label that wraps inside a fixed width; height measured from the text.</summary>
        public static Label Wrapped(string text, float px, int weight, Color color, int width)
        {
            var l = Label(text, px, weight, color, false);
            FitWrapped(l, width);
            return l;
        }

        /// <summary>Resize a non-autosize label to wrap its current text at the given width.</summary>
        public static void FitWrapped(Label l, int width)
        {
            l.Size = new Size(width, Draw.MeasureWrapped(l.Text ?? "", l.Font, width).Height + 4);
        }
    }
}
