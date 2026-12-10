using StudentManagementSystem.Services.Validation;

namespace StudentManagementSystem.WinForms.Forms;

public class StudentRegistrationForm : BaseForm
{
    private readonly StudentFormPanel _panel = new(showStatus: false, passwordRequired: true) { Dock = DockStyle.Fill };
    private readonly Button _register = Ui.Btn("Create Account", ButtonKind.Primary, 160, 40);
    private readonly Button _cancel = Ui.Btn("Cancel", ButtonKind.Ghost, 110, 40);

    public string? CreatedStudentId { get; private set; }

    public StudentRegistrationForm()
    {
        Text = "Student Registration";
        ClientSize = new Size(780, 700);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var title = Ui.Lbl("Create your student account", true, 18F);
        title.Margin = new Padding(14, 14, 0, 0);
        var subtitle = Ui.Lbl("Your Student ID is generated automatically after you register.", false, 10F, Theme.Muted);
        subtitle.Margin = new Padding(16, 0, 0, 8);

        var header = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Dock = DockStyle.Fill };
        header.Controls.Add(title);
        header.Controls.Add(subtitle);

        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Padding = new Padding(10) };
        buttons.Controls.Add(_cancel);
        buttons.Controls.Add(_register);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(_panel, 0, 1);
        layout.Controls.Add(buttons, 0, 2);
        Controls.Add(layout);

        _cancel.DialogResult = DialogResult.Cancel;
        CancelButton = _cancel;
        _register.Click += async (_, _) => await SafeAsync(RegisterAsync);
        Load += async (_, _) => await SafeAsync(() => _panel.InitializeAsync());
    }

    private async Task RegisterAsync()
    {
        var input = _panel.ToInput();

        // UI-level validation (instant feedback); the service validates again and checks the database.
        var pre = StudentValidator.Validate(input, App.Academic, requirePassword: true);
        if (!ApplyResult(pre, _panel.Fields))
            return;

        _register.Enabled = false;
        try
        {
            var result = await App.CallAsync<IStudentService, OperationResult<string>>(s => s.RegisterAsync(input));
            if (!ApplyResult(result, _panel.Fields))
                return;

            CreatedStudentId = result.Value;
            Dialogs.ShowStudentId(this, result.Value!);
            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            _register.Enabled = true;
        }
    }
}
