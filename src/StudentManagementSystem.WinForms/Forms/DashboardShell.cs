namespace StudentManagementSystem.WinForms.Forms;

/// <summary>Sidebar + header + content area shared by the admin and student dashboards.</summary>
public abstract class DashboardShell : BaseForm
{
    private readonly FlowLayoutPanel _nav = new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        BackColor = Theme.Secondary,
        Padding = new Padding(0, 10, 0, 0)
    };
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = Theme.Background };
    private readonly Label _headerTitle = Ui.Lbl(string.Empty, true, 13F);
    private readonly List<Button> _buttons = new();
    private Control? _currentView;

    protected DashboardShell(string windowTitle, string subtitle, string userName)
    {
        Text = windowTitle;
        ClientSize = new Size(1280, 780);
        MinimumSize = new Size(1100, 680);
        StartPosition = FormStartPosition.CenterScreen;

        // ---- sidebar
        var sidebar = new Panel { Dock = DockStyle.Left, Width = 240, BackColor = Theme.Secondary };

        var brand = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Theme.Secondary };
        var brandTitle = Ui.Lbl("Student\nManagement", true, 15F, Color.White);
        brandTitle.Location = new Point(20, 16);
        var brandSub = Ui.Lbl(subtitle, false, 9F, ColorTranslator.FromHtml("#94A3B8"));
        brandSub.Location = new Point(22, 66);
        brand.Controls.Add(brandTitle);
        brand.Controls.Add(brandSub);

        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 112,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Theme.Secondary,
            Padding = new Padding(16, 8, 0, 0)
        };
        var changePassword = Ui.Btn("Change Password", ButtonKind.Ghost, 208, 38);
        changePassword.Margin = new Padding(0, 0, 0, 8);
        var logout = Ui.Btn("Sign Out", ButtonKind.Danger, 208, 38);
        bottom.Controls.Add(changePassword);
        bottom.Controls.Add(logout);

        sidebar.Controls.Add(_nav);
        sidebar.Controls.Add(bottom);
        sidebar.Controls.Add(brand);

        // ---- header
        var header = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Theme.Surface };
        _headerTitle.Location = new Point(24, 18);
        var user = Ui.Lbl(userName, true, 10.5F, Theme.Muted);
        user.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        user.Location = new Point(header.Width - 320, 20);
        header.Controls.Add(_headerTitle);
        header.Controls.Add(user);
        header.Resize += (_, _) => user.Left = Math.Max(240, header.Width - user.Width - 24);

        var right = new Panel { Dock = DockStyle.Fill };
        right.Controls.Add(_content);
        right.Controls.Add(header);

        Controls.Add(right);
        Controls.Add(sidebar);

        changePassword.Click += (_, _) =>
        {
            using var form = new ChangePasswordForm();
            form.ShowDialog(this);
        };
        logout.Click += (_, _) =>
        {
            if (!Confirm("Do you want to sign out?", "Sign out"))
                return;
            App.LogoutRequested = true;
            Close();
        };
    }

    protected Button AddNav(string text, Func<Control> viewFactory)
    {
        var button = new Button
        {
            Text = "   " + text,
            Width = 240,
            Height = 46,
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 10.5F),
            ForeColor = ColorTranslator.FromHtml("#CBD5E1"),
            BackColor = Theme.Secondary,
            Margin = new Padding(0),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Theme.SecondaryLight;
        button.Click += (_, _) => Navigate(button, viewFactory);

        _buttons.Add(button);
        _nav.Controls.Add(button);
        return button;
    }

    protected void Navigate(Button button, Func<Control> viewFactory)
    {
        foreach (var other in _buttons)
        {
            var active = other == button;
            other.BackColor = active ? Theme.Primary : Theme.Secondary;
            other.ForeColor = active ? Color.White : ColorTranslator.FromHtml("#CBD5E1");
        }

        _headerTitle.Text = button.Text.Trim();

        if (_currentView != null)
        {
            _content.Controls.Remove(_currentView);
            _currentView.Dispose();
        }

        var view = viewFactory();
        view.Dock = DockStyle.Fill;
        _content.Controls.Add(view);
        _currentView = view;
        if (view is Form form)
            form.Show();
    }

    /// <summary>Opens the first navigation entry once the form is shown.</summary>
    protected void OpenFirstView()
    {
        Shown += (_, _) =>
        {
            if (_buttons.Count > 0)
                _buttons[0].PerformClick();
        };
    }

    protected void NavigateByIndex(int index)
    {
        if (index >= 0 && index < _buttons.Count)
            _buttons[index].PerformClick();
    }
}
