namespace StudentManagementSystem.WinForms.Controls;

/// <summary>Shared student data-entry fields (registration form and admin add/edit form).</summary>
public class StudentFormPanel : UserControl
{
    private readonly TextBox _fullName = Ui.Txt(150);
    private readonly TextBox _nationalId = Ui.Txt(14);
    private readonly DateTimePicker _dob = new()
    {
        Format = DateTimePickerFormat.Short,
        MinDate = new DateTime(1920, 1, 1),
        MaxDate = DateTime.Today,
        Font = Theme.Regular
    };
    private readonly ComboBox _gender = Ui.Combo();
    private readonly TextBox _phone = Ui.Txt(20);
    private readonly TextBox _email = Ui.Txt(150);
    private readonly TextBox _address = Ui.Txt(250);
    private readonly ComboBox _faculty = Ui.Combo();
    private readonly ComboBox _department = Ui.Combo();
    private readonly ComboBox _year = Ui.Combo();
    private readonly ComboBox _status = Ui.Combo();
    private readonly TextBox _password = Ui.Txt(64, true);
    private readonly TextBox _confirm = Ui.Txt(64, true);

    private readonly bool _showStatus;
    private bool _initialized;

    public Dictionary<string, Control> Fields { get; } = new();

    public StudentFormPanel(bool showStatus, bool passwordRequired)
    {
        _showStatus = showStatus;
        AutoScroll = true;
        BackColor = Theme.Background;

        Ui.DigitsOnly(_nationalId);
        Ui.DigitsOnly(_phone, allowPlus: true);
        Ui.FillEnum<Gender>(_gender, null);
        Ui.FillYears(_year, false);
        Ui.FillEnum<StudentStatus>(_status, null);
        _dob.Value = DateTime.Today.AddYears(-18);

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            Padding = new Padding(4)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        var passwordLabel = passwordRequired ? "Password" : "New Password (leave blank to keep current)";
        var confirmLabel = passwordRequired ? "Confirm Password" : "Confirm New Password";

        AddRow(table, new FieldDef("FullName", "Full Name", _fullName), new FieldDef("NationalId", "National ID (14 digits)", _nationalId));
        AddRow(table, new FieldDef("DateOfBirth", "Date of Birth", _dob), new FieldDef("Gender", "Gender", _gender));
        AddRow(table, new FieldDef("PhoneNumber", "Phone Number", _phone), new FieldDef("Email", "Email", _email));
        AddRow(table, new FieldDef("Address", "Address", _address), null);
        AddRow(table, new FieldDef("FacultyId", "Faculty", _faculty), new FieldDef("DepartmentId", "Department", _department));
        AddRow(table, new FieldDef("AcademicYear", "Academic Year", _year), showStatus ? new FieldDef("Status", "Status", _status) : null);
        AddRow(table, new FieldDef("Password", passwordLabel, _password), new FieldDef("ConfirmPassword", confirmLabel, _confirm));

        Controls.Add(table);

        _faculty.SelectionChangeCommitted += async (_, _) =>
        {
            try
            {
                await ReloadDepartmentsAsync(null);
            }
            catch (Exception ex)
            {
                App.HandleException(ex, this);
            }
        };
    }

    private sealed class FieldDef
    {
        public FieldDef(string key, string label, Control control)
        {
            Key = key;
            Label = label;
            Control = control;
        }

        public string Key { get; }
        public string Label { get; }
        public Control Control { get; }
    }

    private void AddRow(TableLayoutPanel table, FieldDef? left, FieldDef? right)
    {
        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        if (left != null)
        {
            Fields[left.Key] = left.Control;
            table.Controls.Add(Ui.Field(left.Label, left.Control), 0, row);
        }
        if (right != null)
        {
            Fields[right.Key] = right.Control;
            table.Controls.Add(Ui.Field(right.Label, right.Control), 1, row);
        }

        if (right == null && left != null && left.Key == "Address")
            table.SetColumnSpan(table.GetControlFromPosition(0, row)!, 2);
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
            return;

        var faculties = await App.CallAsync<IDepartmentService, IReadOnlyList<LookupItem>>(s => s.GetFacultiesAsync());
        Ui.FillLookup(_faculty, faculties);
        await ReloadDepartmentsAsync(null);
        _initialized = true;
    }

    private async Task ReloadDepartmentsAsync(int? selectDepartmentId)
    {
        var facultyId = Ui.SelectedId(_faculty);
        var departments = await App.CallAsync<IDepartmentService, IReadOnlyList<LookupItem>>(s => s.GetDepartmentLookupAsync(facultyId));
        Ui.FillLookup(_department, departments);
        if (selectDepartmentId.HasValue)
            _department.SelectedValue = selectDepartmentId.Value;
    }

    public async Task LoadAsync(StudentInput input)
    {
        await InitializeAsync();

        _fullName.Text = input.FullName;
        _nationalId.Text = input.NationalId;
        _dob.Value = input.DateOfBirth.Date < _dob.MinDate ? _dob.MinDate
            : input.DateOfBirth.Date > _dob.MaxDate ? _dob.MaxDate : input.DateOfBirth.Date;
        _gender.SelectedItem = input.Gender;
        _phone.Text = input.PhoneNumber;
        _email.Text = input.Email;
        _address.Text = input.Address;
        _faculty.SelectedValue = input.FacultyId;
        await ReloadDepartmentsAsync(input.DepartmentId);
        _year.SelectedItem = input.AcademicYear;
        _status.SelectedItem = input.Status;
    }

    public StudentInput ToInput()
    {
        return new StudentInput
        {
            FullName = _fullName.Text,
            NationalId = _nationalId.Text,
            DateOfBirth = _dob.Value.Date,
            Gender = _gender.SelectedItem is Gender gender ? gender : Gender.Male,
            PhoneNumber = _phone.Text,
            Email = _email.Text,
            Address = _address.Text,
            FacultyId = Ui.SelectedId(_faculty) ?? 0,
            DepartmentId = Ui.SelectedId(_department) ?? 0,
            AcademicYear = _year.SelectedItem is int year ? year : 1,
            Status = _showStatus && _status.SelectedItem is StudentStatus status ? status : StudentStatus.Active,
            Password = _password.Text,
            ConfirmPassword = _confirm.Text
        };
    }
}
