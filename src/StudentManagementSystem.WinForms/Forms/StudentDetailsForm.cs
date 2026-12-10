namespace StudentManagementSystem.WinForms.Forms;

public class StudentDetailsForm : BaseForm
{
    private readonly int _id;
    private readonly TableLayoutPanel _info = new() { ColumnCount = 4, Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = Color.Transparent };
    private readonly DataGridView _grid = Ui.NewGrid();
    private readonly Label _title = Ui.Lbl("Student Details", true, 18F);

    public StudentDetailsForm(int id)
    {
        _id = id;
        Text = "Student Details";
        ClientSize = new Size(900, 620);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;

        _info.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _info.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        var card = new CardPanel { Dock = DockStyle.Fill, Height = 310, Padding = new Padding(10) };
        card.Controls.Add(_info);

        var coursesTitle = Ui.Lbl("Enrolled Courses", true, 13F);
        coursesTitle.Margin = new Padding(0, 14, 0, 6);

        var close = Ui.Btn("Close", ButtonKind.Secondary, 110, 38);
        close.DialogResult = DialogResult.Cancel;
        var footer = Ui.Toolbar(close);
        footer.Margin = new Padding(0, 10, 0, 0);
        CancelButton = close;

        _title.Margin = new Padding(0, 0, 0, 10);
        Controls.Add(Ui.Page(_title, card, coursesTitle, _grid, footer));

        Load += async (_, _) => await SafeAsync(LoadAsync);
    }

    private void AddPair(string caption, string value)
    {
        var label = Ui.Lbl(caption, false, 9.5F, Theme.Muted);
        label.Margin = new Padding(3, 8, 3, 8);
        var text = Ui.Lbl(string.IsNullOrWhiteSpace(value) ? "-" : value, true, 10F);
        text.Margin = new Padding(3, 8, 3, 8);
        _info.Controls.Add(label);
        _info.Controls.Add(text);
    }

    private async Task LoadAsync()
    {
        var details = await App.CallAsync<IStudentService, StudentDetailsDto?>(s => s.GetDetailsAsync(_id));
        if (details == null)
        {
            ShowError("This student no longer exists.");
            Close();
            return;
        }

        _title.Text = details.FullName;
        AddPair("Student ID", details.StudentId);
        AddPair("Status", details.Status.ToString());
        AddPair("National ID", details.MaskedNationalId);
        AddPair("Date of Birth", details.DateOfBirth.ToString("yyyy-MM-dd"));
        AddPair("Gender", details.Gender.ToString());
        AddPair("Phone", details.PhoneNumber);
        AddPair("Email", details.Email);
        AddPair("Address", details.Address);
        AddPair("Faculty", details.Faculty);
        AddPair("Department", details.Department);
        AddPair("Academic Year", details.AcademicYear.ToString());
        AddPair("Active Enrollments", details.ActiveEnrollments.ToString());
        AddPair("Registered On", details.CreatedAt.ToString("yyyy-MM-dd HH:mm"));
        AddPair("Last Updated", details.UpdatedAt.ToString("yyyy-MM-dd HH:mm"));

        var enrollments = await App.CallAsync<IEnrollmentService, IReadOnlyList<EnrollmentDto>>(s => s.GetStudentEnrollmentsAsync(_id));
        Ui.Bind(_grid, enrollments);
        HideStudentColumns(_grid);
    }

    public static void HideStudentColumns(DataGridView grid)
    {
        foreach (var name in new[] { "StudentCode", "StudentName" })
        {
            if (grid.Columns.Contains(name))
                grid.Columns[name]!.Visible = false;
        }
    }
}
