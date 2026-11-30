using System;
using System.Windows.Forms;
using TrustMaint.Dialogs;
using TrustMaint.Logging;

namespace TrustMaint
{
    // =========================================================
    // USABILITY TEST LOGGER: HOTKEYS, SAVE, RESULTS
    // Ctrl+Shift+S start · Ctrl+Shift+E end early · Ctrl+Shift+L show results
    // =========================================================
    public partial class MainForm
    {
        private static void LogEvent(string name, object detail = null)
        {
            TestSession.Log(name, detail);
        }

        private static void SaveSession()
        {
            if (string.IsNullOrEmpty(TestSession.Participant) || !TestSession.Started) return;
            try
            {
                Summary summary = Summary.Build(TestSession.Participant, TestSession.Events, TestSession.NowT);
                Storage.Save(new SavedRecord { Summary = summary, Events = TestSession.Events });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[HCI] save failed: " + ex.Message);
            }
        }

        private void HandleHotkey(Keys key)
        {
            if (key == Keys.Escape)
            {
                Close(); // OnFormClosing saves an active session first
                return;
            }
            if (key == Keys.S)
            {
                using (var prompt = new ParticipantPromptForm())
                {
                    if (prompt.ShowDialog(this) != DialogResult.OK || prompt.ParticipantId.Length == 0) return;
                    TestSession.Reset(prompt.ParticipantId);
                }
                // Record which screen they start on so time on it is counted
                LogEvent("screen", currentScreenId);
            }
            else if (key == Keys.E)
            {
                if (!TestSession.Active) return;
                LogEvent("end-early");
                SaveSession();
                TestSession.Active = false;
            }
            else if (key == Keys.L)
            {
                ShowSavedResults();
            }
        }

        private void ShowSavedResults()
        {
            using (var results = new ResultsForm())
                results.ShowDialog(this);
        }
    }
}
