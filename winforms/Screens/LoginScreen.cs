using System.Drawing;
using System.Windows.Forms;
using TrustMaint.UI;

namespace TrustMaint.Screens
{
    /// <summary>STATE 1: Login with active-session warning, 70 px inputs, Show/Hide password, 68 px LOG IN.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class LoginScreen : UserControl
    {
        public readonly SessionBar SessionBar;
        public readonly Box Card;
        public readonly Box ErrorBox;
        public readonly InputBox UserInput;
        public readonly InputBox PwInput;
        public readonly TmButton TogglePw;
        public readonly TmButton LoginButton;

        private readonly PillLabel _kicker;
        private readonly Label _title, _subtitle, _errorText;
        private readonly FieldLabel _userLabel, _pwLabel;

        public LoginScreen()
        {
            Name = "s1-login";
            Size = new Size(1280, 800);
            BackColor = Theme.Slate100;
            DoubleBuffered = true;

            SessionBar = new SessionBar { Location = new Point(0, 0), Size = new Size(1280, 82) };
            Controls.Add(SessionBar);

            Card = new Box { Fill = Color.White, Border = Theme.Slate300, BorderWidth = 2, Radius = 16, Width = 640, Name = "login-card" };
            Controls.Add(Card);

            _kicker = new PillLabel("TRUSTMAINT ESTATES & FACILITIES", 13, 800) { PadX = 12, PadY = 5 };
            _kicker.Colors(Theme.Sky100, Theme.Primary, Theme.Sky100, 0);
            _kicker.FitSize();
            _title = Ui.Label("Hospital Maintenance Sign-In", 28, 800, Theme.Slate900);
            _subtitle = Ui.Label("12\" Shared Ward Tablet • Enter technician credentials to load queue", 16, 400, Theme.Slate600);

            ErrorBox = new Box { Fill = Theme.Red100, Border = Theme.Red600, BorderWidth = 2, Radius = 8, Visible = false, Name = "login-error-msg" };
            _errorText = Ui.Label("Please enter both your technician username and password.", 15, 700, Theme.Red800);
            _errorText.Location = new Point(18, 14);
            ErrorBox.Controls.Add(_errorText);

            UserInput = new InputBox(false, 19) { Height = 70, Name = "input-username" };
            UserInput.TextBox.Text = "j.mason@trustmaint.nhs.uk";
            _userLabel = new FieldLabel("Technician Username / Trust Email") { Target = UserInput.TextBox };

            PwInput = new InputBox(false, 19) { Height = 70, Name = "input-password", RightInset = 146 };
            PwInput.TextBox.UseSystemPasswordChar = true;
            PwInput.TextBox.Text = "MaintShift2026";
            _pwLabel = new FieldLabel("Password") { Target = PwInput.TextBox };

            TogglePw = new TmButton("Show", BtnStyle.TogglePw, 16, 700) { Icon = "\U0001F441", Width = 144, Height = 60, Name = "btn-toggle-pw" };
            PwInput.Controls.Add(TogglePw);

            LoginButton = new TmButton("LOG IN", BtnStyle.Primary, 20, 700) { Height = 68, Name = "btn-login-submit" };

            Card.Controls.AddRange(new Control[] { _kicker, _title, _subtitle, ErrorBox, _userLabel, UserInput, _pwLabel, PwInput, LoginButton });
            LayoutCard();
        }

        private bool _errorShown;

        public void ShowError(bool visible)
        {
            _errorShown = visible;
            ErrorBox.Visible = visible;
            LayoutCard();
        }

        /// <summary>Stack the card contents top-to-bottom (CSS margins), then centre the card.</summary>
        public void LayoutCard()
        {
            const int x = 44, w = 552;
            int y = 36;

            _kicker.Location = new Point((640 - _kicker.Width) / 2, y);
            y += _kicker.Height + 10;
            _title.Location = new Point((640 - _title.PreferredWidth) / 2, y);
            y += _title.PreferredHeight + 6;
            _subtitle.Location = new Point((640 - _subtitle.PreferredWidth) / 2, y);
            y += _subtitle.PreferredHeight + 24;

            if (_errorShown)
            {
                ErrorBox.SetBounds(x, y, w, _errorText.PreferredHeight + 28);
                y += ErrorBox.Height + 18;
            }

            _userLabel.Location = new Point(x, y);
            y += _userLabel.PreferredHeight + 8;
            UserInput.SetBounds(x, y, w, 70);
            y += 70 + 20;

            _pwLabel.Location = new Point(x, y);
            y += _pwLabel.PreferredHeight + 8;
            PwInput.SetBounds(x, y, w, 70);
            TogglePw.Location = new Point(w - 3 - 5 - 144, 5);
            y += 70 + 20 + 6;

            LoginButton.SetBounds(x, y, w, 68);
            y += 68 + 34 + 2;

            Card.Height = y;
            Card.Location = new Point((1280 - 640) / 2, 82 + (718 - y) / 2);
        }
    }
}
