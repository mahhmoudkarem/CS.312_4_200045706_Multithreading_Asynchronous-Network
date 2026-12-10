using StudentManagementSystem.Services.Validation;

namespace StudentManagementSystem.WinForms.Forms;

public class AddEditCourseForm : BaseForm
{
    private readonly int? _id;
    private readonly TextBox _code = Ui.Txt(20);
    private readonly TextBox _name = Ui.Txt(150);
    private readonly TextBox _description = Ui.Txt(500);
    private readonly NumericUpDown _credits = new()
    {
        Minimum = AcademicRules.MinCreditHours,
        Maximum = AcademicRules.MaxCreditHours,
        Value = 3,
        Font = Theme.Regular
    };
    private readonly ComboBox _department = Ui.Combo();
    private readonly ComboBox _year = Ui.Combo();
    private readonly ComboBox _semester = Ui.Combo();
    private readonly TextBox _instructor = Ui.Txt(100);
    private readonly Button _save = Ui.Btn("Save", ButtonKind.Primary, 120, 40);
    private readonly Button _cancel = Ui.Btn("Cancel", ButtonKind.Ghost, 110, 40);
    private readonly Dictionary<string, Control> _fields = new();

    public AddEditCourseForm(int? id = null)
    {
        _id = id;
        Text = id == null ? "Add Course" : "Edit Course";
        ClientSize = new Size(700, 540);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _description.Multiline = true;
        _description.Height = 70;
        _description.ScrollBars = ScrollBars.Vertical;
        Ui.FillYears(_year, false);
        Ui.FillEnum<Semester>(_semester, null);

        _fields["CourseCode"] = _code;
        _fields["CourseName"] = _name;
        _fields["Description"] = _description;
        _fields["CreditHours"] = _credits;
        _fields["DepartmentId"] = _department;
        _fields["AcademicYear"] = _year;
        _fields["Semester"] = _semester;
        _fields["InstructorName"] = _instructor;

        var title = Ui.Lbl(Text, true, 16F);
        title.Location = new Point(20, 14);

        var table = new TableLayoutPanel { Location = new Point(8, 52), Size = new Size(684, 400), ColumnCount = 2 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.Controls.Add(Ui.Field("Course Code", _code), 0, 0);
        table.Controls.Add(Ui.Field("Credit Hours", _credits), 1, 0);
        var nameField = Ui.Field("Course Name", _name);
        table.Controls.Add(nameField, 0, 1);
        table.SetColumnSpan(nameField, 2);
        table.Controls.Add(Ui.Field("Department", _department), 0, 2);
        table.Controls.Add(Ui.Field("Instructor (optional)", _instructor), 1, 2);
        table.Controls.Add(Ui.Field("Academic Year", _year), 0, 3);
        table.Controls.Add(Ui.Field("Semester", _semester), 1, 3);
        var descriptionField = Ui.Field("Description (optional)", _description);
        table.Controls.Add(descriptionField, 0, 4);
        table.SetColumnSpan(descriptionField, 2);

        _save.Location = new Point(440, 475);
        _cancel.Location = new Point(570, 475);
        _cancel.DialogResult = DialogResult.Cancel;
        CancelButton = _cancel;

        Controls.AddRange(new Control[] { title, table, _save, _cancel });

        _save.Click += async (_, _) => await SafeAsync(SaveAsync);
        Load += async (_, _) => await SafeAsync(LoadDataAsync);
    }

    private async Task LoadDataAsync()
    {
        var departments = await App.CallAsync<IDepartmentService, IReadOnlyList<LookupItem>>(s => s.GetDepartmentLookupAsync(null));
        Ui.FillLookup(_department, departments);

        if (_id == null)
            return;

        var existing = await App.CallAsync<ICourseService, CourseInput?>(s => s.GetForEditAsync(_id.Value));
        if (existing == null)
        {
            ShowError("This course no longer exists.");
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        _code.Text = existing.CourseCode;
        _name.Text = existing.CourseName;
        _description.Text = existing.Description ?? string.Empty;
        _credits.Value = Math.Min(_credits.Maximum, Math.Max(_credits.Minimum, existing.CreditHours));
        _department.SelectedValue = existing.DepartmentId;
        _year.SelectedItem = existing.AcademicYear;
        _semester.SelectedItem = existing.Semester;
        _instructor.Text = existing.InstructorName ?? string.Empty;
    }

    private async Task SaveAsync()
    {
        var input = new CourseInput
        {
            CourseCode = _code.Text,
            CourseName = _name.Text,
            Description = _description.Text,
            CreditHours = (int)_credits.Value,
            DepartmentId = Ui.SelectedId(_department) ?? 0,
            AcademicYear = _year.SelectedItem is int year ? year : 1,
            Semester = _semester.SelectedItem is Semester semester ? semester : Semester.First,
            InstructorName = _instructor.Text
        };

        var pre = CourseValidator.Validate(input);
        if (!ApplyResult(pre, _fields))
            return;

        _save.Enabled = false;
        try
        {
            OperationResult result;
            if (_id == null)
            {
                result = await App.CallAsync<ICourseService, OperationResult>(s => s.CreateAsync(input));
            }
            else
            {
                var id = _id.Value;
                result = await App.CallAsync<ICourseService, OperationResult>(s => s.UpdateAsync(id, input));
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
