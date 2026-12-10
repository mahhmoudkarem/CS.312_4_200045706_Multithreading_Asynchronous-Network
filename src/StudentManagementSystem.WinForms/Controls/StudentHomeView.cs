namespace StudentManagementSystem.WinForms.Controls;

public class StudentHomeView : UserControl
{
    private readonly Label _welcome = Ui.Lbl("Welcome", true, 20F);
    private readonly Label _info = Ui.Lbl(string.Empty, false, 10.5F, Theme.Muted);
    private readonly StatCard _courses = new("Enrolled Courses", Theme.Primary);
    private readonly StatCard _credits = new("Credit Hours", Theme.Success);
    private readonly StatCard _average = new("Average Grade", Theme.Warning);
    private readonly StatCard _status = new("Status", ColorTranslator.FromHtml("#7C3AED"));
    private readonly DataGridView _upcoming = Ui.NewGrid();
    private readonly WeeklyTimetableGrid _timetable = new();

    public StudentHomeView()
    {
        BackColor = Theme.Background;

        _welcome.Margin = new Padding(0, 0, 0, 4);
        _info.Margin = new Padding(0, 0, 0, 12);

        var stats = new FlowLayoutPanel { AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        stats.Controls.AddRange(new Control[] { _courses, _credits, _average, _status });

        var upcomingTitle = Ui.Lbl("Upcoming classes", true, 13F);
        upcomingTitle.Margin = new Padding(0, 0, 0, 6);
        var timetableTitle = Ui.Lbl("Current timetable", true, 13F);
        timetableTitle.Margin = new Padding(0, 12, 0, 6);

        Controls.Add(Ui.Page(_welcome, _info, stats, upcomingTitle, _upcoming, timetableTitle, _timetable));

        Load += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var data = await App.CallAsync<IDashboardService, StudentDashboardDto?>(s => s.GetStudentDashboardAsync());
            if (data == null)
                return;

            var p = data.Profile;
            _welcome.Text = "Welcome, " + p.FullName;
            _info.Text = $"Student ID: {p.StudentId}   |   {p.Department}   |   Academic Year {p.AcademicYear}   |   {p.Faculty}";
            _courses.Value = data.EnrolledCourses.ToString();
            _credits.Value = data.TotalCreditHours.ToString();
            _average.Value = Formats.Grade(data.AverageGrade);
            _status.Value = p.Status.ToString();

            Ui.Bind(_upcoming, data.UpcomingClasses);
            _timetable.LoadSchedules(data.Timetable);
        }
        catch (Exception ex)
        {
            App.HandleException(ex, this);
        }
    }
}
