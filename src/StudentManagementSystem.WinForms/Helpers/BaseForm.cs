namespace StudentManagementSystem.WinForms.Helpers;

public class BaseForm : Form
{
    protected readonly ErrorProvider Errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

    public BaseForm()
    {
        Font = Theme.Regular;
        BackColor = Theme.Background;
        ForeColor = Theme.TextColor;
    }

    protected void ShowError(string message) =>
        MessageBox.Show(this, message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

    protected void ShowInfo(string message, string title = "Student Management System") =>
        MessageBox.Show(this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    protected bool Confirm(string message, string title = "Please confirm") =>
        MessageBox.Show(this, message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    /// <summary>Runs UI work and converts any exception into a friendly message (technical details are logged).</summary>
    protected async Task SafeAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            App.HandleException(ex, this);
        }
    }

    /// <summary>Clears old errors, highlights invalid fields and shows non-field errors. Returns true when valid.</summary>
    protected bool ApplyResult(OperationResult result, IDictionary<string, Control> fields)
    {
        foreach (var control in fields.Values)
        {
            Errors.SetError(control, string.Empty);
            if (control is TextBoxBase || control is ComboBox)
                control.BackColor = Theme.Surface;
        }

        if (result.Succeeded)
            return true;

        var general = new List<string>(result.GeneralErrors);
        Control? first = null;

        foreach (var pair in result.FieldErrors)
        {
            if (fields.TryGetValue(pair.Key, out var control))
            {
                Errors.SetIconPadding(control, -22);
                Errors.SetError(control, pair.Value);
                if (control is TextBoxBase || control is ComboBox)
                    control.BackColor = Theme.ErrorLight;
                first ??= control;
            }
            else
            {
                general.Add(pair.Value);
            }
        }

        if (general.Count > 0)
            ShowError(string.Join(Environment.NewLine, general));

        first?.Focus();
        return false;
    }
}

/// <summary>A form that is embedded inside a dashboard's content area.</summary>
public class BasePageForm : BaseForm
{
    public BasePageForm()
    {
        TopLevel = false;
        FormBorderStyle = FormBorderStyle.None;
        Dock = DockStyle.Fill;
    }
}
