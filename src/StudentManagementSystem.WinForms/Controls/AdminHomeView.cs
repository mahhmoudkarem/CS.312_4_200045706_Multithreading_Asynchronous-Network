namespace StudentManagementSystem.WinForms.Controls;

public class AdminHomeView : UserControl
{
    private readonly StatCard _students = new("Total Students", Theme.Primary);
    private readonly StatCard _active = new("Active Students", Theme.Success);
    private readonly StatCard _departments = new("Departments", Theme.Warning);
    private readonly StatCard _courses = new("Courses", ColorTranslator.FromHtml("#7C3AED"));
    private readonly StatCard _enrollments = new("Enrollments", Theme.Error);
    private readonly BarChartControl _departmentChart = new() { Title = "Students by Department", BarColor = Theme.Primary, Dock = DockStyle.Fill };
    private readonly BarChartControl _yearChart = new() { Title = "Students by Academic Year", BarColor = Theme.Success, Dock = DockStyle.Fill };
    private readonly DataGridView _recent = Ui.NewGrid();

    /// <summary>Raised with the navigation index of the section the admin wants to open.</summary>
    public event Action<int>? QuickNavigate;

    public AdminHomeView()
    {
        BackColor = Theme.Background;

        var title = Ui.Lbl("Overview", true, 20F);
        title.Margin = new Padding(0, 0, 0, 10);

        var stats = new FlowLayoutPanel { AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        stats.Controls.AddRange(new Control[] { _students, _active, _departments, _courses, _enrollments });

        var quick = Ui.Toolbar(
            QuickButton("Students", 1),
            QuickButton("Departments", 2),
            QuickButton("Courses", 3),
            QuickButton("Enrollments", 4),
            QuickButton("Schedules", 5),
            QuickButton("Reports", 6));

        var charts = new TableLayoutPanel { ColumnCount = 2, Tag = "fill", BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 10) };
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        charts.RowCount = 1;
        charts.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        charts.Controls.Add(WrapInCard(_departmentChart, new Padding(0, 0, 8, 0)), 0, 0);
        charts.Controls.Add(WrapInCard(_yearChart, new Padding(8, 0, 0, 0)), 1, 0);

        var recentTitle = Ui.Lbl("Recent registrations", true, 13F);
        recentTitle.Margin = new Padding(0, 0, 0, 6);

        Controls.Add(Ui.Page(title, stats, quick, charts, recentTitle, _recent));

        Load += async (_, _) => await LoadAsync();
    }

    private Button QuickButton(string text, int index)
    {
        var button = Ui.Btn(text, ButtonKind.Ghost, 130, 36);
        button.Click += (_, _) => QuickNavigate?.Invoke(index);
        return button;
    }

    private static Control WrapInCard(Control content, Padding margin)
    {
        var card = new CardPanel { Dock = DockStyle.Fill, Margin = margin };
        card.Controls.Add(content);
        return card;
    }

    private async Task LoadAsync()
    {
        try
        {
            var data = await App.CallAsync<IDashboardService, AdminDashboardDto>(s => s.GetAdminDashboardAsync());

            _students.Value = data.TotalStudents.ToString();
            _active.Value = data.ActiveStudents.ToString();
            _departments.Value = data.TotalDepartments.ToString();
            _courses.Value = data.TotalCourses.ToString();
            _enrollments.Value = data.TotalEnrollments.ToString();
            _departmentChart.SetItems(data.StudentsByDepartment);
            _yearChart.SetItems(data.StudentsByYear);
            Ui.Bind(_recent, data.RecentRegistrations);
        }
        catch (Exception ex)
        {
            App.HandleException(ex, this);
        }
    }
}
