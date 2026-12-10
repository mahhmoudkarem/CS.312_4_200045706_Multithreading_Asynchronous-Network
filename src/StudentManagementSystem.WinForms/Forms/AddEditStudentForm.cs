using StudentManagementSystem.Services.Validation;

namespace StudentManagementSystem.WinForms.Forms;

public class AddEditStudentForm : BaseForm
{
    private readonly int? _id;
    private readonly StudentFormPanel _panel;
    private readonly Button _save = Ui.Btn("Save", ButtonKind.Primary, 120, 40);
    private readonly Button _cancel = Ui.Btn("Cancel", ButtonKind.Ghost, 110, 40);

    public AddEditStudentForm(int? id = null)
    {
        _id = id;
        _panel = new StudentFormPanel(showStatus: true, passwordRequired: id == null) { Dock = DockStyle.Fill };

        Text = id == null ? "Add Student" : "Edit Student";
        ClientSize = new Size(780, 640);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var title = Ui.Lbl(Text, true, 18F);
        title.Margin = new Padding(14, 14, 0, 8);

        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Padding = new Padding(10) };
        buttons.Controls.Add(_cancel);
        buttons.Controls.Add(_save);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(_panel, 0, 1);
        layout.Controls.Add(buttons, 0, 2);
        Controls.Add(layout);

        _cancel.DialogResult = DialogResult.Cancel;
        CancelButton = _cancel;
        _save.Click += async (_, _) => await SafeAsync(SaveAsync);
        Load += async (_, _) => await SafeAsync(LoadDataAsync);
    }

    private async Task LoadDataAsync()
    {
        if (_id == null)
        {
            await _panel.InitializeAsync();
            return;
        }

        var existing = await App.CallAsync<IStudentService, StudentInput?>(s => s.GetForEditAsync(_id.Value));
        if (existing == null)
        {
            ShowError("This student no longer exists.");
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }
        await _panel.LoadAsync(existing);
    }

    private async Task SaveAsync()
    {
        var input = _panel.ToInput();

        var pre = StudentValidator.Validate(input, App.Academic, requirePassword: _id == null);
        if (!ApplyResult(pre, _panel.Fields))
            return;

        _save.Enabled = false;
        try
        {
            OperationResult result;
            string? newStudentId = null;

            if (_id == null)
            {
                var created = await App.CallAsync<IStudentService, OperationResult<string>>(s => s.CreateAsync(input));
                newStudentId = created.Value;
                result = created;
            }
            else
            {
                var id = _id.Value;
                result = await App.CallAsync<IStudentService, OperationResult>(s => s.UpdateAsync(id, input));
            }

            if (!ApplyResult(result, _panel.Fields))
                return;

            if (newStudentId != null)
                ShowInfo($"Student created successfully.\n\nGenerated Student ID: {newStudentId}");

            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            _save.Enabled = true;
        }
    }
}
