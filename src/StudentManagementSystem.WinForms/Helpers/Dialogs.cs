namespace StudentManagementSystem.WinForms.Helpers;

public static class Dialogs
{
    private static Form CreateDialog(string title, int width, int height)
    {
        return new Form
        {
            Text = title,
            Width = width,
            Height = height,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            Font = Theme.Regular,
            BackColor = Theme.Background
        };
    }

    public static string? Prompt(IWin32Window owner, string title, string label, string initial = "")
    {
        using var form = CreateDialog(title, 400, 200);
        var caption = Ui.Lbl(label);
        caption.Location = new Point(20, 20);
        var box = Ui.Txt();
        box.Text = initial;
        box.SetBounds(20, 50, 345, 28);
        var ok = Ui.Btn("OK", ButtonKind.Primary, 100);
        ok.Location = new Point(155, 100);
        ok.DialogResult = DialogResult.OK;
        var cancel = Ui.Btn("Cancel", ButtonKind.Ghost, 100);
        cancel.Location = new Point(265, 100);
        cancel.DialogResult = DialogResult.Cancel;

        form.Controls.AddRange(new Control[] { caption, box, ok, cancel });
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        return form.ShowDialog(owner) == DialogResult.OK ? box.Text : null;
    }

    public static object? Choose(IWin32Window owner, string title, string label, IEnumerable<object> items, object? selected = null)
    {
        using var form = CreateDialog(title, 400, 200);
        var caption = Ui.Lbl(label);
        caption.Location = new Point(20, 20);
        var combo = Ui.Combo();
        foreach (var item in items)
            combo.Items.Add(item);
        if (selected != null && combo.Items.Contains(selected))
            combo.SelectedItem = selected;
        else if (combo.Items.Count > 0)
            combo.SelectedIndex = 0;
        combo.SetBounds(20, 50, 345, 28);
        var ok = Ui.Btn("OK", ButtonKind.Primary, 100);
        ok.Location = new Point(155, 100);
        ok.DialogResult = DialogResult.OK;
        var cancel = Ui.Btn("Cancel", ButtonKind.Ghost, 100);
        cancel.Location = new Point(265, 100);
        cancel.DialogResult = DialogResult.Cancel;

        form.Controls.AddRange(new Control[] { caption, combo, ok, cancel });
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        return form.ShowDialog(owner) == DialogResult.OK ? combo.SelectedItem : null;
    }

    public static void ShowStudentId(IWin32Window owner, string studentId)
    {
        using var form = CreateDialog("Registration successful", 440, 290);

        var title = Ui.Lbl("Your account has been created!", true, 13F, Theme.Success);
        title.Location = new Point(20, 20);
        var hint = Ui.Lbl("Use this Student ID together with your password to sign in:");
        hint.Location = new Point(20, 58);

        var idLabel = new Label
        {
            Text = studentId,
            Font = new Font("Segoe UI", 28F, FontStyle.Bold),
            ForeColor = Theme.Primary,
            BackColor = Theme.Selection,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(20, 90, 385, 70)
        };

        var warning = Ui.Lbl("Please write it down. You cannot sign in without it.", false, 9F, Theme.Muted);
        warning.Location = new Point(20, 172);

        var copy = Ui.Btn("Copy ID", ButtonKind.Ghost, 110);
        copy.Location = new Point(185, 205);
        copy.Click += (_, _) => Clipboard.SetText(studentId);
        var ok = Ui.Btn("Continue", ButtonKind.Primary, 110);
        ok.Location = new Point(305, 205);
        ok.DialogResult = DialogResult.OK;

        form.Controls.AddRange(new Control[] { title, hint, idLabel, warning, copy, ok });
        form.AcceptButton = ok;
        form.ShowDialog(owner);
    }
}
