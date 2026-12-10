namespace StudentManagementSystem.WinForms.Forms;

/// <summary>
/// Student mode (studentDbId supplied): embedded page where the student enrolls in available courses.
/// Admin mode (studentDbId = null): dialog where the admin looks a student up by Student ID and enrolls them.
/// </summary>
public class CourseEnrollmentForm : BaseForm
{
    private readonly bool _adminMode;
    private int? _studentDbId;

    private readonly TextBox _studentCode = Ui.Txt(20);
    private readonly Button _find = Ui.Btn("Find Student", ButtonKind.Secondary, 130);
    private readonly Label _studentInfo = Ui.Lbl(string.Empty, true, 10.5F, Theme.Primary);
    private readonly DataGridView _available = Ui.NewGrid();
    private readonly DataGridView _enrolled = Ui.NewGrid();
    private readonly Label _availableTitle = Ui.Lbl("Available courses", true, 13F);
    private readonly Label _enrolledTitle = Ui.Lbl("Enrolled courses", true, 13F);
    private readonly Button _enroll = Ui.Btn("Enroll in Selected Course", ButtonKind.Success, 210);

    public CourseEnrollmentForm(int? studentDbId)
    {
        _studentDbId = studentDbId;
        _adminMode = studentDbId == null;

        Font = Theme.Regular;
        BackColor = Theme.Background;

        var title = Ui.Lbl(_adminMode ? "Enroll a Student" : "Course Enrollment", true, 20F);
        title.Margin = new Padding(0, 0, 0, 10);

        var rows = new List<Control> { title };

        if (_adminMode)
        {
            Text = "Enroll Student";
            ClientSize = new Size(1000, 720);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;

            rows.Add(Ui.Toolbar(Ui.Field("Student ID", _studentCode, 220), CenterButton(_find)));
            _studentInfo.Margin = new Padding(0, 0, 0, 8);
            rows.Add(_studentInfo);
            AcceptButton = _find;
        }
        else
        {
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            var hint = Ui.Lbl($"Courses shown are for your department and academic year in the {App.Academic.CurrentSemester} semester.", false, 9.5F, Theme.Muted);
            hint.Margin = new Padding(0, 0, 0, 8);
            rows.Add(hint);
        }

        _availableTitle.Margin = new Padding(0, 8, 0, 4);
        _enrolledTitle.Margin = new Padding(0, 14, 0, 4);
        _enroll.Enabled = !_adminMode;

        rows.Add(_availableTitle);
        rows.Add(_available);
        rows.Add(Ui.Toolbar(_enroll));
        rows.Add(_enrolledTitle);
        rows.Add(_enrolled);

        Controls.Add(Ui.Page(rows.ToArray()));

        _find.Click += async (_, _) => await SafeAsync(FindStudentAsync);
        _enroll.Click += async (_, _) => await SafeAsync(EnrollAsync);
        Load += async (_, _) => await SafeAsync(LoadAsync);
    }

    private static Control CenterButton(Button button)
    {
        var panel = new Panel { Width = 140, Height = 64, Margin = new Padding(6) };
        button.Location = new Point(0, 24);
        panel.Controls.Add(button);
        return panel;
    }

    private async Task LoadAsync()
    {
        if (_studentDbId.HasValue)
            await RefreshGridsAsync();
    }

    private async Task FindStudentAsync()
    {
        var code = _studentCode.Text;
        var student = await App.CallAsync<IStudentService, StudentListDto?>(s => s.FindByStudentCodeAsync(code));
        if (student == null)
        {
            _studentDbId = null;
            _studentInfo.Text = "No student found with this Student ID.";
            _studentInfo.ForeColor = Theme.Error;
            _enroll.Enabled = false;
            _available.DataSource = null;
            _enrolled.DataSource = null;
            return;
        }

        _studentDbId = student.Id;
        _studentInfo.ForeColor = Theme.Primary;
        _studentInfo.Text = $"{student.FullName}  |  {student.Department}  |  Year {student.AcademicYear}  |  {student.Status}";
        _enroll.Enabled = true;
        await RefreshGridsAsync();
    }

    private async Task RefreshGridsAsync()
    {
        var id = _studentDbId!.Value;
        var available = await App.CallAsync<IEnrollmentService, IReadOnlyList<CourseDto>>(s => s.GetAvailableCoursesAsync(id));
        var enrolled = await App.CallAsync<IEnrollmentService, IReadOnlyList<EnrollmentDto>>(s => s.GetStudentEnrollmentsAsync(id));

        Ui.Bind(_available, available);
        Ui.Bind(_enrolled, enrolled);
        StudentDetailsForm.HideStudentColumns(_enrolled);
        if (_available.Columns.Contains("EnrolledCount"))
            _available.Columns["EnrolledCount"]!.Visible = false;
    }

    private async Task EnrollAsync()
    {
        if (_studentDbId == null)
            return;

        var course = Ui.Selected<CourseDto>(_available);
        if (course == null)
        {
            ShowInfo("Please select a course first.");
            return;
        }

        var studentId = _studentDbId.Value;
        var result = await App.CallAsync<IEnrollmentService, OperationResult>(s => s.EnrollAsync(studentId, course.Id));
        if (!result.Succeeded)
        {
            ShowError(result.AllMessages);
            return;
        }

        ShowInfo($"Enrolled in {course.CourseCode} - {course.CourseName}.");
        await RefreshGridsAsync();
    }
}
