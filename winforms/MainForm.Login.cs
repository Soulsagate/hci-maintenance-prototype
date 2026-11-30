using System.Linq;
using System.Windows.Forms;
using TrustMaint.Models;
using TrustMaint.UI;

namespace TrustMaint
{
    // =========================================================
    // SCREEN 1 LOGIC: LOGIN, SWITCH USER, 3s AUTO-MASK, DEBOUNCE
    // =========================================================
    public partial class MainForm
    {
        private Timer passwordMaskTimer;
        private Timer passwordCountdownTimer;
        private Timer loginDelayTimer;
        private int passwordRemaining;
        private bool isLoggingIn;

        private void HandleLoginSwitchUser()
        {
            LogEvent("switch-user");
            state.PreviousSessionUser = null;
            s1.SessionBar.SetState(true, "Previous session signed out — Enter your technician credentials below");
            s1.UserInput.TextBox.Text = "";
            s1.UserInput.TextBox.Focus();
        }

        private void MaskPasswordImmediately()
        {
            if (passwordMaskTimer != null) { passwordMaskTimer.Stop(); passwordMaskTimer.Dispose(); passwordMaskTimer = null; }
            if (passwordCountdownTimer != null) { passwordCountdownTimer.Stop(); passwordCountdownTimer.Dispose(); passwordCountdownTimer = null; }
            s1.PwInput.TextBox.UseSystemPasswordChar = true;
            s1.TogglePw.ApplyStyle(BtnStyle.TogglePw);
            s1.TogglePw.Icon = "\U0001F441";
            s1.TogglePw.Text = "Show";
        }

        private void TogglePasswordVisibility()
        {
            TextBox pw = s1.PwInput.TextBox;
            if (!pw.UseSystemPasswordChar)
            {
                LogEvent("pw-toggle", false);
                MaskPasswordImmediately();
                return;
            }

            LogEvent("pw-toggle", true);
            pw.UseSystemPasswordChar = false;
            s1.TogglePw.ApplyStyle(BtnStyle.TogglePwRevealed);
            s1.TogglePw.Icon = null;
            passwordRemaining = 3;
            s1.TogglePw.Text = "Hide (" + passwordRemaining + "s)";

            passwordCountdownTimer = new Timer { Interval = 1000 };
            passwordCountdownTimer.Tick += delegate
            {
                passwordRemaining -= 1;
                if (passwordRemaining > 0) s1.TogglePw.Text = "Hide (" + passwordRemaining + "s)";
            };
            passwordCountdownTimer.Start();

            // Auto re-mask after 3 seconds (shared ward tablet — shoulder-surfing risk)
            passwordMaskTimer = new Timer { Interval = 3000 };
            passwordMaskTimer.Tick += delegate { MaskPasswordImmediately(); };
            passwordMaskTimer.Start();
        }

        private static TechUser ParseTechnicianIdentity(string rawUsername)
        {
            string clean = rawUsername.Trim();
            if (clean.Length == 0 || clean.ToLowerInvariant().StartsWith("j.mason"))
                return new TechUser { Name = "J. Mason", Id = "Tech #104", Initials = "JM" };

            string localPart = clean.Split('@')[0];
            string[] parts = localPart.Split(new[] { '.', '_', '-' }, System.StringSplitOptions.RemoveEmptyEntries);
            string formattedName = string.Join(". ", parts.Select(p => char.ToUpperInvariant(p[0]) + p.Substring(1).ToLowerInvariant()));
            string initials = string.Concat(parts.Take(2).Select(p => char.ToUpperInvariant(p[0])));
            return new TechUser
            {
                Name = formattedName.Length > 0 ? formattedName : "Technician",
                Id = "Tech #104",
                Initials = initials.Length > 0 ? initials : "TM"
            };
        }

        private void HandleLoginSubmit()
        {
            // Debounce: LOG IN looks disabled while signing in, so a repeat tap is logged, not acted on
            if (isLoggingIn)
            {
                LogEvent("login-double-tap");
                return;
            }
            LogEvent("login-submit");

            string usernameVal = s1.UserInput.TextBox.Text.Trim();
            string passwordVal = s1.PwInput.TextBox.Text.Trim();

            MaskPasswordImmediately();

            if (usernameVal.Length == 0 || passwordVal.Length == 0)
            {
                s1.ShowError(true);
                return;
            }
            s1.ShowError(false);

            isLoggingIn = true;
            s1.LoginButton.Locked = true;
            s1.LoginButton.Busy = true;
            s1.LoginButton.Text = "Signing in...";

            loginDelayTimer = new Timer { Interval = 450 };
            loginDelayTimer.Tick += delegate
            {
                loginDelayTimer.Stop();
                loginDelayTimer.Dispose();
                CompleteLogin(usernameVal);
            };
            loginDelayTimer.Start();
        }

        private void CompleteLogin(string usernameVal)
        {
            TechUser user = ParseTechnicianIdentity(usernameVal);
            state.CurrentUser = user;
            state.PreviousSessionUser = user.Name + " (" + user.Id + ")";
            state.LoginToastVisible = true;

            s2.Header.SetUser(user.Name, user.Id + " • Estates & Medical Gas", user.Initials);
            s3.Header.SetUser(user.Name, user.Id, user.Initials);
            s5.Header.SetUser(user.Name, user.Id, user.Initials);
            s8.Header.SetUser(user.Name, user.Id, user.Initials);

            s2.Toast.SetState(false, "Signed in as " + user.Name + " (" + user.Id + ") — Active shift session verified.");
            s2.ToastShown = true;

            isLoggingIn = false;
            s1.LoginButton.Busy = false;
            s1.LoginButton.Locked = false;
            s1.LoginButton.Text = "LOG IN";

            ShowScreen("s2-joblist");
            RenderJobList();
        }

        private void HandleSignOutToLogin()
        {
            HideAllOverlays();
            string signedName = state.CurrentUser != null
                ? state.CurrentUser.Name + " (" + state.CurrentUser.Id + ")"
                : "A. Hassan (Tech #089)";
            s1.SessionBar.SetState(false, "Currently signed in: " + signedName + " — Verify your identity before starting a shift");
            state.CurrentUser = null;
            ShowScreen("s1-login");
        }
    }
}
