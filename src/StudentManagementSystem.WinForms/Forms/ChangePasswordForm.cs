namespace StudentManagementSystem.WinForms.Forms;

public class ChangePasswordForm : BaseForm
{
    private readonly TextBox _current = Ui.Txt(64, true);
    private readonly TextBox _new = Ui.Txt(64, true);
    private readonly TextBox _confirm = Ui.Txt(64, true);
    private readonly Button _save = Ui.Btn("Change Password", ButtonKind.Primary, 170, 40);
    private readonly Button _cancel = Ui.Btn("Cancel", ButtonKind.Ghost, 100, 40);
    private readonly Dictionary<string, Control> _fields = new();

    public ChangePasswordForm()
    {
        Text = "Change Password";
        ClientSize = new Size(420, 400);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _fields["CurrentPassword"] = _current;
        _fields["NewPassword"] = _new;
        _fields["ConfirmPassword"] = _confirm;

        var title = Ui.Lbl("Change Password", true, 16F);
        title.Location = new Point(20, 14);
        var rule = Ui.Lbl("Minimum 8 characters with upper case, lower case and a digit.", false, 9F, Theme.Muted);
        rule.Location = new Point(20, 46);

        var f1 = Ui.Field("Current Password", _current, 380);
        f1.Location = new Point(14, 78);
        var f2 = Ui.Field("New Password", _new, 380);
        f2.Location = new Point(14, 146);
        var f3 = Ui.Field("Confirm New Password", _confirm, 380);
        f3.Location = new Point(14, 214);

        _save.Location = new Point(110, 310);
        _cancel.Location = new Point(290, 310);
        _cancel.DialogResult = DialogResult.Cancel;
        CancelButton = _cancel;
        AcceptButton = _save;

        Controls.AddRange(new Control[] { title, rule, f1, f2, f3, _save, _cancel });
        _save.Click += async (_, _) => await SafeAsync(SaveAsync);
    }

    private async Task SaveAsync()
    {
        var current = _current.Text;
        var newPassword = _new.Text;
        var confirm = _confirm.Text;

        var result = await App.CallAsync<IAuthService, OperationResult>(s => s.ChangePasswordAsync(current, newPassword, confirm));
        if (!ApplyResult(result, _fields))
            return;

        ShowInfo("Your password has been changed.");
        DialogResult = DialogResult.OK;
        Close();
    }
}
