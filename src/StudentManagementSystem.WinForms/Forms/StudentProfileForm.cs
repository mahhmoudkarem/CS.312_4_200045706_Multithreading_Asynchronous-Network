using StudentManagementSystem.Services.Validation;

namespace StudentManagementSystem.WinForms.Forms;

public class StudentProfileForm : BasePageForm
{
    private readonly TableLayoutPanel _info = new() { ColumnCount = 4, Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = Color.Transparent };
    private readonly TextBox _phone = Ui.Txt(20);
    private readonly TextBox _email = Ui.Txt(150);
    private readonly TextBox _address = Ui.Txt(250);
    private readonly Label _name = Ui.Lbl("My Profile", true, 20F);
    private readonly Dictionary<string, Control> _fields = new();

    public StudentProfileForm()
    {
        _info.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _info.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _fields["PhoneNumber"] = _phone;
        _fields["Email"] = _email;
        _fields["Address"] = _address;
        Ui.DigitsOnly(_phone, allowPlus: true);

        var infoCard = new CardPanel { Dock = DockStyle.Fill, Height = 200, Padding = new Padding(10) };
        infoCard.Controls.Add(_info);

        var contactTitle = Ui.Lbl("Contact information (you can edit these)", true, 13F);
        contactTitle.Margin = new Padding(0, 14, 0, 6);

        var contactTable = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, AutoSize = true, BackColor = Color.Transparent };
        contactTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        contactTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        contactTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        contactTable.Controls.Add(Ui.Field("Phone Number", _phone), 0, 0);
        contactTable.Controls.Add(Ui.Field("Email", _email), 1, 0);
        contactTable.Controls.Add(Ui.Field("Address", _address), 2, 0);

        var save = Ui.Btn("Save Changes", ButtonKind.Primary, 150);
        var password = Ui.Btn("Change Password", ButtonKind.Ghost, 160);
        var actions = Ui.Toolbar(save, password);

        _name.Margin = new Padding(0, 0, 0, 10);
        var spacer = new Panel { Height = 1, Tag = "fill", BackColor = Color.Transparent };
        Controls.Add(Ui.Page(_name, infoCard, contactTitle, contactTable, actions, spacer));

        save.Click += async (_, _) => await SafeAsync(SaveAsync);
        password.Click += (_, _) =>
        {
            using var form = new ChangePasswordForm();
            form.ShowDialog(this);
        };
        Load += async (_, _) => await SafeAsync(LoadAsync);
    }

    private void AddPair(string caption, string value)
    {
        var label = Ui.Lbl(caption, false, 9.5F, Theme.Muted);
        label.Margin = new Padding(3, 7, 3, 7);
        var text = Ui.Lbl(string.IsNullOrWhiteSpace(value) ? "-" : value, true, 10F);
        text.Margin = new Padding(3, 7, 3, 7);
        _info.Controls.Add(label);
        _info.Controls.Add(text);
    }

    private async Task LoadAsync()
    {
        var profile = await App.CallAsync<IStudentService, StudentDetailsDto?>(s => s.GetMyProfileAsync());
        if (profile == null)
        {
            ShowError("Your student record could not be found.");
            return;
        }

        _name.Text = profile.FullName;
        _info.Controls.Clear();
        AddPair("Student ID", profile.StudentId);
        AddPair("Status", profile.Status.ToString());
        AddPair("National ID", profile.MaskedNationalId);
        AddPair("Date of Birth", profile.DateOfBirth.ToString("yyyy-MM-dd"));
        AddPair("Faculty", profile.Faculty);
        AddPair("Department", profile.Department);
        AddPair("Academic Year", profile.AcademicYear.ToString());
        AddPair("Gender", profile.Gender.ToString());
        AddPair("Registered On", profile.EnrollmentDate.ToString("yyyy-MM-dd"));
        AddPair("Active Courses", profile.ActiveEnrollments.ToString());

        _phone.Text = profile.PhoneNumber;
        _email.Text = profile.Email;
        _address.Text = profile.Address;
    }

    private async Task SaveAsync()
    {
        var input = new ContactUpdateInput { PhoneNumber = _phone.Text, Email = _email.Text, Address = _address.Text };

        var pre = StudentValidator.ValidateContact(input);
        if (!ApplyResult(pre, _fields))
            return;

        var result = await App.CallAsync<IStudentService, OperationResult>(s => s.UpdateMyContactAsync(input));
        if (!ApplyResult(result, _fields))
            return;

        ShowInfo("Your contact information has been updated.");
    }
}
