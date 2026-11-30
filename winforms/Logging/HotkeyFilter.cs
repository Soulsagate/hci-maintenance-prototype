using System;
using System.Windows.Forms;

namespace TrustMaint.Logging
{
    /// <summary>
    /// Catches the moderator hotkeys (Ctrl+Shift+S / E / L) and Esc for the whole application, whatever has
    /// focus — a text box, a dialog, or nothing after a dialog closes.
    /// </summary>
    public class HotkeyFilter : IMessageFilter
    {
        private const int WM_KEYDOWN = 0x0100;
        private readonly Action<Keys> _handler;
        private bool _busy;

        public HotkeyFilter(Action<Keys> handler)
        {
            _handler = handler;
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_KEYDOWN || _busy) return false;
            Keys key = (Keys)(int)m.WParam & Keys.KeyCode;
            bool ctrl = (Control.ModifierKeys & Keys.Control) == Keys.Control;
            bool shift = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;

            // Esc = exit, but only when no dialog / prompt / results window is open
            // (a mandatory pause reason can't be skipped this way).
            if (key == Keys.Escape && !ctrl && !shift && Application.OpenForms.Count == 1)
            {
                _handler(Keys.Escape);
                return true;
            }

            // Backup keys in case another program grabs Ctrl+Shift+S/E/L: F6 start, F7 end early, F8 results
            if (!ctrl && !shift && (key == Keys.F6 || key == Keys.F7 || key == Keys.F8))
            {
                _busy = true;
                try { _handler(key == Keys.F6 ? Keys.S : key == Keys.F7 ? Keys.E : Keys.L); }
                finally { _busy = false; }
                return true;
            }

            if (!ctrl || !shift || (key != Keys.S && key != Keys.E && key != Keys.L)) return false;

            _busy = true; // ignore repeats while a prompt / results window is open
            try { _handler(key); }
            finally { _busy = false; }
            return true;
        }
    }
}
