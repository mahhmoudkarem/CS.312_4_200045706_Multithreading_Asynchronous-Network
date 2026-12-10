namespace StudentManagementSystem.WinForms.Forms;

public class LoginForm : BaseForm
{
    private readonly Button _studentTab = Ui.Btn("Student", ButtonKind.Primary, 150, 36);
    private readonly Button _adminTab = Ui.Btn("Admin", ButtonKind.Ghost, 150, 36);
    private readonly TextBox _username = Ui.Txt(50);
    private readonly TextBox _password = Ui.Txt(64, true);
    private readonly CheckBox _showPassword = new() { Text = "Show password", AutoSize = true, ForeColor = Theme.Muted };
    private readonly Button _login = Ui.Btn("Sign In", ButtonKind.Primary, 310, 42);
    private readonly LinkLabel _register = new() { Text = "New student? Create an account", AutoSize = true, LinkColor = Theme.Primary };
    private readonly Panel _usernameField;
    private readonly Dictionary<string, Control> _fields = new();
    private readonly Panel _card = new() { Size = new Size(340, 440) };
    private bool _isAdmin;

    public LoginForm()
    {
        Text = "Student Management System - Sign In";
        ClientSize = new Size(920, 560);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        _usernameField = Ui.Field("Student ID", _username, 340);
        var passwordField = Ui.Field("Password", _password, 340);
        _fields["Username"] = _username;
        _fields["Password"] = _password;

        var heading = Ui.Lbl("Welcome back", true, 20F);
        heading.Location = new Point(0, 0);
        var sub = Ui.Lbl("Sign in to continue", false, 10F, Theme.Muted);
        sub.Location = new Point(2, 40);

        _studentTab.Location = new Point(0, 80);
        _adminTab.Location = new Point(160, 80);
        _studentTab.Click += (_, _) => SetRole(false);
        _adminTab.Click += (_, _) => SetRole(true);

        _usernameField.Location = new Point(-6, 130);
        passwordField.Location = new Point(-6, 200);
        _showPassword.Location = new Point(0, 272);
        _showPassword.CheckedChanged += (_, _) => _password.UseSystemPasswordChar = !_showPassword.Checked;
        _login.Location = new Point(0, 310);
        _login.Click += async (_, _) => await SafeAsync(LoginAsync);
        _register.Location = new Point(0, 368);
        _register.LinkClicked += (_, _) => OpenRegistration();

        _card.Controls.AddRange(new Control[] { heading, sub, _studentTab, _adminTab, _usernameField, passwordField, _showPassword, _login, _register });

        var right = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        right.Controls.Add(_card);
        right.Resize += (_, _) => CenterCard(right);

        var left = new Panel { Dock = DockStyle.Left, Width = 380, BackColor = Theme.Secondary };
        var brand = Ui.Lbl("Student\nManagement\nSystem", true, 28F, Color.White);
        brand.Location = new Point(40, 150);
        var tagline = Ui.Lbl("Faculty of Computers and Information", false, 11F, ColorTranslator.FromHtml("#94A3B8"));
        tagline.Location = new Point(44, 320);
        left.Controls.Add(brand);
        left.Controls.Add(tagline);

        Controls.Add(right);
        Controls.Add(left);
        AcceptButton = _login;

        Shown += (_, _) => CenterCard(right);
    }

    private void CenterCard(Control host)
    {
        _card.Left = Math.Max(0, (host.Width - _card.Width) / 2);
        _card.Top = Math.Max(0, (host.Height - _card.Height) / 2);
    }

    private void SetRole(bool admin)
    {
        _isAdmin = admin;
        StyleTab(_studentTab, !admin);
        StyleTab(_adminTab, admin);
        ((Label)_usernameField.Controls[0]).Text = admin ? "Username" : "Student ID";
        _username.Clear();
        _username.Focus();
        ApplyResult(OperationResult.Success(), _fields);
    }

    private static void StyleTab(Button button, bool active)
    {
        button.BackColor = active ? Theme.Primary : Theme.Surface;
        button.ForeColor = active ? Color.White : Theme.Secondary;
        button.FlatAppearance.BorderSize = active ? 0 : 1;
        button.FlatAppearance.BorderColor = Theme.Border;
    }

    private async Task LoginAsync()
    {
        var role = _isAdmin ? AppRoles.Admin : AppRoles.Student;
        var username = _username.Text;
        var password = _password.Text;

        _login.Enabled = false;
        try
        {
            var result = await App.CallAsync<IAuthService, OperationResult<CurrentUserInfo>>(s => s.LoginAsync(username, password, role));
            if (ApplyResult(result, _fields))
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }
        finally
        {
            _login.Enabled = true;
        }
    }

    private void OpenRegistration()
    {
        using var form = new StudentRegistrationForm();
        if (form.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(form.CreatedStudentId))
        {
            SetRole(false);
            _username.Text = form.CreatedStudentId;
            _password.Focus();
        }
    }
}
