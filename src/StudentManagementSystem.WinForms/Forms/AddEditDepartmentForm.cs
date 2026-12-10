namespace StudentManagementSystem.WinForms.Forms;

public class AddEditDepartmentForm : BaseForm
{
    private readonly int? _id;
    private readonly TextBox _name = Ui.Txt(100);
    private readonly TextBox _code = Ui.Txt(10);
    private readonly ComboBox _faculty = Ui.Combo();
    private readonly TextBox _description = Ui.Txt(500);
    private readonly Button _save = Ui.Btn("Save", ButtonKind.Primary, 120, 40);
    private readonly Button _cancel = Ui.Btn("Cancel", ButtonKind.Ghost, 110, 40);
    private readonly Dictionary<string, Control> _fields = new();

    public AddEditDepartmentForm(int? id = null)
    {
        _id = id;
        Text = id == null ? "Add Department" : "Edit Department";
        ClientSize = new Size(480, 470);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _description.Multiline = true;
        _description.Height = 80;
        _description.ScrollBars = ScrollBars.Vertical;

        _fields["Name"] = _name;
        _fields["Code"] = _code;
        _fields["FacultyId"] = _faculty;
        _fields["Description"] = _description;

        var title = Ui.Lbl(Text, true, 16F);
        title.Location = new Point(20, 16);

        var nameField = Ui.Field("Department Name", _name, 430);
        nameField.Location = new Point(14, 56);
        var codeField = Ui.Field("Code (e.g. CS)", _code, 430);
        codeField.Location = new Point(14, 120);
        var facultyField = Ui.Field("Faculty", _faculty, 430);
        facultyField.Location = new Point(14, 184);
        var descriptionField = Ui.Field("Description (optional)", _description, 430);
        descriptionField.Location = new Point(14, 248);

        _save.Location = new Point(230, 390);
        _cancel.Location = new Point(360, 390);
        _cancel.DialogResult = DialogResult.Cancel;
        CancelButton = _cancel;

        Controls.AddRange(new Control[] { title, nameField, codeField, facultyField, descriptionField, _save, _cancel });

        _save.Click += async (_, _) => await SafeAsync(SaveAsync);
        Load += async (_, _) => await SafeAsync(LoadDataAsync);
    }

    private async Task LoadDataAsync()
    {
        var faculties = await App.CallAsync<IDepartmentService, IReadOnlyList<LookupItem>>(s => s.GetFacultiesAsync());
        Ui.FillLookup(_faculty, faculties);

        if (_id == null)
            return;

        var existing = await App.CallAsync<IDepartmentService, DepartmentInput?>(s => s.GetForEditAsync(_id.Value));
        if (existing == null)
        {
            ShowError("This department no longer exists.");
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        _name.Text = existing.Name;
        _code.Text = existing.Code;
        _faculty.SelectedValue = existing.FacultyId;
        _description.Text = existing.Description ?? string.Empty;
    }

    private async Task SaveAsync()
    {
        var input = new DepartmentInput
        {
            Name = _name.Text,
            Code = _code.Text,
            FacultyId = Ui.SelectedId(_faculty) ?? 0,
            Description = _description.Text
        };

        var pre = StudentManagementSystem.Services.Validation.DepartmentValidator.Validate(input);
        if (!ApplyResult(pre, _fields))
            return;

        _save.Enabled = false;
        try
        {
            OperationResult result;
            if (_id == null)
            {
                result = await App.CallAsync<IDepartmentService, OperationResult>(s => s.CreateAsync(input));
            }
            else
            {
                var id = _id.Value;
                result = await App.CallAsync<IDepartmentService, OperationResult>(s => s.UpdateAsync(id, input));
            }

            if (!ApplyResult(result, _fields))
                return;

            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            _save.Enabled = true;
        }
    }
}
