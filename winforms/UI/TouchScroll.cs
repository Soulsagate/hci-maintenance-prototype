using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using TrustMaint.Models;

namespace TrustMaint.UI
{
    /// <summary>
    /// Makes a window receive finger drags as plain mouse drags (no Windows pan gesture, no
    /// press-and-hold right-click, no flicks), so TouchScrollView can scroll smoothly itself.
    /// </summary>
    internal static class TouchHelper
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct GESTURECONFIG
        {
            public int dwID;
            public int dwWant;
            public int dwBlock;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetGestureConfig(IntPtr hwnd, int dwReserved, int cIDs, ref GESTURECONFIG pGestureConfig, int cbSize);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetProp(IntPtr hWnd, string lpString, IntPtr hData);

        private const int GC_ALLGESTURES = 0x00000001;
        private const int TABLET_DISABLE_PRESSANDHOLD = 0x00000001;
        private const int TABLET_DISABLE_FLICKS = 0x00010000;

        public static void EnableDirectTouch(IntPtr hwnd)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return;
            try
            {
                var gc = new GESTURECONFIG { dwID = 0, dwWant = 0, dwBlock = GC_ALLGESTURES };
                SetGestureConfig(hwnd, 0, 1, ref gc, Marshal.SizeOf(typeof(GESTURECONFIG)));
                SetProp(hwnd, "MicrosoftTabletPenServiceProperty",
                        new IntPtr(TABLET_DISABLE_PRESSANDHOLD | TABLET_DISABLE_FLICKS));
            }
            catch (Exception)
            {
                // Older Windows without touch APIs: mouse dragging still works
            }
        }
    }

    /// <summary>
    /// Smooth drag-to-scroll area (like a browser on a touchscreen): content follows the finger,
    /// keeps gliding after a flick, mouse wheel / touchpad scroll is animated, and a tap without
    /// movement is a tap. Draws its own thin scroll indicator (no WinForms scrollbar).
    /// </summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public abstract class TouchScrollView : Painted, ITappable
    {
        private const int DragThreshold = 8;   // px before a touch counts as a scroll, not a tap
        private const float Friction = 0.95f;  // per 15 ms frame
        private readonly Timer _anim = new Timer { Interval = 15 };
        private float _scrollY, _velocity;
        private float? _wheelTarget;
        private bool _down, _dragging;
        private Point _start, _last;
        private int _lastTick;

        protected int ContentHeight;

        /// <summary>A tap that did not land on anything tappable (logged as a dead tap).</summary>
        public event Action<Point> EmptyTapped;

        protected TouchScrollView()
        {
            _anim.Tick += delegate { Animate(); };
        }

        public int ScrollY
        {
            get { return (int)Math.Round(_scrollY); }
            set { StopAnimation(); _scrollY = Clamp(value); Invalidate(); }
        }

        protected int MaxScroll { get { return Math.Max(0, ContentHeight - Height); } }

        private float Clamp(float v) { return Math.Max(0, Math.Min(MaxScroll, v)); }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            TouchHelper.EnableDirectTouch(Handle);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _scrollY = Clamp(_scrollY);
        }

        // ---------- input ----------

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            StopAnimation();
            _down = true;
            _dragging = false;
            _start = _last = e.Location;
            _lastTick = Environment.TickCount;
            _velocity = 0;
            OnPressChanged(e.Location);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_down)
            {
                OnHover(e.Location);
                return;
            }
            if (!_dragging && Math.Abs(e.Y - _start.Y) > DragThreshold)
            {
                _dragging = true;
                OnPressChanged(null);
                _last = new Point(e.X, _start.Y + Math.Sign(e.Y - _start.Y) * DragThreshold);
            }
            if (_dragging)
            {
                int dy = e.Y - _last.Y;
                int now = Environment.TickCount;
                float dt = Math.Max(1, now - _lastTick);
                float v = -dy / dt; // px per ms
                _velocity = 0.7f * v + 0.3f * _velocity;
                _scrollY = Clamp(_scrollY - dy);
                _lastTick = now;
                Invalidate();
            }
            _last = e.Location;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_down) return;
            _down = false;
            OnPressChanged(null);
            if (!_dragging)
            {
                OnTap(e.Location);
                return;
            }
            if (Environment.TickCount - _lastTick > 80) _velocity = 0; // finger stopped before lifting
            if (Math.Abs(_velocity) > 0.05f) _anim.Start();             // flick: keep gliding
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            OnHover(new Point(-1, -1));
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _velocity = 0;
            _wheelTarget = Clamp((_wheelTarget ?? _scrollY) - e.Delta / 120f * 100f);
            _anim.Start();
        }

        private void Animate()
        {
            if (_wheelTarget.HasValue)
            {
                float d = _wheelTarget.Value - _scrollY;
                if (Math.Abs(d) < 0.5f)
                {
                    _scrollY = _wheelTarget.Value;
                    _wheelTarget = null;
                }
                else
                {
                    _scrollY += d * 0.25f;
                }
            }
            else
            {
                _scrollY = Clamp(_scrollY + _velocity * 15);
                _velocity *= Friction;
                if (Math.Abs(_velocity) < 0.02f || _scrollY <= 0 || _scrollY >= MaxScroll) _velocity = 0;
            }
            Invalidate();
            if (!_wheelTarget.HasValue && _velocity == 0) _anim.Stop();
        }

        private void StopAnimation()
        {
            _anim.Stop();
            _velocity = 0;
            _wheelTarget = null;
        }

        // ---------- hooks for subclasses ----------

        protected virtual void OnTap(Point p) { RaiseEmptyTapped(p); }
        protected virtual void OnHover(Point p) { }
        protected virtual void OnPressChanged(Point? p) { }
        protected abstract void PaintContent(Graphics g, int scrollY);

        protected void RaiseEmptyTapped(Point p)
        {
            if (EmptyTapped != null) EmptyTapped(p);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            PaintContent(g, ScrollY);

            // Thin scroll indicator (only when there is something to scroll)
            if (MaxScroll > 0)
            {
                float trackH = Height - 8;
                float h = Math.Max(40, trackH * Height / (float)ContentHeight);
                float y = 4 + (trackH - h) * (_scrollY / MaxScroll);
                Draw.FillRound(g, new RectangleF(Width - 9, y, 5, h), 2.5f, Color.FromArgb(170, Theme.Slate400));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _anim.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>Assigned job list: all cards painted in one smooth-scrolling view.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class JobListView : TouchScrollView
    {
        private List<Job> _jobs = new List<Job>();
        private readonly List<Rectangle> _rects = new List<Rectangle>();
        private int _hover = -1, _pressed = -1;

        public event Action<string> JobTapped;

        public JobListView()
        {
            BackColor = Theme.Slate100;
        }

        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.Slate100); }

        public void SetJobs(List<Job> jobs)
        {
            _jobs = jobs;
            _hover = _pressed = -1;
            LayoutCards();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            LayoutCards();
            base.OnResize(e);
        }

        private void LayoutCards()
        {
            _rects.Clear();
            int w = Width - 56;
            if (w <= 0) return;
            int y = 18;
            foreach (Job job in _jobs)
            {
                int h = JobCardRenderer.MeasureHeight(job, w);
                _rects.Add(new Rectangle(28, y, w, h));
                y += h + 18;
            }
            ContentHeight = y - 18 + 28;
        }

        private int HitIndex(Point p)
        {
            for (int i = 0; i < _rects.Count; i++)
            {
                Rectangle r = _rects[i];
                r.Offset(0, -ScrollY);
                if (r.Contains(p)) return i;
            }
            return -1;
        }

        protected override void OnTap(Point p)
        {
            int i = HitIndex(p);
            if (i >= 0)
            {
                if (JobTapped != null) JobTapped(_jobs[i].Id);
            }
            else
            {
                RaiseEmptyTapped(p);
            }
        }

        protected override void OnHover(Point p)
        {
            int i = HitIndex(p);
            Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
            if (i != _hover) { _hover = i; Invalidate(); }
        }

        protected override void OnPressChanged(Point? p)
        {
            int i = p.HasValue ? HitIndex(p.Value) : -1;
            if (i != _pressed) { _pressed = i; Invalidate(); }
        }

        protected override void PaintContent(Graphics g, int scrollY)
        {
            for (int i = 0; i < _rects.Count; i++)
            {
                Rectangle r = _rects[i];
                r.Offset(0, -scrollY);
                if (r.Bottom < 0 || r.Top > Height) continue;
                JobCardRenderer.Paint(g, r, _jobs[i], i == _hover || i == _pressed, i == _pressed);
            }
        }
    }

    /// <summary>Scrollable read-only text (the fault description box).</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class TextScrollView : TouchScrollView
    {
        public void SetText(string text)
        {
            Text = text ?? "";
            Measure();
            ScrollY = 0;
            Invalidate();
        }

        private int TextWidth { get { return Math.Max(10, Width - 16); } }

        private void Measure()
        {
            ContentHeight = Draw.MeasureWrapped(Text ?? "", Font, TextWidth).Height + 4;
        }

        protected override void OnResize(EventArgs e)
        {
            Measure();
            base.OnResize(e);
        }

        protected override void PaintContent(Graphics g, int scrollY)
        {
            Draw.WrappedText(g, Text ?? "", Font, ForeColor, new Rectangle(0, -scrollY, TextWidth, ContentHeight));
        }
    }
}
