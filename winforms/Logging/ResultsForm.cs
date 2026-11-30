using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using TrustMaint.UI;

namespace TrustMaint.Logging
{
    /// <summary>Horizontal bars: seconds spent on each screen.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class ScreenBars : Painted
    {
        public Dictionary<string, double> Data = new Dictionary<string, double>();

        public static readonly string[] Order = { "s1-login", "s2-joblist", "s3-details", "s4-map", "s5-active", "s8-complete" };
        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "s1-login", "Login" }, { "s2-joblist", "Job List" }, { "s3-details", "Job Details" },
            { "s4-map", "Full Map" }, { "s5-active", "Active Timer" }, { "s8-complete", "Complete Job" }
        };

        public ScreenBars() { BackColor = Color.White; }

        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Color.White); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Draw.Smooth(g);
            Draw.Text(g, "SECONDS PER SCREEN", Theme.F(12, 800), Theme.Slate600, new Rectangle(0, 0, Width, 20));
            List<string> keys = Order.Where(k => Data.ContainsKey(k)).Concat(Data.Keys.Where(k => !Order.Contains(k))).ToList();
            if (keys.Count == 0)
            {
                Draw.Text(g, "No screen data.", Theme.F(13, 600), Theme.Slate500, new Rectangle(0, 24, Width, 24));
                return;
            }
            double max = Math.Max(1, keys.Max(k => Data[k]));
            int rowH = Math.Min(26, (Height - 24) / keys.Count);
            int y = 24;
            const int labelW = 120, valueW = 70;
            int barMax = Width - labelW - valueW - 16;
            foreach (string k in keys)
            {
                string name;
                if (!Names.TryGetValue(k, out name)) name = k;
                Draw.Text(g, name, Theme.F(13, 700), Theme.Slate800, new Rectangle(0, y, labelW, rowH));
                int w = (int)Math.Round(barMax * Data[k] / max);
                Draw.FillRound(g, new RectangleF(labelW, y + 4, Math.Max(3, w), rowH - 8), 4, Theme.Sky600);
                Draw.Text(g, Data[k].ToString("0.0", CultureInfo.InvariantCulture) + " s", Theme.F(13, 700), Theme.Slate900,
                          new Rectangle(labelW + Math.Max(3, w) + 8, y, valueW, rowH));
                y += rowH;
            }
        }
    }

    /// <summary>
    /// Moderator results panel: summary metrics (top), seconds per screen (middle), full event timeline (bottom),
    /// plus Export JSON / CSV, Copy and Delete. Open with Ctrl+Shift+L once you have the device back.
    /// </summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class ResultsForm : Form
    {
        private SortedDictionary<string, SavedRecord> _all;
        private readonly ComboBox _picker;
        private readonly FlowLayoutPanel _metrics;
        private readonly ScreenBars _bars;
        private readonly DataGridView _grid;
        private readonly Label _status;

        public ResultsForm()
        {
            Text = "Usability Test Results";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            KeyPreview = true;
            ClientSize = new Size(1160, 740);
            BackColor = Color.White;
            Font = Theme.F(13, 400);

            var title = Ui.Label("Usability Test Results", 20, 800, Theme.Slate900);
            title.Location = new Point(16, 16);

            _picker = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(300, 18), Width = 200 };
            _picker.SelectedIndexChanged += delegate { ShowSelected(); };

            var exportJson = MakeButton("Export JSON", 520);
            var exportCsv = MakeButton("Export CSV", 640);
            var copy = MakeButton("Copy JSON", 760);
            var delete = MakeButton("Delete", 880);
            var close = MakeButton("Close", 1000);
            exportJson.Click += delegate { ExportJson(); };
            exportCsv.Click += delegate { ExportCsv(); };
            copy.Click += delegate { CopyJson(); };
            delete.Click += delegate { DeleteSelected(); };
            close.Click += delegate { Close(); };

            _status = Ui.Label("", 12, 600, Theme.Slate500);
            _status.Location = new Point(16, 52);

            _metrics = new FlowLayoutPanel { Location = new Point(16, 76), Size = new Size(1128, 240), BackColor = Color.White };
            _bars = new ScreenBars { Location = new Point(16, 320), Size = new Size(1128, 170) };
            _grid = new DataGridView
            {
                Location = new Point(16, 498),
                Size = new Size(1128, 226),
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White
            };
            _grid.Columns.Add("n", "#");
            _grid.Columns.Add("t", "Time (s)");
            _grid.Columns.Add("name", "Event");
            _grid.Columns.Add("detail", "Detail");
            _grid.Columns[0].FillWeight = 6;
            _grid.Columns[1].FillWeight = 12;
            _grid.Columns[2].FillWeight = 22;
            _grid.Columns[3].FillWeight = 60;

            Controls.AddRange(new Control[] { title, _picker, exportJson, exportCsv, copy, delete, close, _status, _metrics, _bars, _grid });
            Reload();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) Close();
            base.OnKeyDown(e);
        }

        private Button MakeButton(string text, int x)
        {
            return new Button { Text = text, Location = new Point(x, 14), Size = new Size(112, 34) };
        }

        private void Reload()
        {
            _all = Storage.LoadAll();
            _picker.Items.Clear();
            foreach (SavedRecord rec in _all.Values) _picker.Items.Add(rec.Summary.Participant);
            _status.Text = _all.Count + " saved result(s) in " + Storage.Folder;
            if (_picker.Items.Count > 0) _picker.SelectedIndex = _picker.Items.Count - 1;
            else ShowSelected();
        }

        private SavedRecord Selected
        {
            get
            {
                if (_picker.SelectedItem == null) return null;
                SavedRecord rec;
                _all.TryGetValue("hci_" + _picker.SelectedItem, out rec);
                return rec ?? _all.Values.FirstOrDefault(r => r.Summary.Participant == (string)_picker.SelectedItem);
            }
        }

        private void ShowSelected()
        {
            _metrics.Controls.Clear();
            _grid.Rows.Clear();
            SavedRecord rec = Selected;
            if (rec == null)
            {
                _bars.Data = new Dictionary<string, double>();
                _bars.Invalidate();
                return;
            }
            Summary s = rec.Summary;
            AddTile("Participant", s.Participant);
            AddTile("Completion (s)", Num(s.CompletionSec));
            AddTile("Safety delay (s)", Num(s.SafetyDelaySec));
            AddTile("First job opened", s.FirstJobOpened ?? "—");
            AddTile("Wrong job opened", YesNo(s.WrongJobOpened));
            AddTile("Switch User tapped", YesNo(s.SwitchUserTapped));
            AddTile("Map opened", YesNo(s.MapOpened));
            AddTile("Asset tab opened", YesNo(s.AssetTabOpened));
            AddTile("Urgent filter used", YesNo(s.UrgentFilterUsed));
            AddTile("Pause reason", s.PauseReason ?? "—");
            AddTile("Stopped while paused", YesNo(s.StoppedWhilePaused));
            AddTile("Summary cancels", s.SummaryCancels.ToString());
            AddTile("Undo used", YesNo(s.UndoUsed));
            AddTile("Dead taps", s.DeadTaps.ToString());
            AddTile("Back navigations", s.BackNavigations.ToString());

            _bars.Data = s.SecondsPerScreen ?? new Dictionary<string, double>();
            _bars.Invalidate();

            int n = 1;
            foreach (LogEvent ev in rec.Events ?? new List<LogEvent>())
            {
                _grid.Rows.Add(n++, (ev.T / 1000.0).ToString("0.00", CultureInfo.InvariantCulture), ev.Name, Storage.DetailText(ev.Detail));
            }
        }

        private void AddTile(string label, string value)
        {
            var tile = new Box { Fill = Theme.Slate50, Border = Theme.Slate300, BorderWidth = 1.5f, Radius = 8, Size = new Size(216, 70), Margin = new Padding(0, 0, 9, 9) };
            var l = Ui.Label(label.ToUpperInvariant(), 11, 800, Theme.Slate600);
            l.Location = new Point(12, 9);
            var v = Ui.Label(value, 17, 800, Theme.Slate900, false);
            v.AutoEllipsis = true;
            v.SetBounds(12, 30, 196, 30);
            tile.Controls.Add(l);
            tile.Controls.Add(v);
            _metrics.Controls.Add(tile);
        }

        private static string Num(double? v)
        {
            return v.HasValue ? v.Value.ToString("0.0", CultureInfo.InvariantCulture) : "—";
        }

        private static string YesNo(bool b) { return b ? "Yes" : "No"; }

        private string AllJson()
        {
            return Storage.ToJson(_all);
        }

        private void CopyJson()
        {
            if (_all.Count == 0) return;
            Clipboard.SetText(AllJson());
            _status.Text = _all.Count + " result(s) copied to the clipboard as JSON.";
        }

        private void ExportJson()
        {
            if (_all.Count == 0) return;
            using (var dlg = new SaveFileDialog { Filter = "JSON|*.json", FileName = "hci_all_results.json", InitialDirectory = Storage.Folder })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                File.WriteAllText(dlg.FileName, AllJson());
                _status.Text = "Saved " + dlg.FileName;
            }
        }

        /// <summary>One row per participant (summaries), ready for Excel.</summary>
        private void ExportCsv()
        {
            if (_all.Count == 0) return;
            var sb = new StringBuilder();
            var cols = new List<string>
            {
                "participant", "completionSec", "safetyDelaySec", "firstJobOpened", "wrongJobOpened", "switchUserTapped",
                "mapOpened", "assetTabOpened", "urgentFilterUsed", "pauseReason", "stoppedWhilePaused", "summaryCancels",
                "undoUsed", "deadTaps", "backNavigations"
            };
            cols.AddRange(ScreenBars.Order.Select(k => "sec_" + k));
            sb.AppendLine(string.Join(",", cols));

            foreach (SavedRecord rec in _all.Values)
            {
                Summary s = rec.Summary;
                var row = new List<string>
                {
                    Csv(s.Participant), Num(s.CompletionSec).Replace("—", ""), Num(s.SafetyDelaySec).Replace("—", ""),
                    Csv(s.FirstJobOpened), YesNo(s.WrongJobOpened), YesNo(s.SwitchUserTapped), YesNo(s.MapOpened),
                    YesNo(s.AssetTabOpened), YesNo(s.UrgentFilterUsed), Csv(s.PauseReason), YesNo(s.StoppedWhilePaused),
                    s.SummaryCancels.ToString(), YesNo(s.UndoUsed), s.DeadTaps.ToString(), s.BackNavigations.ToString()
                };
                foreach (string k in ScreenBars.Order)
                {
                    double v;
                    row.Add(s.SecondsPerScreen != null && s.SecondsPerScreen.TryGetValue(k, out v)
                        ? v.ToString("0.0", CultureInfo.InvariantCulture) : "0");
                }
                sb.AppendLine(string.Join(",", row));
            }

            using (var dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "hci_summaries.csv", InitialDirectory = Storage.Folder })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                _status.Text = "Saved " + dlg.FileName;
            }
        }

        private static string Csv(string v)
        {
            if (string.IsNullOrEmpty(v)) return "";
            return v.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
        }

        /// <summary>Housekeeping: remove a participant's file once the JSON has been copied out.</summary>
        private void DeleteSelected()
        {
            SavedRecord rec = Selected;
            if (rec == null) return;
            string path = Storage.PathFor(rec.Summary.Participant);
            if (MessageBox.Show(this, "Permanently delete " + Path.GetFileName(path) + "? This cannot be undone.",
                                "Delete result", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
            if (File.Exists(path)) File.Delete(path);
            Reload();
        }
    }
}
