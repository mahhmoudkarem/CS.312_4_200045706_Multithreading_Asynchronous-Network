namespace StudentManagementSystem.WinForms.Forms;

public class AdminDashboardForm : DashboardShell
{
    public AdminDashboardForm()
        : base("Student Management System - Admin", "Administrator", App.CurrentUser.User?.DisplayName ?? "Administrator")
    {
        AddNav("Dashboard", () =>
        {
            var home = new AdminHomeView();
            home.QuickNavigate += NavigateByIndex;
            return home;
        });
        AddNav("Students", () => new StudentsForm());
        AddNav("Departments", () => new DepartmentsForm());
        AddNav("Courses", () => new CoursesForm());
        AddNav("Enrollments", () => new EnrollmentsForm());
        AddNav("Schedules", () => new SchedulesForm());
        AddNav("Reports", () => new ReportsForm());
        AddNav("Background Tasks", () => new BackgroundTasksForm());

        OpenFirstView();
    }
}
