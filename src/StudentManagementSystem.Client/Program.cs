namespace StudentManagementSystem.ClientApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show("An unexpected error occurred: " + e.Exception.Message, "Student Client",
                MessageBoxButtons.OK, MessageBoxIcon.Error);

        Application.Run(new ClientForm());
    }
}
