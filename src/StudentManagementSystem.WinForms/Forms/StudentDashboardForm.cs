namespace StudentManagementSystem.WinForms.Forms;

public class StudentDashboardForm : DashboardShell
{
    public StudentDashboardForm()
        : base("Student Management System - Student", "Student Portal", App.CurrentUser.User?.DisplayName ?? "Student")
    {
        AddNav("Dashboard", () => new StudentHomeView());
        AddNav("My Profile", () => new StudentProfileForm());
        AddNav("Courses", () => new CourseEnrollmentForm(App.CurrentUser.StudentDbId));
        AddNav("My Timetable", () => new StudentTimetableForm());

        OpenFirstView();
    }
}
